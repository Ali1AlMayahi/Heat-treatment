/*
 * Canvas renderers for the Carnot cycle and the Fe-Fe3C / heat-treatment
 * diagrams. Everything is drawn with the 2D context; no chart library.
 */

import {
  fixed,
  formatPressure,
  formatVolume,
  niceScale,
  trimmed
} from "./util.js";
import { equilibriumPhasesAt, upperCriticalTemperature } from "./engine.js";

const FONT = '"Consolas", "SFMono-Regular", "Menlo", "DejaVu Sans Mono", monospace';

const C = {
  ink: "#0b0c0a",
  surface: "#11140f",
  field: "#0d0f0b",
  border: "#2f342a",
  grid: "#21251d",
  text: "#e2e6dc",
  muted: "#8e9688",
  dim: "#60675b",
  accent: "#ffb800",
  phase: "#aeb5a8",
  isentrope: "#bdc3b6"
};

const AMBER = (alpha) => `rgba(255, 184, 0, ${alpha})`;

function setupCanvas(canvas) {
  const width = Math.floor(canvas.clientWidth);
  const height = Math.floor(canvas.clientHeight);
  if (width < 2 || height < 2) return null;

  const dpr = Math.min(window.devicePixelRatio || 1, 2.5);
  const pixelWidth = Math.round(width * dpr);
  const pixelHeight = Math.round(height * dpr);
  if (canvas.width !== pixelWidth || canvas.height !== pixelHeight) {
    canvas.width = pixelWidth;
    canvas.height = pixelHeight;
  }

  const ctx = canvas.getContext("2d");
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.clearRect(0, 0, width, height);
  ctx.fillStyle = C.surface;
  ctx.fillRect(0, 0, width, height);
  return { ctx, width, height };
}

function border(ctx, width, height) {
  ctx.strokeStyle = C.border;
  ctx.lineWidth = 1;
  ctx.strokeRect(0.5, 0.5, width - 1, height - 1);
}

function text(ctx, value, x, y, options = {}) {
  const {
    size = 10,
    color = C.text,
    weight = 400,
    align = "left",
    baseline = "alphabetic",
    alpha = 1
  } = options;
  ctx.save();
  ctx.globalAlpha = alpha;
  ctx.fillStyle = color;
  ctx.font = `${weight} ${size}px ${FONT}`;
  ctx.textAlign = align;
  ctx.textBaseline = baseline;
  ctx.fillText(value, x, y);
  ctx.restore();
}

function fitText(ctx, value, maxWidth, size = 8) {
  ctx.save();
  ctx.font = `400 ${size}px ${FONT}`;
  if (ctx.measureText(value).width <= maxWidth) {
    ctx.restore();
    return value;
  }
  let clipped = value;
  while (clipped.length > 1 && ctx.measureText(clipped + "…").width > maxWidth) {
    clipped = clipped.slice(0, -1);
  }
  ctx.restore();
  return clipped + "…";
}

function dash(ctx, pattern) {
  ctx.setLineDash(pattern);
}

function solid(ctx) {
  ctx.setLineDash([]);
}

function arrow(ctx, x, y, angle, color, size = 7) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(angle);
  ctx.fillStyle = color;
  ctx.beginPath();
  ctx.moveTo(size * 0.65, 0);
  ctx.lineTo(-size * 0.55, size * 0.42);
  ctx.lineTo(-size * 0.55, -size * 0.42);
  ctx.closePath();
  ctx.fill();
  ctx.restore();
}

function chip(ctx, label, x, y, color, align = "left") {
  ctx.save();
  ctx.font = `400 8px ${FONT}`;
  const w = ctx.measureText(label).width + 8;
  const h = 15;
  const left = align === "center" ? x - w / 2 : align === "right" ? x - w : x;
  const top = y - h / 2;
  ctx.fillStyle = "rgba(11, 12, 10, 0.88)";
  ctx.fillRect(left, top, w, h);
  ctx.strokeStyle = AMBER(0.22);
  ctx.lineWidth = 1;
  ctx.strokeRect(left + 0.5, top + 0.5, w - 1, h - 1);
  text(ctx, label, left + 4, y + 0.5, { size: 8, color, baseline: "middle" });
  ctx.restore();
}

/* ------------------------------------------------------------------------- */
/* Carnot cycle                                                              */
/* ------------------------------------------------------------------------- */

function carnotGeometry(width, height, result, mode) {
  const left = 64;
  const right = 26;
  const top = 66;
  const bottom = Math.min(118, Math.max(96, height * 0.22));
  const plot = {
    x: left,
    y: top,
    w: Math.max(40, width - left - right),
    h: Math.max(40, height - top - bottom)
  };

  let xScale;
  let yScale;
  if (mode === "pv") {
    const v3 = result.states[2].volumeM3;
    const p1 = result.states[0].pressureKPa;
    xScale = niceScale(0, Math.max(v3 * 1.08, v3 + 1e-9), 6);
    yScale = niceScale(0, Math.max(p1 * 1.08, p1 + 1e-9), 6);
  } else {
    const ds = Math.max(1e-9, result.entropyChangeKJPerK);
    xScale = niceScale(0, ds * 1.08, 6);
    yScale = niceScale(0, result.input.hotReservoirK * 1.08, 6);
  }
  return { plot, xScale, yScale };
}

function mapX(geometry, value) {
  return geometry.plot.x + (value / geometry.xScale.max) * geometry.plot.w;
}

function mapY(geometry, value) {
  return geometry.plot.y + geometry.plot.h - (value / geometry.yScale.max) * geometry.plot.h;
}

function buildCarnotSamples(result) {
  const [s1, s2, s3, s4] = result.states;
  const m = result.input.massKg;
  const r = result.input.gasConstantKJkgK;
  const gamma = result.input.gamma;
  const ds = result.entropyChangeKJPerK;
  const samples = [];
  const steps = 110;

  for (let process = 0; process < 4; process++) {
    for (let i = 0; i <= steps; i++) {
      const f = i / steps;
      let v;
      let p;
      let t;
      let s;

      if (process === 0) {
        v = s1.volumeM3 + (s2.volumeM3 - s1.volumeM3) * f;
        p = (m * r * s1.temperatureK) / v;
        t = s1.temperatureK;
        s = m * r * Math.log(v / s1.volumeM3);
      } else if (process === 1) {
        v = s2.volumeM3 * Math.pow(s3.volumeM3 / s2.volumeM3, f);
        p = s2.pressureKPa * Math.pow(s2.volumeM3 / v, gamma);
        t = s1.temperatureK * Math.pow(v / s2.volumeM3, 1 - gamma);
        s = ds;
      } else if (process === 2) {
        v = s3.volumeM3 + (s4.volumeM3 - s3.volumeM3) * f;
        p = (m * r * s3.temperatureK) / v;
        t = s3.temperatureK;
        /* Compression returns entropy from ΔS at state 3 to zero at state 4. */
        s = ds + m * r * Math.log(v / s3.volumeM3);
      } else {
        v = s4.volumeM3 * Math.pow(s1.volumeM3 / s4.volumeM3, f);
        p = s4.pressureKPa * Math.pow(s4.volumeM3 / v, gamma);
        t = s3.temperatureK * Math.pow(v / s4.volumeM3, 1 - gamma);
        s = 0;
      }

      samples.push({ process, volume: v, pressure: p, temperature: t, entropy: s });
    }
  }
  return samples;
}

