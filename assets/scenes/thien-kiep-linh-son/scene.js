(() => {
  const canvas = document.getElementById("scene");
  const ctx = canvas.getContext("2d", { alpha: false });
  let width = 1920, height = 1080, dpr = 1;
  const sync = { connected: false, paused: false, pose: "Idle", nx: 0.54, ny: 0.76, activeSpell: null };

  function resize() {
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    width = Math.max(640, window.innerWidth);
    height = Math.max(360, window.innerHeight);
    canvas.width = Math.floor(width * dpr);
    canvas.height = Math.floor(height * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }
  window.addEventListener("resize", resize);
  resize();

  let delay = 1000;
  function connect() {
    const cfg = window.TIENLINH_SYNC || {};
    if (!cfg.ws || !cfg.token) return;
    try {
      const ws = new WebSocket(`${cfg.ws}?token=${encodeURIComponent(cfg.token)}`);
      ws.onopen = () => { sync.connected = true; delay = 1000; };
      ws.onmessage = (ev) => {
        try {
          const p = JSON.parse(ev.data);
          sync.paused = !!p.Paused;
          sync.pose = p.Pose || "Idle";
          sync.nx = Math.max(0, Math.min(1, (p.X || 0) / Math.max(1, p.ScreenWidth || width)));
          sync.ny = Math.max(0, Math.min(1, (p.Y || 0) / Math.max(1, p.ScreenHeight || height)));
          sync.activeSpell = p.ActiveSpell || null;
        } catch {}
      };
      ws.onclose = () => { sync.connected = false; setTimeout(connect, delay); delay = Math.min(10000, delay * 1.5); };
      ws.onerror = () => { try { ws.close(); } catch {} };
    } catch { setTimeout(connect, delay); }
  }
  connect();

  const motes = Array.from({ length: 32 }, (_, i) => ({
    x: 0.25 + Math.random() * 0.7,
    y: 0.35 + Math.random() * 0.55,
    r: 1.4 + (i % 3),
    speed: 0.008 + Math.random() * 0.008,
    phase: Math.random() * Math.PI * 2
  }));

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
    lastTs = ts;
    if (!document.hidden && !sync.paused) {
      const t = ts / 1000;
      const isBreakthrough = sync.pose === "Breakthrough" || sync.activeSpell === "ZiXiao";

      const sky = ctx.createLinearGradient(0, 0, 0, height);
      sky.addColorStop(0, isBreakthrough ? "#1a0e36" : "#1c1538");
      sky.addColorStop(0.55, isBreakthrough ? "#3a2264" : "#3a2c62");
      sky.addColorStop(1, "#543b70");
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, width, height);

      // Mây kiếp tụ trên đỉnh núi
      const cloudAlpha = isBreakthrough ? 0.36 : 0.18;
      const cg = ctx.createRadialGradient(width * 0.56, height * 0.22, 20, width * 0.56, height * 0.22, width * 0.28);
      cg.addColorStop(0, `rgba(128, 92, 198, ${cloudAlpha})`);
      cg.addColorStop(1, "rgba(128, 92, 198, 0)");
      ctx.fillStyle = cg;
      ctx.beginPath();
      ctx.ellipse(width * 0.56, height * 0.22, width * 0.28, height * 0.11, 0, 0, Math.PI * 2);
      ctx.fill();

      // Đỉnh núi tu luyện & bệ đá pháp trận
      ctx.fillStyle = "#2b2144";
      ctx.beginPath();
      ctx.moveTo(width * 0.24, height);
      ctx.lineTo(width * 0.35, height * 0.74);
      ctx.lineTo(width * 0.74, height * 0.73);
      ctx.lineTo(width * 0.88, height);
      ctx.closePath();
      ctx.fill();

      // Pháp trận cổ phát sáng vàng tím
      const ax = width * 0.54, ay = height * 0.78;
      ctx.strokeStyle = isBreakthrough ? "rgba(243, 215, 146, 0.75)" : "rgba(243, 215, 146, 0.32)";
      ctx.lineWidth = 1.8;
      ctx.beginPath();
      ctx.ellipse(ax, ay, width * 0.13, height * 0.036, 0, 0, Math.PI * 2);
      ctx.stroke();

      // Tia thiên lôi tím khi đột phá (chỉ cục bộ, không chớp toàn màn hình)
      if (isBreakthrough && Math.sin(t * 7.5) > 0.78) {
        ctx.strokeStyle = "rgba(216, 178, 255, 0.85)";
        ctx.lineWidth = 2.4;
        ctx.beginPath();
        ctx.moveTo(width * 0.55, height * 0.22);
        ctx.lineTo(width * 0.52, height * 0.44);
        ctx.lineTo(width * 0.56, height * 0.58);
        ctx.lineTo(sync.nx * width, sync.ny * height);
        ctx.stroke();
      }

      // Hạt linh khí vàng bay lên
      for (const m of motes) {
        m.y -= m.speed * dt;
        if (m.y < 0.2) m.y = 0.88;
        const a = 0.45 + 0.45 * Math.sin(t * 2.2 + m.phase);
        ctx.fillStyle = `rgba(248, 218, 140, ${a})`;
        ctx.beginPath();
        ctx.arc(m.x * width, m.y * height, m.r, 0, Math.PI * 2);
        ctx.fill();
      }
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
})();
