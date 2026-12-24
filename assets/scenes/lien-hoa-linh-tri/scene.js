(() => {
  const canvas = document.getElementById("scene");
  const ctx = canvas.getContext("2d", { alpha: false });
  let width = 1920, height = 1080, dpr = 1;

  const sync = { connected: false, paused: false, pose: "Idle", nx: 0.54, ny: 0.75, activeSpell: null };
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

  const fish = Array.from({ length: 7 }, (_, i) => ({
    x: 0.25 + (i * 0.1) % 0.65,
    y: 0.72 + (i % 3) * 0.06,
    speed: 0.015 + (i % 3) * 0.008,
    phase: i * 1.1,
    gold: i % 2 === 0
  }));

  const lotuses = [
    { x: 0.32, y: 0.82, r: 20, col: "#f7b2d9" },
    { x: 0.44, y: 0.87, r: 24, col: "#c79cff" },
    { x: 0.62, y: 0.84, r: 22, col: "#ffe39c" },
    { x: 0.76, y: 0.80, r: 19, col: "#f7b2d9" },
    { x: 0.84, y: 0.88, r: 25, col: "#c79cff" }
  ];

  const motes = Array.from({ length: 30 }, (_, i) => ({
    x: 0.22 + Math.random() * 0.74,
    y: 0.35 + Math.random() * 0.55,
    r: 1.5 + (i % 3),
    phase: Math.random() * Math.PI * 2
  }));

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
    lastTs = ts;
    if (!document.hidden && !sync.paused) {
      const t = ts / 1000;
      const sky = ctx.createLinearGradient(0, 0, 0, height);
      sky.addColorStop(0, "#1c1638");
      sky.addColorStop(0.55, "#362b63");
      sky.addColorStop(1, "#2a455a");
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, width, height);

      // Mặt hồ sen
      const pond = ctx.createLinearGradient(0, height * 0.65, 0, height);
      pond.addColorStop(0, "#1e3c54");
      pond.addColorStop(1, "#121f38");
      ctx.fillStyle = pond;
      ctx.fillRect(0, height * 0.65, width, height * 0.35);

      // Sóng nước gợn
      ctx.strokeStyle = "rgba(182, 228, 255, 0.14)";
      ctx.lineWidth = 1.2;
      for (let i = 0; i < 6; i++) {
        const ry = height * (0.69 + i * 0.05);
        ctx.beginPath();
        ctx.ellipse(width * (0.52 + Math.sin(t * 0.4 + i) * 0.02), ry, width * (0.14 + i * 0.04), 6, 0, 0, Math.PI * 2);
        ctx.stroke();
      }

      // Cá linh bơi dưới nước
      for (const f of fish) {
        f.x += f.speed * dt;
        if (f.x > 0.95) f.x = 0.18;
        const fx = f.x * width;
        const fy = (f.y + Math.sin(t * 1.8 + f.phase) * 0.008) * height;
        ctx.fillStyle = f.gold ? "rgba(255, 212, 130, 0.55)" : "rgba(244, 172, 214, 0.52)";
        ctx.beginPath();
        ctx.ellipse(fx, fy, 11, 4.5, 0, 0, Math.PI * 2);
        ctx.fill();
      }

      // Đá nổi & cầu đá giữa hồ
      ctx.fillStyle = "#534b74";
      ctx.beginPath();
      ctx.ellipse(width * 0.52, height * 0.77, width * 0.22, height * 0.045, 0, 0, Math.PI * 2);
      ctx.fill();

      // Hoa sen nở
      const spellReact = sync.activeSpell === "IceLotus" || sync.activeSpell === "PurpleLotus" || sync.pose === "Magic" ? 1.28 : 1.0;
      for (const l of lotuses) {
        const lx = l.x * width, ly = l.y * height;
        ctx.fillStyle = "rgba(72, 136, 112, 0.72)";
        ctx.beginPath();
        ctx.ellipse(lx, ly + 4, l.r * 1.4, l.r * 0.5, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = l.col;
        ctx.beginPath();
        ctx.arc(lx, ly - 3, l.r * 0.55 * spellReact, 0, Math.PI * 2);
        ctx.fill();
      }

      // Linh khí hội tụ khi Thanh Y đả tọa
      const med = sync.connected && sync.pose === "Meditation";
      const px = sync.nx * width, py = sync.ny * height;
      for (const m of motes) {
        if (med) {
          m.x += (sync.nx - m.x) * dt * 0.45;
          m.y += (sync.ny - m.y) * dt * 0.45;
          if (Math.hypot(m.x - sync.nx, m.y - sync.ny) < 0.02) {
            m.x = 0.25 + Math.random() * 0.7;
            m.y = 0.65 + Math.random() * 0.3;
          }
        }
        const alpha = 0.4 + 0.4 * Math.sin(t * 2 + m.phase);
        ctx.fillStyle = `rgba(216, 188, 255, ${alpha})`;
        ctx.beginPath();
        ctx.arc(m.x * width, m.y * height, m.r, 0, Math.PI * 2);
        ctx.fill();
      }
      if (med) {
        const g = ctx.createRadialGradient(px, py, 6, px, py, Math.min(width, height) * 0.14);
        g.addColorStop(0, "rgba(214, 178, 255, 0.32)");
        g.addColorStop(1, "rgba(214, 178, 255, 0)");
        ctx.fillStyle = g;
        ctx.beginPath();
        ctx.arc(px, py, Math.min(width, height) * 0.14, 0, Math.PI * 2);
        ctx.fill();
      }
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
})();
