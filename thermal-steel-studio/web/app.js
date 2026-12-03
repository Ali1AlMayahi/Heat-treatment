/*
 * UI controller: reads the inputs, runs the engines, updates the tables and
 * feeds the canvas renderers. All validation is delegated to the engines so
 * malformed numbers produce a message rather than an exception.
 */

import {
  calculateCarnot,
  calculateSteel,
  getPreset
} from "./engine.js";
import {
  drawCarnot,
  drawSteel,
  carnotCursorInfo,
  steelCursorInfo
} from "./renderers.js";
import {
  escapeHtml,
  fixed,
  formatInteger,
  formatPressure,
  formatVolume,
  roundTo,
  trimmed
} from "./util.js";

const $ = (id) => document.getElementById(id);

const GASES = {
  Air: { gamma: 1.4, r: 0.287 },
  Helium: { gamma: 1.667, r: 2.0769 },
  Nitrogen: { gamma: 1.4, r: 0.2968 },
  Argon: { gamma: 1.667, r: 0.2081 }
};

const state = {
  unit: "K",
  pressureDrives: false,
  carnot: null,
  steel: null,
  carnotMode: "pv",
  steelMode: "phase",
  carnotCursor: null,
  steelCursor: null,
  activeTab: "carnot"
};

/* ------------------------------------------------------------------------- */
/* Small helpers                                                             */
/* ------------------------------------------------------------------------- */

function num(id) {
  const value = Number.parseFloat($(id).value);
  return Number.isFinite(value) ? value : NaN;
}

function toKelvin(value) {
  return state.unit === "C" ? value + 273.15 : value;
}

function fromKelvin(value) {
  return state.unit === "C" ? value - 273.15 : value;
}

function setNumber(id, value, digits) {
  if (!Number.isFinite(value)) return;
  $(id).value = String(roundTo(value, digits));
}

function setMetric(valueId, unitId, value, unit, accent) {
  const valueNode = $(valueId);
  const unitNode = $(unitId);
  valueNode.textContent = value;
  valueNode.title = value;
  valueNode.classList.toggle("accent", Boolean(accent));
  valueNode.classList.toggle("small", value.length > 20);
  unitNode.textContent = unit;
  unitNode.title = unit;
}

function addRow(body, label, value, className = "") {
  const row = document.createElement("tr");
  if (className) row.className = className;
  row.innerHTML = `<td>${escapeHtml(label)}</td><td class="v">${escapeHtml(value)}</td>`;
  body.appendChild(row);
  return row;
}

function clearBody(body) {
  body.replaceChildren();
}

function sameCursor(a, b) {
  if (!a && !b) return true;
  if (!a || !b) return false;
  return Math.abs(a.x - b.x) < 0.5 && Math.abs(a.y - b.y) < 0.5;
}

function mediumName(medium) {
  switch (medium) {
    case "Furnace":
      return "furnace cooling";
    case "StillAir":
      return "still air";
    case "Oil":
      return "oil quench";
    case "Water":
      return "water quench";
    case "Brine":
      return "brine quench";
    case "MoltenSalt":
      return "molten salt";
    case "AmmoniaGas":
      return "ammonia gas";
    default:
      return medium;
  }
}

/* ------------------------------------------------------------------------- */
/* Carnot                                                                    */
/* ------------------------------------------------------------------------- */

function readCarnot() {
  return {
    hotReservoirK: toKelvin(num("hotTemp")),
    coldReservoirK: toKelvin(num("coldTemp")),
    minimumVolumeM3: num("volume1"),
    expansionVolumeM3: num("volume2"),
    initialPressureKPa: num("pressure1"),
    workingFluid: $("gas").value,
    gamma: num("gamma"),
    gasConstantKJkgK: num("gasConstant"),
    massKg: num("mass"),
    cyclesPerMinute: num("cycleRate")
  };
}

function updateCarnot(resetCursor = false) {
  if (resetCursor) state.carnotCursor = null;
  const result = calculateCarnot(readCarnot());
  state.carnot = result;
  renderCarnot(result);
  drawCarnot($("carnotCanvas"), result, state.carnotMode, state.carnotCursor);
  updateStatus();
}

