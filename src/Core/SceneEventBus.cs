namespace TienLinh;

public interface ISceneEvent;

public sealed record SceneChangedEvent(string SceneId, string SceneName, long TimestampMs) : ISceneEvent;
public sealed record CharacterActionEvent(string Pose, double NormalizedX, double NormalizedY, long TimestampMs) : ISceneEvent;
public sealed record SpellCastEvent(string SpellId, double NormalizedX, double NormalizedY, double RangeH, long TimestampMs) : ISceneEvent;
public sealed record BreakthroughEvent(int NewRealmIndex, string RealmName, long TimestampMs) : ISceneEvent;
public sealed record WeatherChangedEvent(string WeatherId, double Intensity, long TimestampMs) : ISceneEvent;
public sealed record DayNightChangedEvent(double Hour, string Phase, long TimestampMs) : ISceneEvent;

public sealed class SceneEventBus
{
    readonly object gate = new();
    readonly Dictionary<Type, List<Delegate>> handlers = new();

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : ISceneEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        lock (gate)
        {
            if (!handlers.TryGetValue(typeof(TEvent), out var list))
            {
                list = [];
                handlers[typeof(TEvent)] = list;
            }
            list.Add(handler);
        }
        return new Subscription(() => Unsubscribe(handler));
    }

    public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : ISceneEvent
    {
        lock (gate)
        {
            if (handlers.TryGetValue(typeof(TEvent), out var list))
                list.Remove(handler);
        }
    }

    public void Publish<TEvent>(TEvent evt) where TEvent : ISceneEvent
    {
        List<Delegate>? snapshot = null;
        lock (gate)
        {
            if (handlers.TryGetValue(typeof(TEvent), out var list) && list.Count > 0)
                snapshot = [.. list];
        }
        if (snapshot == null) return;
        foreach (var d in snapshot)
        {
            if (d is Action<TEvent> action)
                action(evt);
        }
    }

    sealed class Subscription(Action dispose) : IDisposable
    {
        Action? onDispose = dispose;
        public void Dispose() => Interlocked.Exchange(ref onDispose, null)?.Invoke();
    }
}
