(() => {
  const canvas = document.getElementById("scene");
  const ctx = canvas.getContext("2d", { alpha: false });
  let width = 1920, height = 1080, dpr = 1;
  const sync = { paused: false };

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

  const stars = Array.from({ length: 80 }, (_, i) => ({
    x: Math.random(),
    y: Math.random() * 0.68,
    r: 0.8 + (i % 3) * 0.6,
    phase: Math.random() * Math.PI * 2
  }));

  const mist = Array.from({ length: 10 }, (_, i) => ({
    x: (i / 10) * 1.2 - 0.1,
    y: 0.72 + (i % 3) * 0.06,
    w: 0.22,
    speed: 0.003 + (i % 3) * 0.0015
  }));

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
    lastTs = ts;
    if (!document.hidden && !sync.paused) {
      const t = ts / 1000;
      const sky = ctx.createLinearGradient(0, 0, 0, height);
      sky.addColorStop(0, "#0b091e");
      sky.addColorStop(0.6, "#1f1948");
      sky.addColorStop(1, "#352866");
      ctx.fillStyle = sky;
      ctx.fillRect(0, 0, width, height);

      // Sao trời lấp lánh nhẹ
      for (const s of stars) {
        const a = 0.35 + 0.55 * Math.sin(t * 1.6 + s.phase);
        ctx.fillStyle = `rgba(240, 236, 255, ${a})`;
        ctx.beginPath();
        ctx.arc(s.x * width, s.y * height, s.r, 0, Math.PI * 2);
        ctx.fill();
      }

      // Trăng lớn phía trên phải
      const mx = width * 0.73, my = height * 0.27, mr = Math.min(width, height) * 0.12;
      const halo = ctx.createRadialGradient(mx, my, mr * 0.8, mx, my, mr * 2.4);
      halo.addColorStop(0, "rgba(255, 246, 214, 0.38)");
      halo.addColorStop(1, "rgba(255, 246, 214, 0)");
      ctx.fillStyle = halo;
      ctx.beginPath();
      ctx.arc(mx, my, mr * 2.4, 0, Math.PI * 2);
      ctx.fill();

      ctx.fillStyle = "#fff6de";
      ctx.beginPath();
      ctx.arc(mx, my, mr, 0, Math.PI * 2);
      ctx.fill();

      // Cung điện trên mây
      ctx.fillStyle = "#2b2250";
      ctx.fillRect(width * 0.48, height * 0.63, width * 0.18, height * 0.12);
      ctx.fillStyle = "#3f316e";
      ctx.beginPath();
      ctx.moveTo(width * 0.44, height * 0.63);
      ctx.quadraticCurveTo(width * 0.57, height * 0.53, width * 0.70, height * 0.63);
      ctx.closePath();
      ctx.fill();

      // Sân ngọc & mây đêm trôi chậm
      ctx.fillStyle = "#483b74";
      ctx.beginPath();
      ctx.ellipse(width * 0.56, height * 0.79, width * 0.25, height * 0.048, 0, 0, Math.PI * 2);
      ctx.fill();

      for (const m of mist) {
        m.x += m.speed * dt;
        if (m.x > 1.2) m.x = -0.2;
        const g = ctx.createRadialGradient(m.x * width, m.y * height, 10, m.x * width, m.y * height, m.w * width * 0.5);
        g.addColorStop(0, "rgba(220, 210, 255, 0.16)");
        g.addColorStop(1, "rgba(220, 210, 255, 0)");
        ctx.fillStyle = g;
        ctx.beginPath();
        ctx.ellipse(m.x * width, m.y * height, m.w * width * 0.5, height * 0.05, 0, 0, Math.PI * 2);
        ctx.fill();
      }
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
})();