function renderCarnot(result) {
  const performance = $("carnotPerformanceBody");
  const states = $("carnotStatesBody");
  const hint = $("carnotHint");

  if (!result.valid) {
    setMetric("carnotEffValue", "carnotEffUnit", "—", "%", true);
    setMetric("carnotWorkValue", "carnotWorkUnit", "—", "kJ", false);
    setMetric("carnotPowerValue", "carnotPowerUnit", "—", "kW", false);
    setMetric("carnotMepValue", "carnotMepUnit", "—", "kPa", false);

    clearBody(performance);
    addRow(performance, "Input status", result.message);
    clearBody(states);

    hint.textContent = result.message;
    hint.classList.add("error");
    hint.classList.remove("active");
    return;
  }

  setMetric("carnotEffValue", "carnotEffUnit", fixed(result.thermalEfficiency * 100, 1), "%", true);
  setMetric("carnotWorkValue", "carnotWorkUnit", fixed(result.netWorkKJ, 3), "kJ", false);
  setMetric("carnotPowerValue", "carnotPowerUnit", fixed(result.powerKW, 3), "kW", false);
  setMetric("carnotMepValue", "carnotMepUnit", fixed(result.meanEffectivePressureKPa, 2), "kPa", false);

  clearBody(performance);
  addRow(performance, "Heat added Q_H", fixed(result.heatAddedKJ, 3) + " kJ");
  addRow(performance, "Heat rejected Q_C", fixed(result.heatRejectedKJ, 3) + " kJ");
  addRow(performance, "Entropy change ΔS", fixed(result.entropyChangeKJPerK, 5) + " kJ/K");
  addRow(performance, "Compression ratio r_v = V₃/V₁", fixed(result.compressionRatio, 3));
  addRow(performance, "Isothermal expansion V₂/V₁", fixed(result.isothermalExpansionRatio, 3));
  addRow(performance, "Isentropic volume ratio", fixed(result.isentropicVolumeRatio, 3));
  addRow(performance, "Refrigerator COP", fixed(result.refrigeratorCOP, 3));
  addRow(performance, "Heat-pump COP", fixed(result.heatPumpCOP, 3));
  addRow(performance, "Working mass m", trimmed(result.input.massKg, 6) + " kg");
  addRow(performance, "Cycle rate", trimmed(result.input.cyclesPerMinute, 2) + " /min");

  clearBody(states);
  for (const point of result.states) {
    const row = document.createElement("tr");
    row.innerHTML =
      `<td>${point.index}</td>` +
      `<td>${fixed(point.temperatureK, 1)}</td>` +
      `<td>${formatPressure(point.pressureKPa)}</td>` +
      `<td>${formatVolume(point.volumeM3)}</td>` +
      `<td>${fixed(point.entropyKJPerK, 5)}</td>`;
    states.appendChild(row);
  }

  hint.textContent = "Hover a process line to inspect its local coordinates.";
  hint.classList.remove("error");
  hint.classList.remove("active");
}

function defaultCarnotHint() {
  return "Hover a process line to inspect its local coordinates.";
}

function updateMassFromPressure() {
  const hotKelvin = toKelvin(num("hotTemp"));
  const volume1 = num("volume1");
  const gasConstant = num("gasConstant");
  const pressure = num("pressure1");
  if (!(hotKelvin > 0) || !(volume1 > 0) || !(gasConstant > 0) || !(pressure > 0)) return;
  const mass = (pressure * volume1) / (gasConstant * hotKelvin);
  if (!Number.isFinite(mass) || mass <= 0) return;
  setNumber("mass", Math.max(0.000001, mass), 6);
}

function updatePressureFromMass() {
  const hotKelvin = toKelvin(num("hotTemp"));
  const volume1 = num("volume1");
  const gasConstant = num("gasConstant");
  const mass = num("mass");
  if (!(hotKelvin > 0) || !(volume1 > 0) || !(gasConstant > 0) || !(mass > 0)) return;
  const pressure = (mass * gasConstant * hotKelvin) / volume1;
  if (!Number.isFinite(pressure) || pressure <= 0) return;
  setNumber("pressure1", Math.max(0.001, pressure), 3);
}

function syncLinkedState() {
  if (state.pressureDrives) updateMassFromPressure();
  else updatePressureFromMass();
}

