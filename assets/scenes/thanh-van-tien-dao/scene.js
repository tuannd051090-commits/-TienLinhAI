(() => {
  const canvas = document.getElementById("scene");
  const ctx = canvas.getContext("2d", { alpha: false });

  let width = 1920;
  let height = 1080;
  let dpr = 1;

  // Trạng thái đồng bộ từ TienLinhAI qua WallpaperSyncBridge
  const syncState = {
    connected: false,
    paused: false,
    pose: "Idle",
    nx: 0.52,
    ny: 0.79,
    vx: 0,
    vy: 0,
    realmIndex: 0,
    activeSpell: null,
    auraColor: "#b894ff",
    auraIntensity: 0.45,
    lastPacketMs: 0
  };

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

  // Kết nối WebSocket tới WallpaperSyncBridge (tự kết nối lại nếu đứt)
  let reconnectDelay = 1000;
  function connectSyncBridge() {
    const cfg = window.TIENLINH_SYNC || {};
    if (!cfg.ws || !cfg.token) return;
    try {
      const wsUrl = `${cfg.ws}?token=${encodeURIComponent(cfg.token)}`;
      const ws = new WebSocket(wsUrl);
      ws.onopen = () => {
        syncState.connected = true;
        reconnectDelay = 1000;
      };
      ws.onmessage = (ev) => {
        try {
          const p = JSON.parse(ev.data);
          syncState.paused = !!p.Paused;
          syncState.pose = p.Pose || "Idle";
          const sw = Math.max(1, p.ScreenWidth || width);
          const sh = Math.max(1, p.ScreenHeight || height);
          syncState.nx = Math.max(0, Math.min(1, (p.X || 0) / sw));
          syncState.ny = Math.max(0, Math.min(1, (p.Y || 0) / sh));
          syncState.vx = p.VelocityX || 0;
          syncState.vy = p.VelocityY || 0;
          syncState.realmIndex = p.RealmIndex || 0;
          syncState.activeSpell = p.ActiveSpell || null;
          syncState.auraColor = p.AuraColor || "#b894ff";
          syncState.auraIntensity = p.AuraIntensity ?? 0.45;
          syncState.lastPacketMs = performance.now();
        } catch {}
      };
      ws.onclose = () => {
        syncState.connected = false;
        setTimeout(connectSyncBridge, reconnectDelay);
        reconnectDelay = Math.min(10000, reconnectDelay * 1.5);
      };
      ws.onerror = () => {
        try { ws.close(); } catch {}
      };
    } catch {
      setTimeout(connectSyncBridge, reconnectDelay);
    }
  }
  connectSyncBridge();

  // Khởi tạo dữ liệu hạt và mây
  const clouds = Array.from({ length: 14 }, (_, i) => ({
    x: (i / 14) * 1.3 - 0.15,
    y: 0.62 + (i % 5) * 0.065,
    w: 0.18 + (i % 4) * 0.07,
    h: 0.045 + (i % 3) * 0.015,
    speed: 0.004 + (i % 4) * 0.0018,
    alpha: 0.18 + (i % 3) * 0.08,
    layer: i % 2
  }));

  const petals = Array.from({ length: 42 }, (_, i) => ({
    x: Math.random(),
    y: Math.random(),
    size: 3 + (i % 4) * 1.3,
    vx: -0.014 - Math.random() * 0.012,
    vy: 0.018 + Math.random() * 0.016,
    rot: Math.random() * Math.PI * 2,
    vrot: (Math.random() - 0.5) * 1.8,
    phase: Math.random() * Math.PI * 2
  }));

  const qiMotes = Array.from({ length: 34 }, (_, i) => ({
    x: 0.22 + Math.random() * 0.74,
    y: 0.25 + Math.random() * 0.65,
    r: 1.5 + (i % 3) * 1.1,
    speed: 0.006 + Math.random() * 0.008,
    phase: Math.random() * Math.PI * 2,
    gold: i % 3 === 0
  }));

  const waterDrops = Array.from({ length: 28 }, (_, i) => ({
    t: i / 28,
    offset: (Math.random() - 0.5) * 0.018,
    speed: 0.35 + Math.random() * 0.15
  }));

  function getDayFactor() {
    const d = new Date();
    const h = d.getHours() + d.getMinutes() / 60;
    // 0 = đêm, 1 = ngày rực rỡ
    const raw = Math.cos(((h - 13) / 12) * Math.PI) * 0.5 + 0.5;
    return Math.max(0.15, Math.min(1, raw));
  }

  function lerpColor(c1, c2, t) {
    const r = Math.round(c1[0] + (c2[0] - c1[0]) * t);
    const g = Math.round(c1[1] + (c2[1] - c1[1]) * t);
    const b = Math.round(c1[2] + (c2[2] - c1[2]) * t);
    return `rgb(${r},${g},${b})`;
  }

  // Lớp 1: Bầu trời & núi xa (giữ thoáng góc trên trái cho icon Desktop)
  function drawBackground(t, day) {
    const topCol = lerpColor([26, 20, 56], [134, 174, 212], day);
    const midCol = lerpColor([64, 46, 108], [218, 214, 240], day);
    const botCol = lerpColor([96, 68, 128], [250, 224, 228], day);

    const sky = ctx.createLinearGradient(0, 0, 0, height);
    sky.addColorStop(0, topCol);
    sky.addColorStop(0.55, midCol);
    sky.addColorStop(1, botCol);
    ctx.fillStyle = sky;
    ctx.fillRect(0, 0, width, height);

    // Vầng nhật/nguyệt mềm mại phía trên phải (tránh vùng icon góc trái)
    const sunX = width * 0.74;
    const sunY = height * 0.22;
    const sunR = Math.min(width, height) * 0.14;
    const glow = ctx.createRadialGradient(sunX, sunY, sunR * 0.1, sunX, sunY, sunR * 1.9);
    glow.addColorStop(0, day > 0.45 ? "rgba(255, 244, 214, 0.78)" : "rgba(232, 224, 255, 0.65)");
    glow.addColorStop(0.45, day > 0.45 ? "rgba(255, 216, 224, 0.22)" : "rgba(176, 152, 255, 0.18)");
    glow.addColorStop(1, "rgba(255, 255, 255, 0)");
    ctx.fillStyle = glow;
    ctx.beginPath();
    ctx.arc(sunX, sunY, sunR * 1.9, 0, Math.PI * 2);
    ctx.fill();

    // Dãy núi xa mờ ảo
    ctx.fillStyle = day > 0.45 ? "rgba(128, 134, 178, 0.38)" : "rgba(52, 42, 92, 0.55)";
    ctx.beginPath();
    ctx.moveTo(0, height);
    ctx.lineTo(0, height * 0.66);
    ctx.quadraticCurveTo(width * 0.18, height * 0.58, width * 0.34, height * 0.62);
    ctx.quadraticCurveTo(width * 0.50, height * 0.44, width * 0.66, height * 0.56);
    ctx.quadraticCurveTo(width * 0.84, height * 0.42, width, height * 0.58);
    ctx.lineTo(width, height);
    ctx.closePath();
    ctx.fill();
  }

  // Lớp 2: Đỉnh núi tiên lơ lửng tầm trung
  function drawFloatingPeak(cx, cy, w, h, bobPhase, t, day) {
    const by = cy + Math.sin(t * 0.45 + bobPhase) * (height * 0.006);
    const grad = ctx.createLinearGradient(cx, by - h, cx, by + h * 0.8);
    grad.addColorStop(0, day > 0.45 ? "#6d7d96" : "#3a3560");
    grad.addColorStop(1, day > 0.45 ? "#46426b" : "#221b3d");

    ctx.fillStyle = grad;
    ctx.beginPath();
    ctx.moveTo(cx - w * 0.5, by);
    ctx.quadraticCurveTo(cx - w * 0.2, by - h, cx, by - h * 0.85);
    ctx.quadraticCurveTo(cx + w * 0.25, by - h * 0.6, cx + w * 0.5, by);
    ctx.lineTo(cx + w * 0.2, by + h * 0.65);
    ctx.lineTo(cx - w * 0.05, by + h * 0.9);
    ctx.lineTo(cx - w * 0.3, by + h * 0.45);
    ctx.closePath();
    ctx.fill();
  }

  function drawMidground(t, day) {
    drawFloatingPeak(width * 0.38, height * 0.43, width * 0.11, height * 0.13, 0.2, t, day);
    drawFloatingPeak(width * 0.84, height * 0.38, width * 0.13, height * 0.15, 1.7, t, day);
    drawFloatingPeak(width * 0.62, height * 0.32, width * 0.07, height * 0.08, 3.1, t, day);
  }

  // Lớp 3: Biển mây tự nhiên
  function drawClouds(layerIdx, dt) {
    for (const c of clouds) {
      if (c.layer !== layerIdx) continue;
      c.x += c.speed * dt;
      if (c.x > 1.2) c.x = -0.25;

      const x = c.x * width;
      const y = c.y * height;
      const w = c.w * width;
      const h = c.h * height;

      const grad = ctx.createRadialGradient(x, y, w * 0.08, x, y, w * 0.55);
      grad.addColorStop(0, `rgba(255, 245, 252, ${c.alpha})`);
      grad.addColorStop(0.6, `rgba(224, 214, 248, ${c.alpha * 0.55})`);
      grad.addColorStop(1, "rgba(224, 214, 248, 0)");
      ctx.fillStyle = grad;
      ctx.beginPath();
      ctx.ellipse(x, y, w * 0.6, h * 1.1, 0, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // Lớp 4: Thác nước đổ từ tiên đảo
  function drawWaterfall(t, dt) {
    const wx = width * 0.35;
    const wyTop = height * 0.78;
    const wyBot = height * 0.99;
    const wWidth = width * 0.032;

    const wfGrad = ctx.createLinearGradient(wx, wyTop, wx, wyBot);
    wfGrad.addColorStop(0, "rgba(195, 242, 248, 0.85)");
    wfGrad.addColorStop(0.7, "rgba(168, 224, 242, 0.55)");
    wfGrad.addColorStop(1, "rgba(218, 244, 255, 0.05)");
    ctx.fillStyle = wfGrad;
    ctx.fillRect(wx - wWidth * 0.5, wyTop, wWidth, wyBot - wyTop);

    ctx.fillStyle = "rgba(245, 252, 255, 0.65)";
    for (const d of waterDrops) {
      d.t = (d.t + d.speed * dt) % 1;
      const dx = wx + d.offset * width;
      const dy = wyTop + d.t * (wyBot - wyTop);
      ctx.fillRect(dx, dy, 2, 14);
    }

    // Bọt sương dưới chân thác
    const mistR = width * 0.065 + Math.sin(t * 2.1) * 4;
    const mist = ctx.createRadialGradient(wx, wyBot - 10, 4, wx, wyBot - 10, mistR);
    mist.addColorStop(0, "rgba(235, 248, 255, 0.42)");
    mist.addColorStop(1, "rgba(235, 248, 255, 0)");
    ctx.fillStyle = mist;
    ctx.beginPath();
    ctx.arc(wx, wyBot - 10, mistR, 0, Math.PI * 2);
    ctx.fill();
  }

  // Lớp 5: Địa hình đảo chính, bãi đá, cầu đá, đình nghỉ chân, đảo ngự kiếm
  function drawTerrain(day) {
    // Đảo chính (bãi đá bằng phẳng tu luyện)
    const islandGrad = ctx.createLinearGradient(0, height * 0.68, 0, height * 0.98);
    islandGrad.addColorStop(0, day > 0.45 ? "#72a896" : "#3a5c5e");
    islandGrad.addColorStop(0.22, day > 0.45 ? "#5a7c7a" : "#2f4350");
    islandGrad.addColorStop(0.55, "#463d60");
    islandGrad.addColorStop(1, "#241b38");

    ctx.fillStyle = islandGrad;
    ctx.beginPath();
    ctx.moveTo(width * 0.25, height * 0.77);
    ctx.quadraticCurveTo(width * 0.42, height * 0.69, width * 0.62, height * 0.70);
    ctx.quadraticCurveTo(width * 0.74, height * 0.71, width * 0.77, height * 0.77);
    ctx.quadraticCurveTo(width * 0.73, height * 0.87, width * 0.54, height * 0.95);
    ctx.lineTo(width * 0.43, height * 0.97);
    ctx.quadraticCurveTo(width * 0.30, height * 0.88, width * 0.25, height * 0.77);
    ctx.closePath();
    ctx.fill();

    // Bãi đá phẳng trung tâm để đả tọa
    ctx.fillStyle = day > 0.45 ? "rgba(218, 224, 232, 0.38)" : "rgba(154, 150, 198, 0.32)";
    ctx.beginPath();
    ctx.ellipse(width * 0.51, height * 0.76, width * 0.12, height * 0.032, 0, 0, Math.PI * 2);
    ctx.fill();

    // Cầu đá cong nối sang đảo ngự kiếm phía đông
    ctx.strokeStyle = day > 0.45 ? "#c8c2d8" : "#7b739c";
    ctx.lineWidth = Math.max(8, height * 0.015);
    ctx.lineCap = "round";
    ctx.beginPath();
    ctx.moveTo(width * 0.72, height * 0.75);
    ctx.quadraticCurveTo(width * 0.78, height * 0.715, width * 0.83, height * 0.73);
    ctx.stroke();

    // Đảo ngự kiếm phía đông
    ctx.fillStyle = islandGrad;
    ctx.beginPath();
    ctx.ellipse(width * 0.87, height * 0.74, width * 0.075, height * 0.032, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.beginPath();
    ctx.moveTo(width * 0.80, height * 0.745);
    ctx.lineTo(width * 0.87, height * 0.87);
    ctx.lineTo(width * 0.94, height * 0.745);
    ctx.closePath();
    ctx.fill();

    // Đình nghỉ chân cổ phong bên trái đảo chính
    const px = width * 0.36;
    const py = height * 0.73;
    const pw = width * 0.068;
    const ph = height * 0.09;
    // Cột đình
    ctx.strokeStyle = "#6e4246";
    ctx.lineWidth = 4;
    ctx.beginPath();
    ctx.moveTo(px - pw * 0.34, py); ctx.lineTo(px - pw * 0.34, py - ph * 0.65);
    ctx.moveTo(px + pw * 0.34, py); ctx.lineTo(px + pw * 0.34, py - ph * 0.65);
    ctx.stroke();
    // Mái đình cong
    ctx.fillStyle = "#48365e";
    ctx.beginPath();
    ctx.moveTo(px - pw * 0.68, py - ph * 0.6);
    ctx.quadraticCurveTo(px, py - ph * 1.25, px + pw * 0.68, py - ph * 0.6);
    ctx.quadraticCurveTo(px, py - ph * 0.72, px - pw * 0.68, py - ph * 0.6);
    ctx.closePath();
    ctx.fill();
    ctx.strokeStyle = "#e6c37a";
    ctx.lineWidth = 1.4;
    ctx.stroke();
  }

  // Lớp 6: Cây đào nở hoa cổ thụ lay động nhẹ
  function drawPeachTree(t) {
    const tx = width * 0.66;
    const ty = height * 0.735;
    const sway = Math.sin(t * 0.9) * 3;

    // Thân cây
    ctx.strokeStyle = "#4f343c";
    ctx.lineWidth = Math.max(8, width * 0.008);
    ctx.lineCap = "round";
    ctx.beginPath();
    ctx.moveTo(tx, ty);
    ctx.quadraticCurveTo(tx - width * 0.015, ty - height * 0.08, tx + width * 0.01 + sway * 0.3, ty - height * 0.14);
    ctx.stroke();

    // Cành phụ
    ctx.lineWidth = Math.max(4, width * 0.004);
    ctx.beginPath();
    ctx.moveTo(tx - width * 0.005, ty - height * 0.09);
    ctx.quadraticCurveTo(tx - width * 0.045, ty - height * 0.12, tx - width * 0.065 + sway, ty - height * 0.14);
    ctx.stroke();

    // Tán hoa đào hồng phấn
    const clusters = [
      { ox: -0.055, oy: -0.145, r: 0.042 },
      { ox: -0.015, oy: -0.175, r: 0.048 },
      { ox: 0.032, oy: -0.155, r: 0.044 },
      { ox: 0.002, oy: -0.125, r: 0.036 }
    ];
    for (const cl of clusters) {
      const cx = tx + cl.ox * width + sway;
      const cy = ty + cl.oy * height;
      const rad = cl.r * width;
      const g = ctx.createRadialGradient(cx, cy, rad * 0.15, cx, cy, rad);
      g.addColorStop(0, "rgba(255, 206, 224, 0.92)");
      g.addColorStop(0.65, "rgba(244, 162, 194, 0.78)");
      g.addColorStop(1, "rgba(244, 162, 194, 0)");
      ctx.fillStyle = g;
      ctx.beginPath();
      ctx.arc(cx, cy, rad, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // Lớp 7: Cánh hoa đào rơi & hạt linh khí
  function drawParticles(t, dt) {
    const spellBoost = syncState.activeSpell ? 1.8 : 1.0;

    for (const p of petals) {
      p.x += (p.vx * spellBoost + Math.sin(t * 1.4 + p.phase) * 0.006) * dt;
      p.y += p.vy * dt;
      p.rot += p.vrot * dt;
      if (p.y > 1.05 || p.x < -0.05) {
        p.x = 0.25 + Math.random() * 0.85;
        p.y = -0.04;
      }
      ctx.save();
      ctx.translate(p.x * width, p.y * height);
      ctx.rotate(p.rot);
      ctx.fillStyle = "rgba(255, 198, 220, 0.78)";
      ctx.beginPath();
      ctx.ellipse(0, 0, p.size, p.size * 0.55, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    for (const q of qiMotes) {
      q.y -= q.speed * dt;
      if (q.y < 0.15) q.y = 0.92;
      const qx = (q.x + Math.sin(t * 0.8 + q.phase) * 0.01) * width;
      const qy = q.y * height;
      const pulse = 0.45 + 0.45 * Math.sin(t * 2.2 + q.phase);
      ctx.fillStyle = q.gold
        ? `rgba(248, 222, 152, ${pulse * 0.7})`
        : `rgba(192, 168, 255, ${pulse * 0.75})`;
      ctx.beginPath();
      ctx.arc(qx, qy, q.r, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // Lớp 8 & 9: Ánh sáng mềm & phản ứng môi trường khi đả tọa / tuyệt kỹ / đột phá
  function drawLightingAndEnvironmentVfx(t) {
    if (!syncState.connected) return;
    const isMeditating = syncState.pose === "Meditation";
    const isBreakthrough = syncState.pose === "Breakthrough";
    const spell = syncState.activeSpell;
    const isCasting = !!spell || syncState.pose === "Magic" || syncState.pose === "SummonSword" || syncState.pose === "CastHandSeal";
    if (!isMeditating && !isCasting && !isBreakthrough) return;

    const px = syncState.nx * width;
    const py = syncState.ny * height;
    const baseR = Math.min(width, height);

    // Hào quang nền dịu nhẹ (không chớp sáng toàn màn hình)
    const radius = (isBreakthrough ? 0.24 : isCasting ? 0.18 : 0.11) * baseR;
    const pulse = 0.8 + 0.2 * Math.sin(t * 2.8);
    const aura = ctx.createRadialGradient(px, py, 6, px, py, radius * pulse);
    if (isBreakthrough || spell === "ZiXiao") {
      aura.addColorStop(0, "rgba(196, 132, 255, 0.34)");
      aura.addColorStop(0.55, "rgba(243, 215, 146, 0.14)");
    } else if (spell === "WanJian") {
      aura.addColorStop(0, "rgba(156, 232, 255, 0.34)");
      aura.addColorStop(0.55, "rgba(184, 148, 255, 0.12)");
    } else if (spell === "FaXiang") {
      aura.addColorStop(0, "rgba(255, 216, 122, 0.36)");
      aura.addColorStop(0.55, "rgba(196, 132, 255, 0.16)");
    } else {
      aura.addColorStop(0, "rgba(182, 232, 220, 0.28)");
      aura.addColorStop(0.55, "rgba(243, 215, 146, 0.10)");
    }
    aura.addColorStop(1, "rgba(255, 255, 255, 0)");
    ctx.fillStyle = aura;
    ctx.beginPath();
    ctx.arc(px, py, radius * pulse, 0, Math.PI * 2);
    ctx.fill();

    // Vạn Kiếm Quy Tông: kiếm trận xoay quanh Thanh Y
    if (spell === "WanJian") {
      const ringR = baseR * 0.13;
      ctx.save();
      ctx.strokeStyle = "rgba(168, 238, 255, 0.55)";
      ctx.lineWidth = 1.6;
      for (let i = 0; i < 12; i++) {
        const ang = t * 2.4 + (i / 12) * Math.PI * 2;
        const sx = px + Math.cos(ang) * ringR;
        const sy = py + Math.sin(ang) * ringR * 0.65;
        ctx.beginPath();
        ctx.moveTo(sx, sy);
        ctx.lineTo(sx + Math.cos(ang) * 18, sy + Math.sin(ang) * 12);
        ctx.stroke();
      }
      ctx.restore();
    }

    // Tử Tiêu Thần Lôi hoặc Đột Phá: mây kiếp & tia lôi cục bộ + sóng linh lực
    if (spell === "ZiXiao" || isBreakthrough) {
      const waveR = ((t * 0.45) % 1) * baseR * 0.28;
      ctx.strokeStyle = isBreakthrough ? "rgba(243, 215, 146, 0.32)" : "rgba(196, 132, 255, 0.34)";
      ctx.lineWidth = 2;
      ctx.beginPath();
      ctx.ellipse(px, py, waveR, waveR * 0.35, 0, 0, Math.PI * 2);
      ctx.stroke();
    }
  }

  let lastTs = performance.now();
  function frame(ts) {
    const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
    lastTs = ts;

    if (!document.hidden && !syncState.paused) {
      const t = ts / 1000;
      const day = getDayFactor();
      drawBackground(t, day);
      drawMidground(t, day);
      drawClouds(0, dt);
      drawWaterfall(t, dt);
      drawTerrain(day);
      drawClouds(1, dt);
      drawPeachTree(t);
      drawParticles(t, dt);
      drawLightingAndEnvironmentVfx(t);
    }

    requestAnimationFrame(frame);
  }

  requestAnimationFrame(frame);
})();
