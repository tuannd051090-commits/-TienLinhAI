using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TienLinh;

public sealed record WallpaperSyncPacket(
    long TimestampMs,
    string Pose,
    double X,
    double Y,
    double VelocityX,
    double VelocityY,
    double AccelerationX,
    double AccelerationY,
    int MonitorIndex,
    int ScreenWidth,
    int ScreenHeight,
    int RealmIndex,
    int RealmLevel,
    string? ActiveSpell,
    long SpellStartMs,
    double SpellRangeH,
    string AuraColor,
    double AuraIntensity,
    bool Paused
);

/// <summary>
/// Localhost-only (127.0.0.1) authenticated WebSocket bridge for real-time character/scene synchronization.
/// </summary>
public sealed class WallpaperSyncBridge : IDisposable
{
    readonly HttpListener listener = new();
    readonly ConcurrentDictionary<string, WebSocket> clients = new();
    readonly CancellationTokenSource cts = new();
    readonly string token;
    Task? acceptLoop;
    bool disposed;

    public int Port { get; }
    public string Token => token;
    public string WebSocketUrl => $"ws://127.0.0.1:{Port}/ws";
    public int ConnectedClientCount => clients.Count;
    public bool IsListening { get; private set; }

    public WallpaperSyncBridge(int preferredPort = 0)
    {
        token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        Port = preferredPort > 0 ? preferredPort : FindAvailablePort();
        listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
    }

    static int FindAvailablePort()
    {
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        return ((IPEndPoint)tcp.LocalEndpoint).Port;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (IsListening) return;
        listener.Start();
        IsListening = true;
        acceptLoop = Task.Run(() => AcceptLoopAsync(cts.Token));
    }

    public string BuildAuthenticatedSceneUrl(string htmlFilePath)
    {
        string uri = new Uri(Path.GetFullPath(htmlFilePath)).AbsoluteUri;
        string sep = uri.Contains('?') ? "&" : "?";
        return $"{uri}{sep}ws={Uri.EscapeDataString(WebSocketUrl)}&token={Uri.EscapeDataString(token)}";
    }

    public void WriteSceneConfigJs(string sceneDirectory)
    {
        if (string.IsNullOrWhiteSpace(sceneDirectory) || !Directory.Exists(sceneDirectory)) return;
        string payload = JsonSerializer.Serialize(new { ws = WebSocketUrl, token });
        File.WriteAllText(
            Path.Combine(sceneDirectory, "sync-config.js"),
            $"window.TIENLINH_SYNC = {payload};\n");
    }

    public bool ValidateToken(string? candidate)
    {
        if (string.IsNullOrEmpty(candidate)) return false;
        byte[] a = Encoding.UTF8.GetBytes(candidate);
        byte[] b = Encoding.UTF8.GetBytes(token);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    public async Task BroadcastAsync(WallpaperSyncPacket packet, CancellationToken ct = default)
    {
        if (!IsListening || clients.IsEmpty) return;
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(packet);
        var segment = new ArraySegment<byte>(payload);

        foreach (var kv in clients)
        {
            var ws = kv.Value;
            if (ws.State != WebSocketState.Open)
            {
                clients.TryRemove(kv.Key, out _);
                ws.Dispose();
                continue;
            }
            try
            {
                await ws.SendAsync(segment, WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
            }
            catch
            {
                clients.TryRemove(kv.Key, out _);
                try { ws.Dispose(); } catch { }
            }
        }
    }

    async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && listener.IsListening)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (HttpListenerException) { break; }
            catch (ObjectDisposedException) { break; }
            catch { continue; }

            _ = Task.Run(() => HandleContextAsync(ctx, ct), ct);
        }
    }

    async Task HandleContextAsync(HttpListenerContext ctx, CancellationToken ct)
    {
        try
        {
            if (ctx.Request.RemoteEndPoint?.Address is IPAddress addr && !IPAddress.IsLoopback(addr))
            {
                ctx.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                ctx.Response.Close();
                return;
            }

            string? reqToken = ctx.Request.QueryString["token"]
                ?? ctx.Request.Headers["X-TienLinh-Token"];

            if (!ValidateToken(reqToken))
            {
                ctx.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                ctx.Response.Close();
                return;
            }

            if (ctx.Request.Url?.AbsolutePath == "/health")
            {
                byte[] ok = Encoding.UTF8.GetBytes("{\"ok\":true}");
                ctx.Response.ContentType = "application/json";
                ctx.Response.StatusCode = 200;
                await ctx.Response.OutputStream.WriteAsync(ok, ct).ConfigureAwait(false);
                ctx.Response.Close();
                return;
            }

            if (!ctx.Request.IsWebSocketRequest)
            {
                ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                ctx.Response.Close();
                return;
            }

            var wsCtx = await ctx.AcceptWebSocketAsync(null).ConfigureAwait(false);
            string id = Guid.NewGuid().ToString("N");
            clients[id] = wsCtx.WebSocket;
            await ReceiveUntilClosedAsync(id, wsCtx.WebSocket, ct).ConfigureAwait(false);
        }
        catch
        {
            try { ctx.Response.Abort(); } catch { }
        }
    }

    async Task ReceiveUntilClosedAsync(string id, WebSocket ws, CancellationToken ct)
    {
        byte[] buffer = new byte[1024];
        try
        {
            while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                var res = await ws.ReceiveAsync(buffer, ct).ConfigureAwait(false);
                if (res.MessageType == WebSocketMessageType.Close)
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).ConfigureAwait(false);
                    break;
                }
            }
        }
        catch { }
        finally
        {
            clients.TryRemove(id, out _);
            try { ws.Dispose(); } catch { }
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        IsListening = false;
        cts.Cancel();
        try { listener.Stop(); } catch { }
        try { listener.Close(); } catch { }
        foreach (var kv in clients)
        {
            try { kv.Value.Dispose(); } catch { }
        }
        clients.Clear();
        cts.Dispose();
    }
}