function markGasCustom() {
  if ($("gas").value !== "Custom") $("gas").value = "Custom";
}

function updateTemperatureConstraints() {
  const isCelsius = state.unit === "C";
  for (const id of ["hotTemp", "coldTemp"]) {
    const input = $(id);
    input.min = isCelsius ? "-272.15" : "1";
    input.max = isCelsius ? "4726.85" : "5000";
    input.step = "5";
  }
  const suffix = isCelsius ? "°C" : "K";
  $("hotTempLabel").textContent = `High reservoir T_H [${suffix}]`;
  $("coldTempLabel").textContent = `Low reservoir T_C [${suffix}]`;
}

function resetCarnot() {
  state.unit = "K";
  state.pressureDrives = false;
  state.carnotMode = "pv";
  $("unit").value = "K";
  updateTemperatureConstraints();

  $("hotTemp").value = "800";
  $("coldTemp").value = "300";
  $("volume1").value = "0.05";
  $("volume2").value = "0.1";
  $("pressure1").value = "229.6";
  $("gas").value = "Air";
  $("gamma").value = "1.4";
  $("gasConstant").value = "0.287";
  $("mass").value = "0.05";
  $("cycleRate").value = "600";
  $("carnotDiagram").value = "pv";
  $("carnotModeTag").textContent = "P–V";

  updateCarnot(true);
}

/* ------------------------------------------------------------------------- */
/* Steel                                                                     */
/* ------------------------------------------------------------------------- */

function readSteel() {
  return {
    carbonWtPct: num("carbon"),
    targetTemperatureC: num("targetTemp"),
    process: $("process").value,
    medium: $("medium").value,
    holdingMinutes: num("hold"),
    temperingTemperatureC: num("temper"),
    sectionThicknessMm: num("thickness"),
    prior: $("prior").value,
    preset: $("preset").value
  };
}

function updateSteel(resetCursor = false) {
  if (resetCursor) state.steelCursor = null;
  const result = calculateSteel(readSteel());
  state.steel = result;
  renderSteel(result);
  drawSteel(
    $("steelCanvas"),
    result,
    state.steelMode,
    state.steelMode === "phase" ? state.steelCursor : null
  );
  updateStatus();
}

function updateTemperState() {
  const isTempering = $("process").value === "Tempering";
  $("temper").disabled = !isTempering;
  $("temperLabel").classList.toggle("dim", !isTempering);
}

function markPresetCustom() {
  if ($("preset").value !== "Custom") $("preset").value = "Custom";
}

function defaultSteelHint(result) {
  if (!result?.valid) return result?.message || "No calculation available.";
  if (state.steelMode === "phase") {
    return (
      `Marker: ${trimmed(result.input.carbonWtPct, 3)} wt% C at ${fixed(result.processTemperatureC, 0)} °C · ` +
      result.equilibriumPhases
    );
  }
  return (
    `Selected cycle: ${result.processTitle} · ${mediumName(result.input.medium)} · process ` +
    `${fixed(result.processTemperatureC, 0)} °C`
  );
}