function processName(index) {
  switch (index) {
    case 0:
      return "1→2  Isothermal expansion";
    case 1:
      return "2→3  Isentropic expansion";
    case 2:
      return "3→4  Isothermal compression";
    case 3:
      return "4→1  Isentropic compression";
    default:
      return "Cycle process";
  }
}

function shortName(index) {
  return ["1→2", "2→3", "3→4", "4→1"][index] ?? "—";
}

function tickLabel(value, step) {
  const decimals = step >= 1 ? 0 : step >= 0.1 ? 1 : step >= 0.01 ? 2 : 3;
  return value.toFixed(decimals);
}

function drawCarnotHeader(ctx, width, result, mode) {
  text(ctx, mode === "pv" ? "P–V CARNOT CYCLE" : "T–S CARNOT CYCLE", 18, 25, {
    size: 12,
    weight: 700,
    color: C.text
  });
  text(ctx, "IDEAL GAS · REVERSIBLE CYCLE", 18, 41, {
    size: 8,
    color: C.dim
  });

  if (result?.valid && width >= 560) {
    const input = result.input;
    const meta =
      `${input.workingFluid.toUpperCase()}  ·  γ ${trimmed(input.gamma, 3)}  ·  R ${trimmed(input.gasConstantKJkgK, 4)}` +
      `  ·  m ${trimmed(input.massKg, 6)} kg  ·  ${trimmed(input.cyclesPerMinute, 1)} cycles/min`;
    text(ctx, fitText(ctx, meta, Math.max(80, width - 330), 8), width - 18, 24, {
      size: 8,
      color: C.muted,
      align: "right"
    });
  }
}

function drawCarnotInvalid(ctx, width, height, message) {
  const x = 18;
  const y = 64;
  const w = width - 36;
  const h = height - 82;
  ctx.fillStyle = C.ink;
  ctx.fillRect(x, y, w, h);
  dash(ctx, [5, 4]);
  ctx.strokeStyle = C.border;
  ctx.strokeRect(x + 0.5, y + 0.5, w - 1, h - 1);
  solid(ctx);
  text(ctx, "VALID INPUT REQUIRED", x + 18, y + 26, {
    size: 10,
    weight: 700,
    color: C.accent
  });
  wrapText(ctx, message, x + 18, y + 48, w - 36, 15, 9, C.muted);
}

function wrapText(ctx, message, x, y, maxWidth, lineHeight, size, color) {
  ctx.save();
  ctx.font = `400 ${size}px ${FONT}`;
  const words = String(message).split(/\s+/);
  let line = "";
  let cursorY = y;
  for (const word of words) {
    const candidate = line ? line + " " + word : word;
    if (ctx.measureText(candidate).width > maxWidth && line) {
      text(ctx, line, x, cursorY, { size, color });
      line = word;
      cursorY += lineHeight;
    } else {
      line = candidate;
    }
  }
  if (line) text(ctx, line, x, cursorY, { size, color });
  ctx.restore();
}

