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

  const stalks = Array.from({ length: 18 }, (_, i) => ({
    x: 0.24 + (i / 17) * 0.74,
    w: 5 + (i % 3) * 3,
    phase: i * 0.7,
    far: i % 2 === 0
  }));

  const leaves = Array.from({ length: 18 }, (_, i) => ({
    x: 0.25 + Math.random() * 0.7,
    y: Math.random(),
    vx: -0.008 - Math.random() * 0.006,
    vy: 0.012 + Math.random() * 0.008,
    rot: Math.random() * Math.PI
  }));

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
    lastTs = ts;
    if (!document.hidden && !sync.paused) {
      const t = ts / 1000;
      const bg = ctx.createLinearGradient(0, 0, 0, height);
      bg.addColorStop(0, "#1c3832");
      bg.addColorStop(0.6, "#2c5448");
      bg.addColorStop(1, "#1a2a2c");
      ctx.fillStyle = bg;
      ctx.fillRect(0, 0, width, height);

      // Tia nắng xuyên rừng trúc (nhẹ nhàng, không gây mất tập trung)
      const ray = ctx.createLinearGradient(width * 0.75, 0, width * 0.45, height * 0.85);
      ray.addColorStop(0, "rgba(255, 244, 210, 0.14)");
      ray.addColorStop(1, "rgba(255, 244, 210, 0)");
      ctx.fillStyle = ray;
      ctx.beginPath();
      ctx.moveTo(width * 0.68, 0);
      ctx.lineTo(width * 0.90, 0);
      ctx.lineTo(width * 0.58, height);
      ctx.lineTo(width * 0.36, height);
      ctx.closePath();
      ctx.fill();

      // Thân trúc đung đưa nhẹ
      for (const s of stalks) {
        const sway = Math.sin(t * 0.7 + s.phase) * 4;
        ctx.strokeStyle = s.far ? "rgba(74, 128, 102, 0.45)" : "rgba(104, 168, 130, 0.68)";
        ctx.lineWidth = s.w;
        ctx.beginPath();
        ctx.moveTo(s.x * width, height * 0.85);
        ctx.quadraticCurveTo(s.x * width + sway * 0.5, height * 0.45, s.x * width + sway, 0);
        ctx.stroke();
      }

      // Nền đá tĩnh viện & bàn đá
      ctx.fillStyle = "#3b4a4e";
      ctx.beginPath();
      ctx.ellipse(width * 0.54, height * 0.81, width * 0.25, height * 0.055, 0, 0, Math.PI * 2);
      ctx.fill();

      // Bàn đá đọc sách
      ctx.fillStyle = "#8ca0a4";
      ctx.fillRect(width * 0.44, height * 0.73, width * 0.06, height * 0.018);
      ctx.fillRect(width * 0.462, height * 0.748, width * 0.016, height * 0.03);

      // Lá trúc rơi chậm
      ctx.fillStyle = "rgba(164, 214, 172, 0.62)";
      for (const l of leaves) {
        l.x += l.vx * dt;
        l.y += l.vy * dt;
        if (l.y > 1.02) { l.y = -0.02; l.x = 0.25 + Math.random() * 0.72; }
        ctx.save();
        ctx.translate(l.x * width, l.y * height);
        ctx.rotate(l.rot);
        ctx.fillRect(-5, -1.5, 10, 3);
        ctx.restore();
      }
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
})();