function renderSteel(result) {
  const assessment = $("steelAssessmentBody");
  const notes = $("steelNotes");
  const hint = $("steelHint");

  if (!result.valid) {
    setMetric("steelAlloyValue", "steelAlloyUnit", "—", "wt% C", false);
    setMetric("steelGradeValue", "steelGradeUnit", "—", "approx.", false);
    setMetric("steelRangeValue", "steelRangeUnit", "—", "°C", true);
    setMetric("steelHardnessValue", "steelHardnessUnit", "—", "class", false);

    clearBody(assessment);
    addRow(assessment, "Input status", result.message);
    notes.innerHTML = `<div class="notes-label">INPUT STATUS</div><p>${escapeHtml(result.message)}</p>`;

    hint.textContent = result.message;
    hint.classList.add("error");
    hint.classList.remove("active");
    return;
  }

  setMetric(
    "steelAlloyValue",
    "steelAlloyUnit",
    result.alloyCategory,
    trimmed(result.input.carbonWtPct, 3) + " wt% C",
    false
  );

  let gradeValue = result.aisiGrade;
  let gradeUnit = "approx. AISI/SAE";
  if (gradeValue.toLowerCase().startsWith("no")) {
    gradeValue = "n/a";
    gradeUnit = "no 10xx grade";
  } else {
    gradeValue = gradeValue.replace(" (approx.)", "");
  }
  setMetric("steelGradeValue", "steelGradeUnit", gradeValue, gradeUnit, false);

  if (result.recommendedRangeMinC !== null && result.recommendedRangeMaxC !== null) {
    setMetric(
      "steelRangeValue",
      "steelRangeUnit",
      formatInteger(result.recommendedRangeMinC) + "–" + formatInteger(result.recommendedRangeMaxC),
      "°C",
      true
    );
  } else {
    setMetric("steelRangeValue", "steelRangeUnit", "n/a", "not applicable", true);
  }
  setMetric("steelHardnessValue", "steelHardnessUnit", result.hardnessLevel, "class", false);

  clearBody(assessment);
  addRow(
    assessment,
    "Alloy category",
    result.alloyCategory + (result.alloySubtype ? " · " + result.alloySubtype : "")
  );
  addRow(assessment, "AISI / SAE approximate grade", result.aisiGrade);
  addRow(assessment, "Critical temperatures", result.criticalTemperatures);
  addRow(
    assessment,
    "Recommended heating range",
    result.processTitle + " · " + result.recommendedRange
  );
  addRow(assessment, "Recommended medium", result.recommendedMedium);
  addRow(assessment, "Process guidance", result.processDescription);
  const applicability = addRow(
    assessment,
    "Applicability",
    result.isProcessApplicable
      ? "Applies to this composition and treatment."
      : result.processApplicabilityNote,
    result.isProcessApplicable ? "" : "accent"
  );
  applicability.title = result.isProcessApplicable
    ? "Applies to this composition and treatment."
    : result.processApplicabilityNote;
  addRow(assessment, "Hardenability / section response", result.hardenabilityAssessment);
  addRow(assessment, "Equilibrium phases at marker", result.equilibriumPhases);
  addRow(assessment, "Room-temperature microstructure", result.microstructure);
  addRow(assessment, "Hardness level", result.hardnessLevel + " · " + result.hardnessEstimate);
  addRow(assessment, "Ductility rating", result.ductilityRating);
  addRow(assessment, "Toughness rating", result.toughnessRating);
  addRow(assessment, "Relative tensile strength", result.tensileRating);
  addRow(assessment, "Machinability", result.machinabilityRating);
  addRow(assessment, "Internal stress & distortion", result.stressRisk);
  addRow(assessment, "Magnetic state at marker", result.magneticState);

  notes.innerHTML =
    `<div class="notes-label">TYPICAL APPLICATIONS</div><p>${escapeHtml(result.applications)}</p>` +
    `<div class="notes-label">METALLURGY NOTES</div><p>${escapeHtml(result.notes)}</p>`;

  hint.textContent = defaultSteelHint(result);
  hint.classList.remove("error");
  hint.classList.remove("active");
}

function applyPreset(name) {
  const preset = getPreset(name);
  if (!preset) return;

  setNumber("carbon", preset.carbonWtPct, 2);
  setNumber("targetTemp", preset.targetTemperatureC, 0);
  setNumber("temper", preset.temperingTemperatureC, 0);
  $("process").value = preset.process;
  $("medium").value = preset.medium;
  $("prior").value = preset.prior;
  updateTemperState();
  updateSteel(true);
}

function resetSteel() {
  state.steelMode = "phase";
  $("carbon").value = "0.45";
  $("targetTemp").value = "850";
  $("process").value = "Normalizing";
  $("medium").value = "StillAir";
  $("hold").value = "45";
  $("temper").value = "400";
  $("thickness").value = "25";
  $("prior").value = "HotRolled";
  $("preset").value = "Custom";
  $("steelDiagram").value = "phase";
  $("steelModeTag").textContent = "Fe–Fe₃C";
  updateTemperState();
  updateSteel(true);
}

/* ------------------------------------------------------------------------- */
/* Status and tabs                                                           */
/* ------------------------------------------------------------------------- */

function updateStatus() {
  const result = state.activeTab === "carnot" ? state.carnot : state.steel;
  const valid = Boolean(result?.valid);
  $("headerStatus").classList.toggle("invalid", !valid);
  $("headerStatusText").textContent = valid ? "INPUTS VALID" : "CHECK INPUTS";
}