export function drawCarnot(canvas, result, mode, cursor) {
  const surface = setupCanvas(canvas);
  if (!surface) return;
  const { ctx, width, height } = surface;

  border(ctx, width, height);
  drawCarnotHeader(ctx, width, result, mode);

  if (!result || !result.valid || result.states.length < 4) {
    drawCarnotInvalid(ctx, width, height, result?.message || "No calculation available.");
    return;
  }

  const geometry = carnotGeometry(width, height, result, mode);
  const { plot, xScale, yScale } = geometry;
  if (plot.w < 60 || plot.h < 60) return;

  /* Plot background and grid. */
  ctx.fillStyle = C.ink;
  ctx.fillRect(plot.x, plot.y, plot.w, plot.h);

  ctx.save();
  ctx.beginPath();
  ctx.rect(plot.x, plot.y, plot.w, plot.h);
  ctx.clip();

  for (const tick of xScale.ticks) {
    const x = mapX(geometry, tick);
    ctx.strokeStyle = C.grid;
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(x, plot.y);
    ctx.lineTo(x, plot.y + plot.h);
    ctx.stroke();
  }
  for (const tick of yScale.ticks) {
    const y = mapY(geometry, tick);
    ctx.strokeStyle = C.grid;
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(plot.x, y);
    ctx.lineTo(plot.x + plot.w, y);
    ctx.stroke();
  }

  /* Axis lines. */
  ctx.strokeStyle = C.dim;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(plot.x + 0.5, plot.y);
  ctx.lineTo(plot.x + 0.5, plot.y + plot.h);
  ctx.lineTo(plot.x + plot.w, plot.y + plot.h);
  ctx.stroke();

  const samples = buildCarnotSamples(result);

  /* Cycle fill. */
  ctx.beginPath();
  samples.forEach((sample, index) => {
    const x = mapX(geometry, mode === "pv" ? sample.volume : sample.entropy);
    const y = mapY(geometry, mode === "pv" ? sample.pressure : sample.temperature);
    if (index === 0) ctx.moveTo(x, y);
    else ctx.lineTo(x, y);
  });
  ctx.closePath();
  ctx.fillStyle = AMBER(0.045);
  ctx.fill();

  /* Process curves. */
  for (let process = 0; process < 4; process++) {
    const curve = samples.filter((sample) => sample.process === process);
    const isothermal = process === 0 || process === 2;
    ctx.beginPath();
    curve.forEach((sample, index) => {
      const x = mapX(geometry, mode === "pv" ? sample.volume : sample.entropy);
      const y = mapY(geometry, mode === "pv" ? sample.pressure : sample.temperature);
      if (index === 0) ctx.moveTo(x, y);
      else ctx.lineTo(x, y);
    });
    ctx.strokeStyle = isothermal ? C.accent : C.isentrope;
    ctx.lineWidth = isothermal ? 2.1 : 1.5;
    if (isothermal) {
      ctx.shadowColor = AMBER(0.35);
      ctx.shadowBlur = 8;
    }
    ctx.stroke();
    ctx.shadowBlur = 0;
  }

  /* Direction arrows. */
  for (let process = 0; process < 4; process++) {
    const curve = samples.filter((sample) => sample.process === process);
    const index = Math.floor(curve.length * 0.56);
    const a = curve[Math.max(0, index - 1)];
    const b = curve[Math.min(curve.length - 1, index + 1)];
    const ax = mapX(geometry, mode === "pv" ? a.volume : a.entropy);
    const ay = mapY(geometry, mode === "pv" ? a.pressure : a.temperature);
    const bx = mapX(geometry, mode === "pv" ? b.volume : b.entropy);
    const by = mapY(geometry, mode === "pv" ? b.pressure : b.temperature);
    const angle = Math.atan2(by - ay, bx - ax);
    arrow(ctx, (ax + bx) / 2, (ay + by) / 2, angle, process === 0 || process === 2 ? C.accent : C.isentrope, 7.5);
  }

  ctx.restore();

  /* Ticks and axis captions. */
  ctx.font = `400 8px ${FONT}`;
  for (const tick of xScale.ticks) {
    const x = mapX(geometry, tick);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(x, plot.y + plot.h);
    ctx.lineTo(x, plot.y + plot.h + 4);
    ctx.stroke();
    text(ctx, tickLabel(tick, xScale.step), x, plot.y + plot.h + 16, {
      size: 8,
      color: C.muted,
      align: "center"
    });
  }
  for (const tick of yScale.ticks) {
    const y = mapY(geometry, tick);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(plot.x - 4, y);
    ctx.lineTo(plot.x, y);
    ctx.stroke();
    text(ctx, tickLabel(tick, yScale.step), plot.x - 10, y, {
      size: 8,
      color: C.muted,
      align: "right",
      baseline: "middle"
    });
  }

  text(
    ctx,
    mode === "pv" ? "VOLUME V  [m³]" : "ENTROPY S−S₁  [kJ/K]",
    plot.x + plot.w / 2,
    plot.y + plot.h + 36,
    { size: 8, color: C.muted, align: "center" }
  );

  ctx.save();
  ctx.translate(16, plot.y + plot.h / 2);
  ctx.rotate(-Math.PI / 2);
  text(ctx, mode === "pv" ? "PRESSURE P  [kPa]" : "TEMPERATURE T  [K]", 0, 0, {
    size: 8,
    color: C.muted,
    align: "center",
    baseline: "middle"
  });
  ctx.restore();

  /* Short process tags. */
  for (let process = 0; process < 4; process++) {
    const curve = samples.filter((sample) => sample.process === process);
    const mid = curve[Math.floor(curve.length * 0.5)];
    const mx = mapX(geometry, mode === "pv" ? mid.volume : mid.entropy);
    const my = mapY(geometry, mode === "pv" ? mid.pressure : mid.temperature);
    let ox = 0;
    let oy = 0;
    if (mode === "pv") {
      if (process === 0) {
        ox = 12;
        oy = -14;
      } else if (process === 1) {
        ox = 12;
        oy = 4;
      } else if (process === 2) {
        ox = 0;
        oy = 18;
      } else {
        ox = -12;
        oy = 4;
      }
    } else {
      if (process === 0) oy = -18;
      else if (process === 1) ox = 20;
      else if (process === 2) oy = 20;
      else ox = -20;
    }
    const color = process === 0 || process === 2 ? C.accent : C.isentrope;
    const align =
      mode === "pv" ? "left" : process === 1 ? "left" : process === 3 ? "right" : "center";
    chip(ctx, shortName(process), mx + ox, my + oy, color, align);
  }

  /* State points. */
  const centroid = result.states.reduce(
    (acc, state) => {
      acc.x += mapX(geometry, mode === "pv" ? state.volumeM3 : state.entropyKJPerK) / 4;
      acc.y += mapY(geometry, mode === "pv" ? state.pressureKPa : state.temperatureK) / 4;
      return acc;
    },
    { x: 0, y: 0 }
  );

  for (const state of result.states) {
    const x = mapX(geometry, mode === "pv" ? state.volumeM3 : state.entropyKJPerK);
    const y = mapY(geometry, mode === "pv" ? state.pressureKPa : state.temperatureK);
    let dx = x - centroid.x;
    let dy = y - centroid.y;
    const length = Math.hypot(dx, dy) || 1;
    dx = (dx / length) * 16;
    dy = (dy / length) * 16;
    const lx = Math.max(plot.x + 10, Math.min(plot.x + plot.w - 10, x + dx));
    const ly = Math.max(plot.y + 10, Math.min(plot.y + plot.h - 10, y + dy));

    ctx.fillStyle = C.ink;
    ctx.beginPath();
    ctx.arc(x, y, 8.5, 0, Math.PI * 2);
    ctx.fill();
    ctx.strokeStyle = C.accent;
    ctx.lineWidth = 1.6;
    ctx.stroke();

    text(ctx, String(state.index), lx, ly + 0.5, {
      size: 9,
      weight: 700,
      color: C.accent,
      align: "center",
      baseline: "middle"
    });
  }

  /* Legend in two rows. */
  const items = [
    { color: C.accent, label: "1→2  ISOTHERMAL EXPANSION" },
    { color: C.isentrope, label: "2→3  ISENTROPIC EXPANSION" },
    { color: C.accent, label: "3→4  ISOTHERMAL COMPRESSION" },
    { color: C.isentrope, label: "4→1  ISENTROPIC COMPRESSION" }
  ];
  const columnWidth = (width - 36) / 2;
  items.forEach((item, index) => {
    const column = index % 2;
    const row = Math.floor(index / 2);
    const x = 18 + column * columnWidth;
    const y = height - 40 + row * 17;
    ctx.strokeStyle = item.color;
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(x, y - 3);
    ctx.lineTo(x + 13, y - 3);
    ctx.stroke();
    text(ctx, item.label, x + 19, y, { size: 7.5, color: C.muted });
  });

  /* Cursor inspection. */
  if (cursor) {
    const info = nearestCarnotSample(geometry, samples, mode, cursor.x, cursor.y);
    if (info) {
      const x = mapX(geometry, mode === "pv" ? info.sample.volume : info.sample.entropy);
      const y = mapY(geometry, mode === "pv" ? info.sample.pressure : info.sample.temperature);

      dash(ctx, [3, 3]);
      ctx.strokeStyle = AMBER(0.35);
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(plot.x, y);
      ctx.lineTo(x, y);
      ctx.lineTo(x, plot.y + plot.h);
      ctx.stroke();
      solid(ctx);

      ctx.fillStyle = C.accent;
      ctx.beginPath();
      ctx.arc(x, y, 4, 0, Math.PI * 2);
      ctx.fill();

      const line1 = processName(info.sample.process);
      const line2 =
        mode === "pv"
          ? `V ${formatVolume(info.sample.volume)} m³   P ${formatPressure(info.sample.pressure)} kPa`
          : `S−S₁ ${fixed(info.sample.entropy, 4)} kJ/K   T ${fixed(info.sample.temperature, 1)} K`;

      ctx.save();
      ctx.font = `400 8px ${FONT}`;
      const boxW = Math.max(ctx.measureText(line1).width, ctx.measureText(line2).width) + 18;
      ctx.font = `700 8px ${FONT}`;
      const boxWidth = Math.max(boxW, ctx.measureText(line1).width + 18);
      const boxH = 38;
      let bx = x + 14;
      let by = y - boxH - 12;
      if (bx + boxWidth > width - 8) bx = x - boxWidth - 14;
      if (by < 4) by = y + 14;
      if (by + boxH > height - 4) by = height - boxH - 4;
      ctx.fillStyle = "rgba(11, 12, 10, 0.96)";
      ctx.fillRect(bx, by, boxWidth, boxH);
      ctx.strokeStyle = AMBER(0.65);
      ctx.lineWidth = 1;
      ctx.strokeRect(bx + 0.5, by + 0.5, boxWidth - 1, boxH - 1);
      text(ctx, line1, bx + 8, by + 13, { size: 8, weight: 700, color: C.accent });
      text(ctx, line2, bx + 8, by + 27, { size: 8, color: C.text });
      ctx.restore();
    }
  }
}

