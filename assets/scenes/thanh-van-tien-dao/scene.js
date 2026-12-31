(() => {
  const video = document.getElementById("bg-video");
  const canvas = document.getElementById("scene");
  const ctx = canvas.getContext("2d", { alpha: true });

  let width = 1920;
  let height = 1080;
  let videoFailed = false;
  let rafId = 0;
  let nextFrameAt = 0;
  let auraBounds = null;

  const sync = {
    connected: false,
    paused: false,
    pose: "Idle",
    nx: 0.5,
    ny: 0.86,
    activeSpell: null,
    auraColor: "#b894ff",
    auraIntensity: 0.45
  };

  function resize() {
    width = Math.max(640, window.innerWidth);
    height = Math.max(360, window.innerHeight);
    canvas.width = width;
    canvas.height = height;
    auraBounds = null;
    nextFrameAt = 0;
  }
  window.addEventListener("resize", resize);
  resize();

  function syncPlayback() {
    const shouldPause = document.hidden || sync.paused;
    if (video && !videoFailed) {
      video.muted = true;
      video.loop = true;
      if (shouldPause) {
        if (!video.paused) video.pause();
      } else if (video.paused) {
        video.play().catch(() => {});
      }
    }
    updateLoopState();
  }

  if (video) {
    const markFallback = () => {
      videoFailed = true;
      video.style.display = "none";
    };
    video.addEventListener("error", markFallback);
    const src = video.querySelector("source");
    if (src) src.addEventListener("error", markFallback);
    video.muted = true;
    video.loop = true;
    video.play().catch(() => {});
  }

  document.addEventListener("visibilitychange", syncPlayback);

  function getSyncConfig() {
    const params = new URLSearchParams(window.location.search);
    const cfg = window.TIENLINH_SYNC || {};
    return {
      ws: params.get("ws") || cfg.ws || "",
      token: params.get("token") || cfg.token || ""
    };
  }

  let reconnectDelay = 1000;
  function connect() {
    const cfg = getSyncConfig();
    if (!cfg.ws || !cfg.token) return;
    try {
      const ws = new WebSocket(`${cfg.ws}?token=${encodeURIComponent(cfg.token)}`);
      ws.onopen = () => {
        sync.connected = true;
        reconnectDelay = 1000;
        updateLoopState();
      };
      ws.onmessage = (ev) => {
        try {
          const p = JSON.parse(ev.data);
          const wasPaused = sync.paused;
          sync.paused = !!p.Paused;
          sync.pose = p.Pose || "Idle";
          const sw = Math.max(1, p.ScreenWidth || width);
          const sh = Math.max(1, p.ScreenHeight || height);
          sync.nx = Math.max(0, Math.min(1, (p.X || 0) / sw));
          sync.ny = Math.max(0, Math.min(1, (p.Y || 0) / sh));
          sync.activeSpell = p.ActiveSpell || null;
          sync.auraColor = p.AuraColor || "#b894ff";
          sync.auraIntensity = p.AuraIntensity ?? 0.45;
          if (wasPaused !== sync.paused) syncPlayback();
          else updateLoopState();
        } catch {}
      };
      ws.onclose = () => {
        sync.connected = false;
        updateLoopState();
        setTimeout(connect, reconnectDelay);
        reconnectDelay = Math.min(10000, reconnectDelay * 1.5);
      };
      ws.onerror = () => {
        try { ws.close(); } catch {}
      };
    } catch {
      setTimeout(connect, reconnectDelay);
    }
  }
  connect();

  function needsOverlay() {
    return !document.hidden && !sync.paused && sync.connected && (sync.pose === "Meditation" || !!sync.activeSpell);
  }

  function clearAura() {
    if (!auraBounds) return;
    ctx.clearRect(...auraBounds);
    auraBounds = null;
  }

  function updateLoopState() {
    if (needsOverlay()) {
      if (!rafId) rafId = requestAnimationFrame(frame);
    } else {
      if (rafId) {
        cancelAnimationFrame(rafId);
        rafId = 0;
      }
      clearAura();
      nextFrameAt = 0;
    }
  }

  function frame(ts) {
    rafId = 0;
    if (!needsOverlay()) {
      clearAura();
      nextFrameAt = 0;
      return;
    }

    // Render at a stable 30 fps and clear only the previous localized glow.
    if (ts + 0.5 < nextFrameAt) {
      rafId = requestAnimationFrame(frame);
      return;
    }
    nextFrameAt += 1000 / 30;
    if (nextFrameAt <= ts) nextFrameAt = ts + 1000 / 30;
    clearAura();
    const t = ts / 1000;
    const px = sync.nx * width;
    const py = sync.ny * height;
    const baseRadius = Math.min(width, height) * (sync.activeSpell ? 0.16 : 0.11);
    const pulse = 1 + Math.sin(t * 2.4) * 0.08;
    const r = baseRadius * pulse;
    const alpha = Math.min(0.42, (sync.auraIntensity || 0.45) * 0.38);

    const grad = ctx.createRadialGradient(px, py, 4, px, py, r);
    grad.addColorStop(0, `rgba(214, 184, 255, ${alpha})`);
    grad.addColorStop(0.55, `rgba(156, 212, 255, ${alpha * 0.45})`);
    grad.addColorStop(1, "rgba(156, 212, 255, 0)");

    ctx.fillStyle = grad;
    ctx.beginPath();
    ctx.arc(px, py, r, 0, Math.PI * 2);
    ctx.fill();
    auraBounds = [px - r - 2, py - r - 2, 2 * r + 4, 2 * r + 4];

    rafId = requestAnimationFrame(frame);
  }
})();