function setTab(name) {
  if (state.activeTab === name) return;
  state.activeTab = name;

  document.querySelectorAll(".tab").forEach((tab) => {
    const active = tab.dataset.tab === name;
    tab.classList.toggle("active", active);
    tab.setAttribute("aria-selected", active ? "true" : "false");
  });

  document.querySelectorAll(".panel").forEach((panel) => {
    panel.classList.toggle("active", panel.id === "panel-" + name);
  });

  $("footerLeft").textContent =
    name === "steel"
      ? "A1/A3/Acm follow the simplified Fe–Fe₃C diagram; ratings are indicative."
      : "Calculations update live. P₁ and m stay linked by the ideal-gas relation.";

  updateStatus();

  requestAnimationFrame(() => {
    if (name === "carnot") {
      drawCarnot($("carnotCanvas"), state.carnot, state.carnotMode, state.carnotCursor);
    } else {
      drawSteel(
        $("steelCanvas"),
        state.steel,
        state.steelMode,
        state.steelMode === "phase" ? state.steelCursor : null
      );
    }
  });
}

/* ------------------------------------------------------------------------- */
/* Canvas scheduling                                                         */
/* ------------------------------------------------------------------------- */

let carnotFrame = 0;
let steelFrame = 0;

function scheduleCarnotDraw() {
  if (carnotFrame) return;
  carnotFrame = requestAnimationFrame(() => {
    carnotFrame = 0;
    drawCarnot($("carnotCanvas"), state.carnot, state.carnotMode, state.carnotCursor);
  });
}

function scheduleSteelDraw() {
  if (steelFrame) return;
  steelFrame = requestAnimationFrame(() => {
    steelFrame = 0;
    drawSteel(
      $("steelCanvas"),
      state.steel,
      state.steelMode,
      state.steelMode === "phase" ? state.steelCursor : null
    );
  });
}

/* ------------------------------------------------------------------------- */
/* Event wiring                                                              */
/* ------------------------------------------------------------------------- */

const carnotNumbers = [
  "hotTemp",
  "coldTemp",
  "volume1",
  "volume2",
  "pressure1",
  "gamma",
  "gasConstant",
  "mass",
  "cycleRate"
];

for (const id of carnotNumbers) {
  $(id).addEventListener("input", () => {
    if (id === "pressure1") {
      state.pressureDrives = true;
      updateMassFromPressure();
    } else if (id === "mass") {
      state.pressureDrives = false;
      updatePressureFromMass();
    } else if (id === "hotTemp" || id === "volume1" || id === "gasConstant") {
      syncLinkedState();
    }

    if (id === "gamma" || id === "gasConstant") markGasCustom();
    updateCarnot();
  });
}

$("gas").addEventListener("change", () => {
  const gas = $("gas").value;
  if (gas !== "Custom") {
    const properties = GASES[gas];
    $("gamma").value = String(properties.gamma);
    $("gasConstant").value = String(properties.r);
    syncLinkedState();
  }
  updateCarnot();
});

$("unit").addEventListener("change", () => {
  const newUnit = $("unit").value;
  if (newUnit === state.unit) return;

  const hotKelvin = toKelvin(num("hotTemp"));
  const coldKelvin = toKelvin(num("coldTemp"));
  state.unit = newUnit;
  updateTemperatureConstraints();

  if (Number.isFinite(hotKelvin)) {
    $("hotTemp").value = String(roundTo(fromKelvin(hotKelvin), newUnit === "C" ? 2 : 1));
  }
  if (Number.isFinite(coldKelvin)) {
    $("coldTemp").value = String(roundTo(fromKelvin(coldKelvin), newUnit === "C" ? 2 : 1));
  }
  updateCarnot();
});

$("carnotDiagram").addEventListener("change", () => {
  state.carnotMode = $("carnotDiagram").value;
  $("carnotModeTag").textContent = state.carnotMode === "pv" ? "P–V" : "T–S";
  state.carnotCursor = null;
  updateCarnot(true);
});

$("carnotCalculate").addEventListener("click", () => updateCarnot(true));
$("carnotReset").addEventListener("click", resetCarnot);