function nearestCarnotSample(geometry, samples, mode, x, y) {
  let best = null;
  let bestDistance = 18 * 18;
  for (const sample of samples) {
    const sx = mapX(geometry, mode === "pv" ? sample.volume : sample.entropy);
    const sy = mapY(geometry, mode === "pv" ? sample.pressure : sample.temperature);
    const dx = sx - x;
    const dy = sy - y;
    const distance = dx * dx + dy * dy;
    if (distance < bestDistance) {
      bestDistance = distance;
      best = sample;
    }
  }
  return best ? { sample: best, distance: Math.sqrt(bestDistance) } : null;
}

export function carnotCursorInfo(canvas, result, mode, x, y) {
  if (!result?.valid || result.states.length < 4) return null;
  const width = canvas.clientWidth;
  const height = canvas.clientHeight;
  const geometry = carnotGeometry(width, height, result, mode);
  const { plot } = geometry;
  if (x < plot.x || x > plot.x + plot.w || y < plot.y || y > plot.y + plot.h) return null;

  const samples = buildCarnotSamples(result);
  const info = nearestCarnotSample(geometry, samples, mode, x, y);
  if (!info) return null;

  const sample = info.sample;
  const label = processName(sample.process);
  const detail =
    mode === "pv"
      ? `V ${formatVolume(sample.volume)} m³ · P ${formatPressure(sample.pressure)} kPa`
      : `S−S₁ ${fixed(sample.entropy, 4)} kJ/K · T ${fixed(sample.temperature, 1)} K`;
  return {
    x,
    y,
    processIndex: sample.process,
    label,
    detail,
    text: `${label} · ${detail}`,
    sample
  };
}

/* ------------------------------------------------------------------------- */
/* Steel diagrams                                                            */
/* ------------------------------------------------------------------------- */

function steelGeometry(width, height) {
  const left = 64;
  const right = 26;
  const top = 66;
  const bottom = 118;
  return {
    x: left,
    y: top,
    w: Math.max(40, width - left - right),
    h: Math.max(40, height - top - bottom)
  };
}

function steelX(plot, carbon) {
  return plot.x + (Math.max(0, Math.min(6.67, carbon)) / 6.67) * plot.w;
}

function steelY(plot, temperature) {
  return plot.y + plot.h - (Math.max(0, Math.min(1600, temperature)) / 1600) * plot.h;
}

function cycleY(plot, temperature, maxTemperature) {
  const bounded = Math.max(0, Math.min(maxTemperature, temperature));
  return plot.y + plot.h - (bounded / maxTemperature) * plot.h;
}

function drawSteelHeader(ctx, width, result, mode) {
  text(ctx, mode === "phase" ? "Fe–Fe₃C PHASE DIAGRAM" : "TEMPERATURE–TIME CYCLE", 18, 25, {
    size: 12,
    weight: 700,
    color: C.text
  });
  text(
    ctx,
    mode === "phase" ? "PLAIN-CARBON SYSTEM · SIMPLIFIED EQUILIBRIA" : "SCHEMATIC CYCLE · COOLING-MEDIUM COMPARISON",
    18,
    41,
    { size: 8, color: C.dim }
  );

  if (result?.valid && width >= 560) {
    const meta =
      `${trimmed(result.input.carbonWtPct, 3)} wt% C  ·  ${fixed(result.processTemperatureC, 0)} °C  ·  ` +
      result.processTitle.toUpperCase();
    text(ctx, fitText(ctx, meta, Math.max(80, width - 300), 8), width - 18, 24, {
      size: 8,
      color: C.muted,
      align: "right"
    });
  }
}

function drawSteelAxes(ctx, plot, mode, width, height) {
  ctx.strokeStyle = C.dim;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(plot.x + 0.5, plot.y);
  ctx.lineTo(plot.x + 0.5, plot.y + plot.h);
  ctx.lineTo(plot.x + plot.w, plot.y + plot.h);
  ctx.stroke();

  text(
    ctx,
    mode === "phase" ? "CARBON CONTENT  [wt% C]" : "ELAPSED TIME  [min]",
    plot.x + plot.w / 2,
    plot.y + plot.h + 36,
    { size: 8, color: C.muted, align: "center" }
  );

  ctx.save();
  ctx.translate(16, plot.y + plot.h / 2);
  ctx.rotate(-Math.PI / 2);
  text(ctx, "TEMPERATURE  [°C]", 0, 0, {
    size: 8,
    color: C.muted,
    align: "center",
    baseline: "middle"
  });
  ctx.restore();
}

