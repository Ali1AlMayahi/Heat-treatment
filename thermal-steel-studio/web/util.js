/* Shared numeric and formatting helpers for the browser workbench. */

export function clamp(value, minimum, maximum) {
  if (!Number.isFinite(value)) return minimum;
  return Math.max(minimum, Math.min(maximum, value));
}

export function roundTo(value, digits) {
  if (!Number.isFinite(value)) return value;
  const factor = Math.pow(10, digits);
  return Math.round((value + Number.EPSILON) * factor) / factor;
}

export function fixed(value, digits) {
  return Number.isFinite(value) ? value.toFixed(digits) : "—";
}

export function trimmed(value, digits) {
  if (!Number.isFinite(value)) return "—";
  return value.toFixed(digits).replace(/\.?0+$/, "");
}

export function formatInteger(value) {
  if (!Number.isFinite(value)) return "—";
  return Math.round(value).toString();
}

export function formatPressure(value) {
  if (!Number.isFinite(value)) return "—";
  const magnitude = Math.abs(value);
  if (magnitude >= 1000) return value.toFixed(0);
  if (magnitude >= 100) return value.toFixed(1);
  if (magnitude >= 10) return value.toFixed(2);
  return value.toFixed(3);
}

export function formatVolume(value) {
  if (!Number.isFinite(value)) return "—";
  if (Math.abs(value) >= 1) return trimmed(value, 4);
  return trimmed(value, 5);
}

export function formatIntegerRange(low, high) {
  const lo = Math.round(Math.max(0, low));
  const hi = Math.round(Math.max(lo, high));
  return lo + "–" + hi;
}

/* Builds a 0-based "nice" axis with steps of 1, 2, 5 or 10 times a power of ten. */
export function niceScale(minimum, maximum, targetTicks = 6) {
  let low = Number.isFinite(minimum) ? minimum : 0;
  let high = Number.isFinite(maximum) ? maximum : 1;
  if (high < low) [low, high] = [high, low];
  let span = high - low;
  if (!(span > 0)) span = 1;

  const rawStep = span / Math.max(2, targetTicks);
  const magnitude = Math.pow(10, Math.floor(Math.log10(rawStep)));
  const normalized = rawStep / magnitude;
  let niceNormalized;
  if (normalized <= 1) niceNormalized = 1;
  else if (normalized <= 2) niceNormalized = 2;
  else if (normalized <= 5) niceNormalized = 5;
  else niceNormalized = 10;

  const step = niceNormalized * magnitude;
  const maxValue = Math.ceil(high / step - 1e-9) * step;
  const ticks = [];
  for (let value = low; value <= maxValue + step * 1e-6; value += step) {
    ticks.push(value);
  }
  return { min: low, max: maxValue, step, ticks };
}

export function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}