$("recalcAll").addEventListener("click", () => {
  state.carnotCursor = null;
  state.steelCursor = null;
  updateCarnot(true);
  updateSteel(true);
});

const steelInputs = ["carbon", "targetTemp", "hold", "temper", "thickness"];
for (const id of steelInputs) {
  $(id).addEventListener("input", () => {
    markPresetCustom();
    updateSteel();
  });
}

for (const id of ["medium", "prior"]) {
  $(id).addEventListener("change", () => {
    markPresetCustom();
    updateSteel();
  });
}

$("process").addEventListener("change", () => {
  updateTemperState();
  markPresetCustom();
  updateSteel();
});

$("preset").addEventListener("change", () => {
  const preset = $("preset").value;
  if (preset === "Custom") updateSteel();
  else applyPreset(preset);
});

$("steelDiagram").addEventListener("change", () => {
  state.steelMode = $("steelDiagram").value;
  $("steelModeTag").textContent = state.steelMode === "phase" ? "Fe–Fe₃C" : "T–t cycle";
  state.steelCursor = null;
  updateSteel(true);
});

$("steelCalculate").addEventListener("click", () => updateSteel(true));
$("steelReset").addEventListener("click", resetSteel);

document.querySelectorAll(".tab").forEach((tab) => {
  tab.addEventListener("click", () => setTab(tab.dataset.tab));
});

window.addEventListener("keydown", (event) => {
  if (event.key === "F5") {
    event.preventDefault();
    state.carnotCursor = null;
    state.steelCursor = null;
    updateCarnot(true);
    updateSteel(true);
  }
});

/* Carnot hover. */
const carnotCanvas = $("carnotCanvas");
carnotCanvas.addEventListener("mousemove", (event) => {
  if (!state.carnot?.valid) return;
  const rect = carnotCanvas.getBoundingClientRect();
  const x = event.clientX - rect.left;
  const y = event.clientY - rect.top;
  const info = carnotCursorInfo(carnotCanvas, state.carnot, state.carnotMode, x, y);
  const hint = $("carnotHint");

  if (info) {
    hint.textContent = info.text;
    hint.classList.add("active");
    hint.classList.remove("error");
  } else {
    hint.textContent = defaultCarnotHint();
    hint.classList.remove("active");
  }

  const next = info ? { x, y } : null;
  if (!sameCursor(next, state.carnotCursor)) {
    state.carnotCursor = next;
    scheduleCarnotDraw();
  }
});

carnotCanvas.addEventListener("mouseleave", () => {
  state.carnotCursor = null;
  const hint = $("carnotHint");
  hint.textContent = defaultCarnotHint();
  hint.classList.remove("active");
  scheduleCarnotDraw();
});

/* Steel hover (phase diagram only). */
const steelCanvas = $("steelCanvas");
steelCanvas.addEventListener("mousemove", (event) => {
  if (!state.steel?.valid || state.steelMode !== "phase") return;
  const rect = steelCanvas.getBoundingClientRect();
  const x = event.clientX - rect.left;
  const y = event.clientY - rect.top;
  const info = steelCursorInfo(steelCanvas, state.steel, x, y);
  const hint = $("steelHint");

  if (info) {
    hint.textContent = info.text;
    hint.classList.add("active");
    hint.classList.remove("error");
  } else {
    hint.textContent = defaultSteelHint(state.steel);
    hint.classList.remove("active");
  }

  const next = info ? { x, y } : null;
  if (!sameCursor(next, state.steelCursor)) {
    state.steelCursor = next;
    scheduleSteelDraw();
  }
});

steelCanvas.addEventListener("mouseleave", () => {
  state.steelCursor = null;
  const hint = $("steelHint");
  hint.textContent = defaultSteelHint(state.steel);
  hint.classList.remove("active");
  scheduleSteelDraw();
});

/* Redraw when either canvas changes size. */
const observer = new ResizeObserver(() => {
  scheduleCarnotDraw();
  scheduleSteelDraw();
});
observer.observe(carnotCanvas);
observer.observe(steelCanvas);

/* ------------------------------------------------------------------------- */
/* Boot                                                                      */
/* ------------------------------------------------------------------------- */

updateTemperState();
updateTemperatureConstraints();
updateCarnot(true);
updateSteel(true);
updateStatus();