function drawPhaseFooter(ctx, width, height, result) {
  const ruleY = height - 70;
  ctx.strokeStyle = C.border;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(18, ruleY + 0.5);
  ctx.lineTo(width - 18, ruleY + 0.5);
  ctx.stroke();

  text(ctx, "PHASES AT MARKER", 18, ruleY + 14, { size: 7.5, color: C.dim });
  text(ctx, fitText(ctx, result.equilibriumPhases, width - 36, 7.5), 18, ruleY + 28, {
    size: 7.5,
    color: C.accent
  });
  const line2 =
    `PROCESS ${result.processTitle.toUpperCase()}  ·  RANGE ${result.recommendedRange}` +
    `  ·  ${result.alloyCategory.toUpperCase()}`;
  text(ctx, fitText(ctx, line2, width - 36, 7.5), 18, ruleY + 42, { size: 7.5, color: C.muted });
  text(
    ctx,
    fitText(ctx, "ENVELOPE: HARDEN +30–40 / NORMALISE +30–55 / ANNEAL +30 / SPHEROIDISE A1−30 °C", width - 36, 7.5),
    18,
    ruleY + 56,
    { size: 7.5, color: C.dim }
  );
}

function regionLabel(ctx, plot, carbon, temperature, label) {
  text(ctx, label, steelX(plot, carbon), steelY(plot, temperature), {
    size: 7.5,
    color: C.muted,
    alpha: 0.78
  });
}

function pointMarker(ctx, plot, carbon, temperature, label) {
  const x = steelX(plot, carbon);
  const y = steelY(plot, temperature);
  ctx.fillStyle = C.accent;
  ctx.beginPath();
  ctx.arc(x, y, 2.4, 0, Math.PI * 2);
  ctx.fill();
  text(ctx, label, x + 6, y - 6, { size: 7.5, color: C.accent });
}

function drawPhaseDiagram(ctx, width, height, result, cursor) {
  const plot = steelGeometry(width, height);
  if (plot.w < 60 || plot.h < 60) return;
  const compact = width < 560;
  const shortPlot = plot.h < 380;

  ctx.fillStyle = C.ink;
  ctx.fillRect(plot.x, plot.y, plot.w, plot.h);

  ctx.save();
  ctx.beginPath();
  ctx.rect(plot.x, plot.y, plot.w, plot.h);
  ctx.clip();

  /* Grid. */
  ctx.strokeStyle = C.grid;
  ctx.lineWidth = 1;
  for (let carbon = 0; carbon <= 6; carbon++) {
    const x = steelX(plot, carbon);
    ctx.beginPath();
    ctx.moveTo(x, plot.y);
    ctx.lineTo(x, plot.y + plot.h);
    ctx.stroke();
  }
  for (let temperature = 0; temperature <= 1600; temperature += 200) {
    const y = steelY(plot, temperature);
    ctx.beginPath();
    ctx.moveTo(plot.x, y);
    ctx.lineTo(plot.x + plot.w, y);
    ctx.stroke();
  }

  /* Heat-treatment envelope: upper critical +30 to +55 °C. */
  const lower = [];
  const upper = [];
  for (let carbon = 0; carbon <= 2.0001; carbon += 0.02) {
    const critical = upperCriticalTemperature(carbon);
    if (critical === null) continue;
    lower.push({ x: steelX(plot, carbon), y: steelY(plot, critical + 30) });
    upper.push({ x: steelX(plot, carbon), y: steelY(plot, critical + 55) });
  }
  if (lower.length > 1) {
    ctx.beginPath();
    upper.forEach((point, index) => (index === 0 ? ctx.moveTo(point.x, point.y) : ctx.lineTo(point.x, point.y)));
    for (let index = lower.length - 1; index >= 0; index--) {
      ctx.lineTo(lower[index].x, lower[index].y);
    }
    ctx.closePath();
    ctx.fillStyle = AMBER(0.055);
    ctx.fill();

    dash(ctx, [4, 4]);
    ctx.strokeStyle = AMBER(0.28);
    ctx.lineWidth = 1;
    for (let index = 0; index < lower.length - 1; index++) {
      ctx.beginPath();
      ctx.moveTo(lower[index].x, lower[index].y);
      ctx.lineTo(lower[index + 1].x, lower[index + 1].y);
      ctx.stroke();
      ctx.beginPath();
      ctx.moveTo(upper[index].x, upper[index].y);
      ctx.lineTo(upper[index + 1].x, upper[index + 1].y);
      ctx.stroke();
    }
    solid(ctx);
  }

  /* Spheroidising band. */
  const spheroidTop = steelY(plot, 713);
  const spheroidBottom = steelY(plot, 693);
  ctx.fillStyle = AMBER(0.09);
  ctx.fillRect(steelX(plot, 0.6), spheroidTop, steelX(plot, 2.0) - steelX(plot, 0.6), spheroidBottom - spheroidTop);

  /* Phase boundaries. */
  ctx.strokeStyle = C.phase;
  ctx.lineWidth = 1.4;
  ctx.beginPath();
  ctx.moveTo(steelX(plot, 0), steelY(plot, 723));
  ctx.lineTo(steelX(plot, 6.67), steelY(plot, 723));
  ctx.moveTo(steelX(plot, 0), steelY(plot, 911));
  ctx.lineTo(steelX(plot, 0.8), steelY(plot, 723));
  ctx.lineTo(steelX(plot, 2.0), steelY(plot, 1147));
  ctx.moveTo(steelX(plot, 2.0), steelY(plot, 1147));
  ctx.lineTo(steelX(plot, 6.67), steelY(plot, 1147));
  ctx.moveTo(steelX(plot, 0), steelY(plot, 1538));
  ctx.lineTo(steelX(plot, 4.3), steelY(plot, 1147));
  ctx.lineTo(steelX(plot, 6.67), steelY(plot, 1250));
  ctx.moveTo(steelX(plot, 0.8), steelY(plot, 723));
  ctx.lineTo(steelX(plot, 0.8), steelY(plot, 0));
  ctx.stroke();

  dash(ctx, [2, 4]);
  ctx.strokeStyle = C.border;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(steelX(plot, 2.0), steelY(plot, 0));
  ctx.lineTo(steelX(plot, 2.0), steelY(plot, 1538));
  ctx.moveTo(steelX(plot, 0.8), steelY(plot, 723));
  ctx.lineTo(steelX(plot, 0.8), steelY(plot, 1147));
  ctx.stroke();

  dash(ctx, [5, 4]);
  ctx.strokeStyle = "rgba(142, 150, 136, 0.55)";
  ctx.beginPath();
  ctx.moveTo(steelX(plot, 0), steelY(plot, 769));
  ctx.lineTo(steelX(plot, 0.6), steelY(plot, 769));
  ctx.stroke();
  solid(ctx);

  /* Region labels are omitted on narrow canvases where they would collide. */
  if (!compact) {
    regionLabel(ctx, plot, 0.35, 430, "α + Fe3C");
    regionLabel(ctx, plot, 1.45, 390, "α + Fe3C");
    regionLabel(ctx, plot, 3.6, 380, "Pearlite + Fe3C / white cast iron");
    regionLabel(ctx, plot, 0.3, 790, "α + γ");
    regionLabel(ctx, plot, 1.4, 900, "γ + Fe3C");
    regionLabel(ctx, plot, 3.1, 900, "γ + Fe3C (ledeburite)");
    regionLabel(ctx, plot, 0.95, 1085, "Austenite γ");
    regionLabel(ctx, plot, 0.35, 1450, "Liquid + γ");
    regionLabel(ctx, plot, 2.9, 1180, "Liquid + γ");
    regionLabel(ctx, plot, 5.5, 1170, "Liquid + Fe3C");
    regionLabel(ctx, plot, 2.5, 1480, "Liquid");
    regionLabel(ctx, plot, 5.3, 520, "Fe3C + pearlite");
  }

  /* Critical labels and reference points. */
  text(ctx, compact ? "A1 723" : "A1 723 °C", plot.x + plot.w - 6, steelY(plot, 723) - 6, {
    size: 7.5,
    color: C.muted,
    align: "right"
  });
  text(ctx, compact ? "1147" : "1147 °C eutectic", plot.x + plot.w - 6, steelY(plot, 1147) - 6, {
    size: 7.5,
    color: C.muted,
    align: "right"
  });
  pointMarker(ctx, plot, 0.8, 723, compact ? "0.8" : "S  0.8 / 723");
  pointMarker(ctx, plot, 4.3, 1147, compact ? "4.3" : "4.3 / 1147");
  pointMarker(ctx, plot, 2.0, 1147, compact ? "2.0" : "E  2.0");

  /* Treatment callouts need vertical room; the footer repeats the envelope. */
  if (!compact && !shortPlot) {
    text(ctx, "HARDEN / NORMALISE / ANNEAL ENVELOPE", steelX(plot, 1.18), steelY(plot, 1015), {
      size: 7.5,
      color: AMBER(0.75)
    });
    text(ctx, "A3/Acm +30…55 °C", steelX(plot, 1.18), steelY(plot, 985), {
      size: 7.5,
      color: AMBER(0.55)
    });
    text(ctx, "SPHEROIDISE  A1 −30 °C", steelX(plot, 1.12), steelY(plot, 660), {
      size: 7.5,
      color: AMBER(0.75)
    });
  }

  /* Selected marker with crosshair and callout. */
  const carbon = result.input.carbonWtPct;
  const temperature = result.processTemperatureC;
  const mx = steelX(plot, carbon);
  const my = steelY(plot, temperature);

  dash(ctx, [4, 4]);
  ctx.strokeStyle = AMBER(0.45);
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(plot.x, my);
  ctx.lineTo(plot.x + plot.w, my);
  ctx.moveTo(mx, plot.y);
  ctx.lineTo(mx, plot.y + plot.h);
  ctx.stroke();
  solid(ctx);

  ctx.fillStyle = C.ink;
  ctx.beginPath();
  ctx.arc(mx, my, 9, 0, Math.PI * 2);
  ctx.fill();
  ctx.strokeStyle = C.accent;
  ctx.lineWidth = 2.2;
  ctx.beginPath();
  ctx.arc(mx, my, 7, 0, Math.PI * 2);
  ctx.stroke();
  ctx.fillStyle = C.accent;
  ctx.beginPath();
  ctx.arc(mx, my, 2.2, 0, Math.PI * 2);
  ctx.fill();

  const label = compact
    ? `MARKER ${trimmed(carbon, 2)}% C / ${fixed(temperature, 0)} °C`
    : `MARKER  ${trimmed(carbon, 3)} wt% C  /  ${fixed(temperature, 0)} °C`;
  ctx.save();
  ctx.font = `400 8px ${FONT}`;
  const labelWidth = ctx.measureText(label).width + 14;
  const labelHeight = 20;
  let lx = mx + 13;
  let ly = my - 30;
  if (lx + labelWidth > plot.x + plot.w - 6) lx = mx - labelWidth - 13;
  if (ly < plot.y + 4) ly = my + 12;
  if (ly + labelHeight > plot.y + plot.h - 4) ly = plot.y + plot.h - labelHeight - 4;
  lx = Math.max(plot.x + 4, lx);
  ctx.fillStyle = "rgba(11, 12, 10, 0.95)";
  ctx.fillRect(lx, ly, labelWidth, labelHeight);
  ctx.strokeStyle = C.accent;
  ctx.lineWidth = 1;
  ctx.strokeRect(lx + 0.5, ly + 0.5, labelWidth - 1, labelHeight - 1);
  text(ctx, label, lx + 7, ly + 13.5, { size: 8, color: C.text });
  ctx.restore();

  /* Hover crosshair. */
  if (cursor) {
    const cx = Math.max(plot.x, Math.min(plot.x + plot.w, cursor.x));
    const cy = Math.max(plot.y, Math.min(plot.y + plot.h, cursor.y));
    dash(ctx, [2, 3]);
    ctx.strokeStyle = "rgba(226, 230, 220, 0.25)";
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(plot.x, cy);
    ctx.lineTo(cx, cy);
    ctx.moveTo(cx, plot.y);
    ctx.lineTo(cx, plot.y + plot.h);
    ctx.stroke();
    solid(ctx);
    ctx.fillStyle = C.text;
    ctx.beginPath();
    ctx.arc(cx, cy, 2.2, 0, Math.PI * 2);
    ctx.fill();
  }

  ctx.restore();

  /* Ticks. */
  for (let carbon = 0; carbon <= 6; carbon++) {
    const x = steelX(plot, carbon);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(x, plot.y + plot.h);
    ctx.lineTo(x, plot.y + plot.h + 4);
    ctx.stroke();
    text(ctx, String(carbon), x, plot.y + plot.h + 16, {
      size: 8,
      color: C.muted,
      align: "center"
    });
  }
  const x667 = steelX(plot, 6.67);
  ctx.strokeStyle = C.border;
  ctx.beginPath();
  ctx.moveTo(x667, plot.y + plot.h);
  ctx.lineTo(x667, plot.y + plot.h + 4);
  ctx.stroke();
  text(ctx, "6.67", x667, plot.y + plot.h + 16, {
    size: 8,
    color: C.muted,
    align: "right"
  });

  for (let temperature = 0; temperature <= 1600; temperature += 200) {
    const y = steelY(plot, temperature);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(plot.x - 4, y);
    ctx.lineTo(plot.x, y);
    ctx.stroke();
    text(ctx, String(temperature), plot.x - 10, y, {
      size: 8,
      color: C.muted,
      align: "right",
      baseline: "middle"
    });
  }

  drawSteelAxes(ctx, plot, "phase", width, height);
  drawPhaseFooter(ctx, width, height, result);
}

function mediumName(medium) {
  switch (medium) {
    case "Furnace":
      return "Furnace cooling";
    case "StillAir":
      return "Still air";
    case "Oil":
      return "Oil quench";
    case "Water":
      return "Water quench";
    case "Brine":
      return "Brine quench";
    case "MoltenSalt":
      return "Molten salt";
    case "AmmoniaGas":
      return "Ammonia gas";
    default:
      return medium;
  }
}

function coolingTau(medium) {
  switch (medium) {
    case "Furnace":
      return 1.05;
    case "StillAir":
      return 0.55;
    case "Oil":
      return 0.3;
    case "Water":
      return 0.17;
    case "Brine":
      return 0.12;
    case "MoltenSalt":
      return 0.34;
    case "AmmoniaGas":
      return 0.95;
    default:
      return 0.55;
  }
}

function coolingPoints(plot, medium, target, maxTemperature, heat, hold, cool, timeMax) {
  const holdEndX = plot.x + plot.w * ((heat + hold) / timeMax);
  const coolEndX = plot.x + plot.w * ((heat + hold + cool) / timeMax);
  const points = [{ x: holdEndX, y: cycleY(plot, target, maxTemperature) }];
  const tau = coolingTau(medium);
  for (let i = 1; i <= 60; i++) {
    const f = i / 60;
    const x = holdEndX + (coolEndX - holdEndX) * f;
    const temperature = 20 + (target - 20) * Math.exp((-4.2 * f) / tau);
    points.push({ x, y: cycleY(plot, temperature, maxTemperature) });
  }
  return points;
}

/* Round temperature axes to readable 100/200/400 °C steps. */
function temperatureAxis(rawMaximum) {
  const bounded = Math.max(100, Math.min(1600, rawMaximum));
  const step = bounded > 1200 ? 400 : bounded > 600 ? 200 : 100;
  const maximum = Math.min(1600, Math.ceil(bounded / step) * step);
  const ticks = [];
  for (let value = 0; value <= maximum + 1e-9; value += step) ticks.push(value);
  return { maximum, step, ticks };
}

function axisNumber(value, step) {
  if (step >= 1) return String(Math.round(value));
  if (step >= 0.1) return value.toFixed(1);
  if (step >= 0.01) return value.toFixed(2);
  return value.toFixed(3);
}

function drawCycleFooter(ctx, width, height, result, target, hold) {
  const ruleY = height - 70;
  ctx.strokeStyle = C.border;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(18, ruleY + 0.5);
  ctx.lineTo(width - 18, ruleY + 0.5);
  ctx.stroke();

  text(ctx, "SELECTED CYCLE", 18, ruleY + 14, { size: 7.5, color: C.dim });
  const line1 =
    `${result.processTitle.toUpperCase()}  ·  ${mediumName(result.input.medium).toUpperCase()}` +
    `  ·  TARGET ${fixed(target, 0)} °C  ·  HOLD ${trimmed(hold, 1)} min`;
  text(ctx, fitText(ctx, line1, width - 36, 7.5), 18, ruleY + 28, { size: 7.5, color: C.accent });
  text(
    ctx,
    fitText(
      ctx,
      "COOLING COMPARISON: FURNACE (SLOW) · STILL AIR · WATER/BRINE (FAST) — SCHEMATIC, NOT A HEAT-TRANSFER PREDICTION",
      width - 36,
      7.5
    ),
    18,
    ruleY + 42,
    { size: 7.5, color: C.muted }
  );
  const line3 = `CRITICALS: ${result.criticalTemperatures}`;
  text(ctx, fitText(ctx, line3, width - 36, 7.5), 18, ruleY + 56, { size: 7.5, color: C.dim });
}

function drawTimeTemperature(ctx, width, height, result) {
  const plot = steelGeometry(width, height);
  if (plot.w < 60 || plot.h < 60) return;

  const target = Math.max(20, Math.min(1600, result.processTemperatureC));
  const critical = upperCriticalTemperature(result.input.carbonWtPct);
  let maxReference = 769;
  if (critical !== null) maxReference = Math.max(maxReference, critical);
  if (result.input.carbonWtPct > 2.0) maxReference = Math.max(maxReference, 1147);
  const temperatureScale = temperatureAxis(Math.max(600, Math.max(target, maxReference) * 1.15));
  const maxTemperature = temperatureScale.maximum;
  const hold = Math.max(1, result.input.holdingMinutes);
  const heat = Math.max(5, hold * 0.45);
  const cool = Math.max(30, hold * 1.1);
  const total = heat + hold + cool;
  const timeScale = niceScale(0, total, 6);
  const timeMax = timeScale.max;
  const timeX = (value) => plot.x + (value / timeMax) * plot.w;

  ctx.fillStyle = C.ink;
  ctx.fillRect(plot.x, plot.y, plot.w, plot.h);

  ctx.save();
  ctx.beginPath();
  ctx.rect(plot.x, plot.y, plot.w, plot.h);
  ctx.clip();

  /* Grid. */
  ctx.strokeStyle = C.grid;
  ctx.lineWidth = 1;
  for (const tick of timeScale.ticks) {
    const x = timeX(tick);
    ctx.beginPath();
    ctx.moveTo(x, plot.y);
    ctx.lineTo(x, plot.y + plot.h);
    ctx.stroke();
  }
  for (const tick of temperatureScale.ticks) {
    const y = cycleY(plot, tick, maxTemperature);
    ctx.beginPath();
    ctx.moveTo(plot.x, y);
    ctx.lineTo(plot.x + plot.w, y);
    ctx.stroke();
  }

  /* Recommended process band. */
  if (result.recommendedRangeMinC !== null && result.recommendedRangeMaxC !== null) {
    const low = result.recommendedRangeMinC;
    const high = result.recommendedRangeMaxC;
    if (high <= maxTemperature && low >= 0) {
      const top = cycleY(plot, high, maxTemperature);
      const bottom = cycleY(plot, low, maxTemperature);
      ctx.fillStyle = AMBER(0.07);
      ctx.fillRect(plot.x, top, plot.w, bottom - top);
      dash(ctx, [4, 4]);
      ctx.strokeStyle = AMBER(0.3);
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(plot.x, top);
      ctx.lineTo(plot.x + plot.w, top);
      ctx.moveTo(plot.x, bottom);
      ctx.lineTo(plot.x + plot.w, bottom);
      ctx.stroke();
      solid(ctx);
      text(ctx, `RECOMMENDED ${result.recommendedRange}`, plot.x + plot.w - 6, top - 6, {
        size: 7.5,
        color: AMBER(0.7),
        align: "right"
      });
    }
  }

  /* A1 and upper critical references. */
  dash(ctx, [5, 4]);
  ctx.strokeStyle = "rgba(142, 150, 136, 0.6)";
  ctx.lineWidth = 1;
  ctx.beginPath();
  const a1y = cycleY(plot, 723, maxTemperature);
  ctx.moveTo(plot.x, a1y);
  ctx.lineTo(plot.x + plot.w, a1y);
  ctx.stroke();
  text(ctx, "A1 723 °C", plot.x + plot.w - 6, a1y - 6, {
    size: 7.5,
    color: C.muted,
    align: "right"
  });

  if (critical !== null && critical <= maxTemperature) {
    dash(ctx, [2, 4]);
    ctx.strokeStyle = AMBER(0.45);
    const cy = cycleY(plot, critical, maxTemperature);
    ctx.beginPath();
    ctx.moveTo(plot.x, cy);
    ctx.lineTo(plot.x + plot.w, cy);
    ctx.stroke();
    text(ctx, `${result.upperCriticalLabel} ${fixed(critical, 0)} °C`, plot.x + plot.w - 6, cy - 6, {
      size: 7.5,
      color: C.accent,
      align: "right"
    });
  }
  solid(ctx);

  /* Reference cooling curves. */
  const references = ["Furnace", "StillAir", "Water"];
  for (const medium of references) {
    if (medium === result.input.medium) continue;
    const color = medium === "Water" ? AMBER(0.5) : "rgba(120, 127, 113, 0.75)";
    ctx.strokeStyle = color;
    ctx.lineWidth = 1;
    dash(ctx, medium === "Water" ? [2, 4] : [5, 4]);
    const points = coolingPoints(plot, medium, target, maxTemperature, heat, hold, cool, timeMax);
    ctx.beginPath();
    points.forEach((point, index) => (index === 0 ? ctx.moveTo(point.x, point.y) : ctx.lineTo(point.x, point.y)));
    ctx.stroke();
  }
  solid(ctx);

  /* Selected cycle. */
  const heatX = timeX(heat);
  const holdEndX = timeX(heat + hold);
  const selected = [
    { x: plot.x, y: cycleY(plot, 20, maxTemperature) },
    { x: heatX, y: cycleY(plot, target, maxTemperature) },
    { x: holdEndX, y: cycleY(plot, target, maxTemperature) },
    ...coolingPoints(plot, result.input.medium, target, maxTemperature, heat, hold, cool, timeMax).slice(1)
  ];
  ctx.strokeStyle = C.accent;
  ctx.lineWidth = 2.2;
  ctx.lineJoin = "round";
  ctx.beginPath();
  selected.forEach((point, index) => (index === 0 ? ctx.moveTo(point.x, point.y) : ctx.lineTo(point.x, point.y)));
  ctx.stroke();

  dash(ctx, [2, 4]);
  ctx.strokeStyle = "rgba(47, 52, 42, 0.9)";
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(holdEndX, plot.y);
  ctx.lineTo(holdEndX, plot.y + plot.h);
  ctx.stroke();
  solid(ctx);

  /* Hold marker. */
  const markerX = heatX + (holdEndX - heatX) * 0.5;
  const markerY = cycleY(plot, target, maxTemperature);
  ctx.fillStyle = C.ink;
  ctx.beginPath();
  ctx.arc(markerX, markerY, 6, 0, Math.PI * 2);
  ctx.fill();
  ctx.strokeStyle = C.accent;
  ctx.lineWidth = 1.6;
  ctx.stroke();
  ctx.fillStyle = C.accent;
  ctx.beginPath();
  ctx.arc(markerX, markerY, 1.8, 0, Math.PI * 2);
  ctx.fill();

  /* Stage labels. */
  const stageY = plot.y + 12;
  text(ctx, "HEAT", plot.x + 6, stageY, { size: 7.5, color: C.dim });
  text(ctx, "SOAK", heatX + 6, stageY, { size: 7.5, color: C.accent });
  text(ctx, "COOL", holdEndX + 6, stageY, { size: 7.5, color: C.muted });
  text(ctx, `TARGET ${fixed(target, 0)} °C`, plot.x + 6, stageY + 18, {
    size: 7.5,
    color: C.muted
  });

  ctx.restore();

  /* Ticks. */
  for (const tick of timeScale.ticks) {
    const x = timeX(tick);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(x, plot.y + plot.h);
    ctx.lineTo(x, plot.y + plot.h + 4);
    ctx.stroke();
    text(ctx, axisNumber(tick, timeScale.step), x, plot.y + plot.h + 16, {
      size: 8,
      color: C.muted,
      align: "center"
    });
  }
  for (const tick of temperatureScale.ticks) {
    const y = cycleY(plot, tick, maxTemperature);
    ctx.strokeStyle = C.border;
    ctx.beginPath();
    ctx.moveTo(plot.x - 4, y);
    ctx.lineTo(plot.x, y);
    ctx.stroke();
    text(ctx, axisNumber(tick, temperatureScale.step), plot.x - 10, y, {
      size: 8,
      color: C.muted,
      align: "right",
      baseline: "middle"
    });
  }

  drawSteelAxes(ctx, plot, "cycle", width, height);
  drawCycleFooter(ctx, width, height, result, target, hold);
}

export function drawSteel(canvas, result, mode, cursor) {
  const surface = setupCanvas(canvas);
  if (!surface) return;
  const { ctx, width, height } = surface;

  border(ctx, width, height);
  drawSteelHeader(ctx, width, result, mode);

  if (!result || !result.valid) {
    drawCarnotInvalid(ctx, width, height, result?.message || "No calculation available.");
    return;
  }

  if (mode === "phase") drawPhaseDiagram(ctx, width, height, result, cursor);
  else drawTimeTemperature(ctx, width, height, result);
}

export function steelCursorInfo(canvas, result, x, y) {
  if (!result?.valid) return null;
  const width = canvas.clientWidth;
  const height = canvas.clientHeight;
  const plot = steelGeometry(width, height);
  if (x < plot.x || x > plot.x + plot.w || y < plot.y || y > plot.y + plot.h) return null;

  const carbon = ((x - plot.x) / plot.w) * 6.67;
  const temperature = ((plot.y + plot.h - y) / plot.h) * 1600;
  const phase = equilibriumPhasesAt(carbon, temperature);
  return {
    x,
    y,
    carbon,
    temperature,
    phase,
    text: `${trimmed(carbon, 2)} wt% C · ${fixed(temperature, 0)} °C · ${phase}`
  };
}
