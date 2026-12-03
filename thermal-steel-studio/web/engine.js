/*
 * Calculation engines for the browser workbench.
 * The Carnot model is a reversible ideal-gas cycle; the steel model is a
 * simplified plain-carbon Fe-Fe3C assessment. All values are indicative.
 */

import { formatIntegerRange } from "./util.js";

/* ------------------------------------------------------------------------- */
/* Carnot cycle                                                              */
/* ------------------------------------------------------------------------- */

export function calculateCarnot(input) {
  const result = {
    valid: false,
    message: "",
    input,
    states: [],
    thermalEfficiency: 0,
    netWorkKJ: 0,
    heatAddedKJ: 0,
    heatRejectedKJ: 0,
    entropyChangeKJPerK: 0,
    compressionRatio: 0,
    meanEffectivePressureKPa: 0,
    powerKW: 0,
    refrigeratorCOP: 0,
    heatPumpCOP: 0,
    isothermalExpansionRatio: 0,
    isentropicVolumeRatio: 0,
    displacementVolumeM3: 0
  };

  if (!input) {
    result.message = "No cycle input was supplied.";
    return result;
  }

  const finite = (value) => Number.isFinite(value);
  const th = input.hotReservoirK;
  const tc = input.coldReservoirK;
  const v1 = input.minimumVolumeM3;
  const v2 = input.expansionVolumeM3;
  const gamma = input.gamma;
  const gasConstant = input.gasConstantKJkgK;
  const mass = input.massKg;

  if (!finite(th) || !finite(tc)) {
    result.message = "Reservoir temperatures must be finite numbers.";
    return result;
  }
  if (tc <= 0 || th <= 0) {
    result.message = "Both reservoir temperatures must be above absolute zero.";
    return result;
  }
  if (th <= tc) {
    result.message = "T_H must be greater than T_C for a power cycle.";
    return result;
  }
  if (!finite(v1) || v1 <= 0) {
    result.message = "Minimum volume V1 must be greater than zero.";
    return result;
  }
  if (!finite(v2) || v2 <= v1) {
    result.message = "Expansion volume V2 must be greater than V1.";
    return result;
  }
  if (!finite(gamma) || gamma <= 1.000001) {
    result.message = "Specific-heat ratio γ must be greater than 1.0.";
    return result;
  }
  if (!finite(gasConstant) || gasConstant <= 0) {
    result.message = "Gas constant R must be greater than zero.";
    return result;
  }
  if (!finite(mass) || mass <= 0) {
    result.message = "Working-fluid mass must be greater than zero.";
    return result;
  }
  if (!finite(input.cyclesPerMinute) || input.cyclesPerMinute <= 0) {
    result.message = "Cycle rate must be greater than zero.";
    return result;
  }

  try {
    const temperatureRatio = th / tc;
    const exponent = 1 / (gamma - 1);
    const isentropicVolumeRatio = Math.pow(temperatureRatio, exponent);

    if (!finite(isentropicVolumeRatio) || isentropicVolumeRatio > 1e9) {
      result.message = "The temperature ratio is too large for the selected γ; volumes overflow.";
      return result;
    }

    const v3 = v2 * isentropicVolumeRatio;
    const v4 = v1 * isentropicVolumeRatio;
    const p1 = (mass * gasConstant * th) / v1;
    const p2 = (mass * gasConstant * th) / v2;
    const p3 = (mass * gasConstant * tc) / v3;
    const p4 = (mass * gasConstant * tc) / v4;

    if (![p1, p2, p3, p4, v3, v4].every(finite)) {
      result.message = "Calculated state values are outside the numeric range.";
      return result;
    }

    const qH = mass * gasConstant * th * Math.log(v2 / v1);
    const qC = mass * gasConstant * tc * Math.log(v3 / v4);
    const netWork = qH - qC;
    const entropyChange = qH / th;
    const efficiency = 1 - tc / th;
    const compressionRatio = v3 / v1;
    const displacement = v3 - v1;
    const mep = displacement > 0 ? netWork / displacement : 0;
    const power = (netWork * input.cyclesPerMinute) / 60;
    const deltaT = th - tc;

    result.valid = true;
    result.message = "Inputs valid. P₁V₁ = mRT₁ is enforced.";
    result.thermalEfficiency = efficiency;
    result.netWorkKJ = netWork;
    result.heatAddedKJ = qH;
    result.heatRejectedKJ = qC;
    result.entropyChangeKJPerK = entropyChange;
    result.compressionRatio = compressionRatio;
    result.meanEffectivePressureKPa = mep;
    result.powerKW = power;
    result.refrigeratorCOP = tc / deltaT;
    result.heatPumpCOP = th / deltaT;
    result.isothermalExpansionRatio = v2 / v1;
    result.isentropicVolumeRatio = isentropicVolumeRatio;
    result.displacementVolumeM3 = displacement;

    result.states = [
      { index: 1, temperatureK: th, pressureKPa: p1, volumeM3: v1, entropyKJPerK: 0 },
      { index: 2, temperatureK: th, pressureKPa: p2, volumeM3: v2, entropyKJPerK: entropyChange },
      { index: 3, temperatureK: tc, pressureKPa: p3, volumeM3: v3, entropyKJPerK: entropyChange },
      { index: 4, temperatureK: tc, pressureKPa: p4, volumeM3: v4, entropyKJPerK: 0 }
    ];
  } catch (error) {
    result.message = "The cycle could not be calculated: " + error.message;
  }

  return result;
}

/* ------------------------------------------------------------------------- */
/* Steel metallurgy                                                          */
/* ------------------------------------------------------------------------- */

export const PROCESSES = [
  "Equilibrium",
  "FullAnnealing",
  "ProcessAnnealing",
  "Spheroidizing",
  "Normalizing",
  "Hardening",
  "Tempering",
  "Nitriding",
  "Carburising"
];

export const MEDIA = [
  "Furnace",
  "StillAir",
  "Oil",
  "Water",
  "Brine",
  "MoltenSalt",
  "AmmoniaGas"
];

export const PRIORS = ["ColdWorked", "HotRolled", "Cast", "Quenched"];

export const PRESETS = ["Custom", "Gears", "CuttingTools", "Shafts", "BoltsAndWires"];

const MEDIUM_SEVERITY = {
  Furnace: 0,
  StillAir: 1,
  Oil: 2,
  MoltenSalt: 3,
  Water: 4,
  Brine: 5,
  AmmoniaGas: 0
};

export function classifyAlloy(carbon) {
  if (carbon < 0.008) {
    return { category: "Commercially pure iron", subtype: "Ferrite" };
  }
  if (carbon < 0.15) {
    return { category: "Dead-mild steel", subtype: "Hypoeutectoid" };
  }
  if (carbon < 0.25) {
    return { category: "Low-carbon / mild steel", subtype: "Hypoeutectoid" };
  }
  if (carbon < 0.6) {
    return { category: "Medium-carbon steel", subtype: "Hypoeutectoid" };
  }
  if (carbon <= 2.0) {
    let subtype;
    if (carbon < 0.76) subtype = "Hypoeutectoid";
    else if (carbon <= 0.83) subtype = "Eutectoid";
    else subtype = "Hypereutectoid";
    return { category: "High-carbon steel", subtype };
  }
  let subtype;
  if (carbon < 4.3) subtype = "Hypoeutectic cast iron";
  else if (Math.abs(carbon - 4.3) < 0.001) subtype = "Eutectic cast iron";
  else subtype = "Hypereutectic cast iron";
  return { category: "Cast iron", subtype };
}

export function approximateGrade(carbon) {
  if (carbon < 0.008) return "No AISI/SAE grade (pure iron)";
  if (carbon > 2.0) return "No AISI/SAE 10xx grade (cast iron)";
  if (carbon < 0.08) return "No standard 10xx grade";
  if (carbon > 0.98) return "No common 10xx grade; near 1095";
  let points = Math.round(carbon * 100);
  points = Math.max(8, Math.min(98, points));
  return "10" + String(points).padStart(2, "0") + " (approx.)";
}

export function upperCriticalTemperature(carbon) {
  if (carbon > 2.0) return null;
  if (carbon < 0.8) {
    const a3 = 911 - 235 * carbon;
    return Math.max(723, a3);
  }
  if (carbon > 0.8) {
    const acm = 723 + ((carbon - 0.8) * (1147 - 723)) / (2.0 - 0.8);
    return Math.min(1147, acm);
  }
  return 723;
}

export function upperCriticalLabel(carbon) {
  if (carbon > 2.0) return "n/a";
  if (carbon < 0.8) return "A3";
  if (carbon > 0.8) return "Acm";
  return "A3/A1";
}

export function processTemperature(input) {
  if (!input) return 0;
  if (input.process === "Tempering") return input.temperingTemperatureC;
  return input.targetTemperatureC;
}

export function mediumSeverity(medium) {
  return MEDIUM_SEVERITY[medium] ?? 0;
}

export function liquidusTemperature(carbon) {
  if (carbon <= 4.3) {
    return 1538 - ((1538 - 1147) * carbon) / 4.3;
  }
  const bounded = Math.min(6.67, carbon);
  return 1147 + ((bounded - 4.3) * (1250 - 1147)) / (6.67 - 4.3);
}

export function equilibriumPhasesAt(carbon, temperatureC) {
  const t = temperatureC;
  const c = carbon;
  const liquidus = liquidusTemperature(c);

  if (c < 0.008) {
    if (t >= 1538) return "Liquid";
    if (t >= 1394) return "Delta ferrite (δ) + austenite (γ)";
    if (t >= 911) return "Austenite (γ)";
    return "Ferrite (α)";
  }

  if (c <= 2.0) {
    if (t > liquidus + 0.5) return "Liquid";
    if (t >= 1147 - 0.5) return "Liquid + austenite (γ)";

    const upper = upperCriticalTemperature(c);
    const upperValue = upper ?? 723;

    if (t > 723.5) {
      if (t >= upperValue - 0.5) return "Austenite (γ)";
      if (c < 0.8) return "Ferrite (α) + austenite (γ)";
      if (c > 0.8) return "Austenite (γ) + cementite (Fe3C)";
      return "Austenite (γ) at the eutectoid boundary";
    }

    if (t >= 722.5) {
      return "At A1 boundary: ferrite/cementite and austenite coexist";
    }

    if (c < 0.8) {
      return "Ferrite (α) + cementite (Fe3C); pearlite present";
    }
    return "Ferrite (α) + cementite (Fe3C); pearlite + proeutectoid cementite";
  }

  if (t > liquidus + 0.5) return "Liquid";
  if (t >= 1147 - 0.5) {
    if (c < 4.3) return "Liquid + austenite (γ)";
    if (c > 4.3) return "Liquid + cementite (Fe3C)";
    return "Liquid + austenite (γ) + cementite (Fe3C) at the eutectic";
  }
  if (t > 723.5) return "Austenite (γ) + cementite (Fe3C); ledeburite family";
  return "Pearlite + cementite (white cast iron); graphite if graphitised";
}

export function getPreset(preset) {
  switch (preset) {
    case "Gears":
      return {
        name: "Gears",
        carbonWtPct: 0.45,
        process: "Hardening",
        medium: "Oil",
        targetTemperatureC: 840,
        temperingTemperatureC: 350,
        prior: "HotRolled"
      };
    case "CuttingTools":
      return {
        name: "Cutting tools",
        carbonWtPct: 1.0,
        process: "Hardening",
        medium: "Water",
        targetTemperatureC: 830,
        temperingTemperatureC: 180,
        prior: "HotRolled"
      };
    case "Shafts":
      return {
        name: "Shafts",
        carbonWtPct: 0.4,
        process: "Hardening",
        medium: "Oil",
        targetTemperatureC: 850,
        temperingTemperatureC: 500,
        prior: "HotRolled"
      };
    case "BoltsAndWires":
      return {
        name: "Bolts and wires",
        carbonWtPct: 0.15,
        process: "ProcessAnnealing",
        medium: "Furnace",
        targetTemperatureC: 620,
        temperingTemperatureC: 400,
        prior: "ColdWorked"
      };
    default:
      return null;
  }
}

export function calculateSteel(input) {
  const result = {
    valid: false,
    message: "",
    input,
    alloyCategory: "—",
    alloySubtype: "",
    aisiGrade: "—",
    a1C: 723,
    upperCriticalC: null,
    upperCriticalLabel: "A3",
    criticalTemperatures: "—",
    recommendedRange: "—",
    recommendedRangeMinC: null,
    recommendedRangeMaxC: null,
    recommendedMedium: "—",
    processTitle: "—",
    processDescription: "",
    isProcessApplicable: true,
    processApplicabilityNote: "",
    processTemperatureC: 850,
    equilibriumPhases: "—",
    microstructure: "—",
    hardnessLevel: "—",
    hardnessEstimate: "—",
    ductilityRating: "—",
    toughnessRating: "—",
    tensileRating: "—",
    machinabilityRating: "—",
    stressRisk: "—",
    magneticState: "—",
    applications: "",
    notes: "",
    isTargetInRecommendedRange: null,
    hardenabilityAssessment: "",
    coolingSeverity: 0
  };

  if (!input) {
    result.message = "No steel input was supplied.";
    return result;
  }

  const carbon = input.carbonWtPct;
  if (!Number.isFinite(carbon) || carbon < 0.01 || carbon > 6.67) {
    result.message = "Carbon content must be between 0.01 and 6.67 wt%.";
    return result;
  }
  if (!Number.isFinite(input.targetTemperatureC) || input.targetTemperatureC < 20 || input.targetTemperatureC > 1600) {
    result.message = "Target temperature must be between 20 and 1600 °C.";
    return result;
  }
  if (!Number.isFinite(input.holdingMinutes) || input.holdingMinutes <= 0) {
    result.message = "Holding time must be greater than zero.";
    return result;
  }
  if (!Number.isFinite(input.temperingTemperatureC) || input.temperingTemperatureC < 20 || input.temperingTemperatureC > 700) {
    result.message = "Tempering temperature must be between 20 and 700 °C.";
    return result;
  }
  if (!Number.isFinite(input.sectionThicknessMm) || input.sectionThicknessMm <= 0) {
    result.message = "Section thickness must be greater than zero.";
    return result;
  }

  try {
    const alloy = classifyAlloy(carbon);
    result.valid = true;
    result.message = "Inputs valid.";
    result.alloyCategory = alloy.category;
    result.alloySubtype = alloy.subtype;
    result.aisiGrade = approximateGrade(carbon);
    result.a1C = 723;
    result.upperCriticalC = upperCriticalTemperature(carbon);
    result.upperCriticalLabel = upperCriticalLabel(carbon);
    result.criticalTemperatures = formatCriticalTemperatures(carbon, result.upperCriticalC, result.upperCriticalLabel);

    const guidance = getProcessGuidance(carbon, input.process, input.temperingTemperatureC);
    result.processTitle = guidance.title;
    result.processDescription = guidance.description;
    result.isProcessApplicable = guidance.isApplicable;
    result.processApplicabilityNote = guidance.applicabilityNote;
    result.processTemperatureC = processTemperature(input);
    result.recommendedRange = guidance.rangeText;
    result.recommendedRangeMinC = guidance.rangeMinC;
    result.recommendedRangeMaxC = guidance.rangeMaxC;
    result.recommendedMedium = recommendedMediumFor(input.process);

    if (guidance.rangeMinC !== null && guidance.rangeMaxC !== null) {
      result.isTargetInRecommendedRange =
        result.processTemperatureC >= guidance.rangeMinC - 0.5 &&
        result.processTemperatureC <= guidance.rangeMaxC + 0.5;
    }

    result.coolingSeverity = mediumSeverity(input.medium);
    result.hardenabilityAssessment = assessHardenability(carbon, input.sectionThicknessMm, input.medium);
    result.equilibriumPhases = equilibriumPhasesAt(carbon, result.processTemperatureC);
    result.microstructure = resultingMicrostructure(carbon, input);
    const hardness = estimateHardness(carbon, input);
    result.hardnessLevel = hardness.level;
    result.hardnessEstimate = hardness.detail;
    result.ductilityRating = estimateDuctility(carbon, input);
    result.toughnessRating = estimateToughness(carbon, input);
    result.tensileRating = estimateTensileStrength(carbon, input);
    result.machinabilityRating = estimateMachinability(carbon, input);
    result.stressRisk = estimateStressRisk(carbon, input);
    result.magneticState =
      result.processTemperatureC < 769
        ? "Ferromagnetic (below A2 = 769 °C)"
        : "Paramagnetic / nonmagnetic (above A2 = 769 °C)";
    result.applications = buildApplications(carbon, input);
    result.notes = buildNotes(carbon, input, guidance);

    return result;
  } catch (error) {
    result.valid = false;
    result.message = "The metallurgical assessment could not be calculated: " + error.message;
    return result;
  }
}

function formatCriticalTemperatures(carbon, upper, label) {
  if (carbon > 2.0) {
    return "A1 = 723 °C; A3/Acm = n/a (cast iron); eutectic = 1147 °C";
  }
  const upperText = upper !== null ? Math.round(upper) + " °C" : "n/a";
  return "A1 = 723 °C; " + label + " = " + upperText + "; A2 = 769 °C";
}

function formatRange(low, high) {
  return Math.round(low) + "–" + Math.round(high) + " °C";
}

export function getProcessGuidance(carbon, process, temperingTemperatureC) {
  const guidance = {
    title: "",
    rangeMinC: null,
    rangeMaxC: null,
    rangeText: "—",
    description: "",
    applicabilityNote: "",
    isApplicable: true
  };
  const upper = upperCriticalTemperature(carbon);
  const upperValue = upper ?? 1147;
  const isSteel = carbon <= 2.0;

  switch (process) {
    case "Equilibrium":
      guidance.title = "Equilibrium / no treatment";
      guidance.rangeText = "No austenitising hold";
      guidance.description =
        "Hold at the target temperature to examine the equilibrium Fe–Fe3C phases; no thermal treatment is applied.";
      break;

    case "FullAnnealing":
      guidance.title = "Full annealing";
      if (!isSteel) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Full-annealing rules in this tool apply to steels (≤ 2.0 wt% C).";
        guidance.description = "Heat above the upper critical temperature, soak, then cool slowly in the furnace.";
        guidance.rangeText = "n/a (cast iron)";
      } else {
        let low;
        let high;
        if (carbon < 0.8) {
          low = upperValue + 30;
          high = upperValue + 50;
          guidance.description =
            "Heat 30–50 °C above A3, soak, then cool slowly in the furnace. The result is coarse pearlite with the lowest hardness and highest ductility.";
        } else {
          low = 753;
          high = 773;
          guidance.description =
            "Heat 30–50 °C above A1, soak, then cool slowly in the furnace. Avoid excessive Acm heating so the cementite network is not coarsened.";
        }
        guidance.rangeMinC = low;
        guidance.rangeMaxC = high;
        guidance.rangeText = formatRange(low, high);
      }
      break;

    case "ProcessAnnealing": {
      guidance.title = "Process annealing";
      const low = 553;
      const high = 643;
      guidance.rangeMinC = low;
      guidance.rangeMaxC = high;
      guidance.rangeText = formatRange(low, high);
      guidance.description =
        "Heat 80–170 °C below A1, soak, and cool. This recrystallises cold-worked low-carbon steel and relieves internal stress without full austenitisation.";
      if (carbon >= 0.25) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Process annealing is intended for cold-worked steel below 0.25 wt% C.";
      }
      break;
    }

    case "Spheroidizing": {
      guidance.title = "Spheroidizing";
      const low = 693;
      const high = 713;
      guidance.rangeMinC = low;
      guidance.rangeMaxC = high;
      guidance.rangeText = formatRange(low, high);
      guidance.description =
        "Hold for several hours just below A1, then cool slowly. Cementite spheroids form in a soft ferrite matrix, improving machinability and cold formability.";
      if (carbon < 0.6) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Spheroidizing is most useful for high-carbon steels (≥ 0.60 wt% C) with a substantial Fe3C fraction.";
      }
      if (carbon > 2.0) {
        guidance.isApplicable = false;
        guidance.applicabilityNote =
          "In cast iron the carbon is largely present as graphite or massive cementite; the steel spheroidizing rule does not apply.";
      }
      break;
    }

    case "Normalizing":
      guidance.title = "Normalizing";
      if (!isSteel) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Normalizing rules here apply to steels (≤ 2.0 wt% C).";
        guidance.description =
          "Austenitise, soak, then cool in still air to obtain a finer, more uniform pearlitic structure.";
        guidance.rangeText = "n/a (cast iron)";
      } else {
        const low = upperValue + 30;
        const high = upperValue + 55;
        guidance.rangeMinC = low;
        guidance.rangeMaxC = high;
        guidance.rangeText = formatRange(low, high);
        guidance.description =
          "Heat 30–55 °C above A3 or Acm, soak, then cool in still air. The result is fine pearlite with higher strength and hardness than full annealing.";
      }
      break;

    case "Hardening":
      guidance.title = "Hardening";
      if (!isSteel) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Hardening rules here apply to steels (≤ 2.0 wt% C).";
        guidance.description = "Austenitise, soak, then quench rapidly to form martensite.";
        guidance.rangeText = "n/a (cast iron)";
      } else {
        const low = upperValue + 30;
        const high = upperValue + 40;
        guidance.rangeMinC = low;
        guidance.rangeMaxC = high;
        guidance.rangeText = formatRange(low, high);
        guidance.description =
          "Heat 30–40 °C above the upper critical temperature, soak, then quench. Martensite is hard and brittle and should be tempered immediately.";
        if (carbon > 1.2) {
          guidance.applicabilityNote =
            "Above ~1.2 wt% C, commercial practice often austenitises just above A1 to limit retained austenite and grain growth; the stated rule uses Acm +30–40 °C.";
        }
      }
      break;

    case "Tempering":
      guidance.title = "Tempering";
      if (!isSteel) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Tempering rules in this tool are for hardened plain-carbon steels.";
        guidance.description =
          "Tempering is a post-quench steel treatment; cast iron is assessed here as an equilibrium structure.";
        guidance.rangeText = "n/a (cast iron)";
      } else if (temperingTemperatureC < 100 || temperingTemperatureC > 700) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Tempering is normally performed between 100 and 700 °C, below A1.";
        guidance.description =
          "Hold below A1 at a temperature between 100 and 700 °C to relieve quench stress and tune hardness.";
        guidance.rangeText = "n/a (use 100–700 °C)";
      } else if (temperingTemperatureC < 200) {
        guidance.rangeMinC = 100;
        guidance.rangeMaxC = 200;
        guidance.rangeText = formatRange(100, 200);
        guidance.description =
          "Low-temperature temper: relieves some stress while retaining high hardness and wear resistance.";
      } else if (temperingTemperatureC < 500) {
        guidance.rangeMinC = 200;
        guidance.rangeMaxC = 500;
        guidance.rangeText = formatRange(200, 500);
        guidance.description =
          "Medium-temperature temper: reduces brittleness and stress while preserving useful strength and hardness.";
      } else {
        guidance.rangeMinC = 500;
        guidance.rangeMaxC = 700;
        guidance.rangeText = formatRange(500, 700);
        guidance.description =
          "High-temperature temper: maximises toughness and dimensional stability at the expense of hardness.";
      }
      break;

    case "Nitriding":
      guidance.title = "Nitriding";
      guidance.rangeMinC = 450;
      guidance.rangeMaxC = 510;
      guidance.rangeText = formatRange(450, 510);
      guidance.description =
        "Heat in an ammonia-bearing atmosphere at 450–510 °C. Nitrogen forms a hard iron-nitride case without a quench.";
      guidance.applicabilityNote =
        "Plain-carbon steel responds less strongly than nitriding steels such as 4140; the case is thin and should not be ground away.";
      break;

    case "Carburising":
      guidance.title = "Carburising / case hardening";
      guidance.rangeMinC = 900;
      guidance.rangeMaxC = 950;
      guidance.rangeText = formatRange(900, 950);
      guidance.description =
        "Hold in a carbon-rich atmosphere at 900–950 °C, then quench and temper. A high-carbon case forms over a low-carbon, tough core.";
      if (carbon > 0.25) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Carburising is normally applied to low-carbon core steels (≤ 0.25 wt% C).";
      }
      if (!isSteel) {
        guidance.isApplicable = false;
        guidance.applicabilityNote = "Carburising applies to low-carbon steel, not cast iron.";
      }
      break;

    default:
      guidance.title = "—";
      break;
  }

  return guidance;
}

export function recommendedMediumFor(process) {
  switch (process) {
    case "FullAnnealing":
    case "ProcessAnnealing":
    case "Spheroidizing":
      return "Furnace";
    case "Normalizing":
      return "Still air";
    case "Hardening":
      return "Water or oil, depending on hardenability";
    case "Tempering":
      return "Still air";
    case "Nitriding":
      return "Ammonia gas";
    case "Carburising":
      return "Oil (after the carbon-rich soak)";
    case "Equilibrium":
      return "None (no treatment)";
    default:
      return "—";
  }
}

function assessHardenability(carbon, thicknessMm, medium) {
  if (carbon > 2.0) return "Not applicable to cast iron.";
  if (carbon < 0.15) return "Low-carbon steel has limited martensite hardness even with a severe quench.";
  const severity = mediumSeverity(medium);
  if (medium === "AmmoniaGas") return "Ammonia gas is a nitriding atmosphere, not a hardening quench.";
  const required = 1 + thicknessMm / 12 - (carbon - 0.25) * 2;
  if (severity <= 0) return "Furnace cooling cannot produce martensite.";
  if (severity + 1 < required) return "Cooling is too slow to harden beyond a shallow surface layer.";
  if (severity < required) return "Surface martensite is likely, but the core will not through-harden.";
  return "Selected medium is severe enough for through-hardening at this section size.";
}

function isThroughHardenable(carbon, thicknessMm, medium) {
  if (carbon > 2.0) return false;
  const severity = mediumSeverity(medium);
  if (severity <= 0) return false;
  const required = 1 + thicknessMm / 12 - (carbon - 0.25) * 2;
  return severity >= required;
}

function hasSurfaceMartensite(carbon, thicknessMm, medium) {
  if (carbon > 2.0) return false;
  const severity = mediumSeverity(medium);
  if (severity <= 0) return false;
  const required = 1 + thicknessMm / 12 - (carbon - 0.25) * 2;
  return severity >= 2 && severity + 1 >= required;
}

function resultingMicrostructure(carbon, input) {
  if (input.process === "Equilibrium") {
    if (input.prior === "Quenched") {
      return "Untempered martensite from the prior quench; not an equilibrium structure";
    }
    if (input.prior === "ColdWorked") {
      return "Deformed ferrite + pearlite with retained cold work";
    }
    if (input.prior === "Cast") {
      return "Cast ferrite/pearlite with interdendritic segregation";
    }
  }

  if (carbon > 2.0) {
    switch (input.process) {
      case "Nitriding":
        return "Nitride case on cast iron; graphite interrupts a continuous hard layer";
      case "Carburising":
        return "Not applicable: carburising is a low-carbon steel process";
      case "Hardening":
        return "Not applicable: cast iron is outside the plain-carbon hardening rules";
      default:
        return "Pearlite + cementite (white cast iron); graphite if graphitised";
    }
  }

  switch (input.process) {
    case "FullAnnealing":
      if (carbon < 0.8) return "Coarse pearlite + proeutectoid ferrite (soft, ductile)";
      if (Math.abs(carbon - 0.8) <= 0.03) return "Coarse pearlite";
      return "Coarse pearlite + proeutectoid cementite network";

    case "ProcessAnnealing":
      if (carbon >= 0.25) {
        return "Stress-relieved structure; process annealing is not intended above 0.25 wt% C";
      }
      if (input.prior === "ColdWorked") {
        return "Recrystallised ferrite + fine pearlite; cold-work stresses relieved";
      }
      return "Ferrite + fine pearlite; internal stresses relieved";

    case "Spheroidizing":
      return "Spheroidite: Fe3C spheroids in a soft ferrite matrix";

    case "Normalizing":
      if (carbon < 0.76) return "Fine pearlite + proeutectoid ferrite";
      if (carbon <= 0.83) return "Fine pearlite";
      return "Fine pearlite + proeutectoid cementite";

    case "Hardening":
      if (mediumSeverity(input.medium) <= 0) {
        if (input.medium === "AmmoniaGas") {
          return "Ferrite + pearlite; ammonia gas is not a hardening quench";
        }
        return "Ferrite + pearlite; slow cooling cannot form martensite";
      }
      if (isThroughHardenable(carbon, input.sectionThicknessMm, input.medium)) {
        if (carbon > 0.8) return "Martensite + retained austenite (high-carbon steel)";
        if (carbon < 0.2) return "Low-carbon martensite (limited hardness)";
        return "Martensite (acicular, hard and brittle)";
      }
      if (hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium)) {
        return "Surface martensite + fine-pearlite/ferrite core (incomplete through-hardening)";
      }
      return "Fine pearlite + ferrite; selected cooling is too slow for martensite";

    case "Tempering":
      if (input.temperingTemperatureC < 200) {
        return "Low-tempered martensite (high hardness, limited stress relief)";
      }
      if (input.temperingTemperatureC < 500) {
        return "Medium-tempered martensite with a fine carbide dispersion";
      }
      return "High-tempered martensite (tempered sorbite) with spheroidising carbides";

    case "Nitriding":
      return "Iron-nitride compound case (ε/γ′) + diffusion zone; ferrite/pearlite core";

    case "Carburising":
      return "High-carbon martensitic case + low-carbon ferrite/pearlite core (after quench)";

    default:
      if (carbon < 0.8) return "Ferrite + coarse pearlite (equilibrium)";
      if (carbon <= 0.83) return "Coarse pearlite (equilibrium)";
      return "Pearlite + proeutectoid cementite network (equilibrium)";
  }
}

function annealedHardnessHb(carbon) {
  return Math.min(285, 80 + 115 * carbon);
}

function normalizedHardnessHb(carbon) {
  return Math.min(320, 100 + 160 * carbon);
}

function asQuenchedHrc(carbon) {
  const value = 26 + 42 * carbon + 8 * Math.sqrt(Math.max(0, carbon));
  return Math.max(18, Math.min(65, value));
}

function annealedUts(carbon) {
  return Math.min(1050, 260 + 600 * carbon);
}

function baseDuctility(carbon) {
  if (carbon < 0.15) return 5.0;
  if (carbon < 0.25) return 4.6;
  if (carbon < 0.4) return 4.0;
  if (carbon < 0.6) return 3.4;
  if (carbon < 0.8) return 2.8;
  if (carbon <= 1.2) return 2.2;
  if (carbon <= 2.0) return 1.5;
  return 0.7;
}

function baseToughness(carbon) {
  if (carbon < 0.15) return 5.0;
  if (carbon < 0.25) return 4.4;
  if (carbon < 0.45) return 3.6;
  if (carbon < 0.6) return 3.0;
  if (carbon < 0.8) return 2.4;
  if (carbon <= 1.2) return 1.8;
  if (carbon <= 2.0) return 1.1;
  return 0.5;
}

function ratingWord(score) {
  if (score >= 4.5) return "High";
  if (score >= 3.5) return "Moderate–high";
  if (score >= 2.5) return "Moderate";
  if (score >= 1.5) return "Low";
  return "Very low";
}

function levelFromHb(hb) {
  if (hb < 150) return "Low";
  if (hb < 220) return "Medium";
  if (hb < 300) return "High";
  return "Very high";
}

function levelFromHrc(hrc) {
  if (hrc < 25) return "Low";
  if (hrc < 40) return "Medium";
  if (hrc < 50) return "High";
  return "Very high";
}

function ratingFromTensile(strengthMpa) {
  if (strengthMpa < 500) return "Low";
  if (strengthMpa < 750) return "Moderate";
  if (strengthMpa < 1000) return "High";
  return "Very high";
}

function estimateHardness(carbon, input) {
  if (carbon > 2.0) {
    return { level: "Medium", detail: "≈ 170–250 HB (cast iron; strongly structure dependent)" };
  }

  switch (input.process) {
    case "Nitriding": {
      const core = annealedHardnessHb(carbon);
      return {
        level: "Very high (case)",
        detail:
          "Case ≈ 58–65 HRC equivalent; core ≈ " + formatIntegerRange(core - 15, core + 15) + " HB"
      };
    }
    case "Carburising": {
      const core = annealedHardnessHb(carbon);
      return {
        level: "Very high (case)",
        detail: "Case ≈ 58–63 HRC; core ≈ " + formatIntegerRange(core - 15, core + 15) + " HB"
      };
    }
    case "Tempering": {
      const asQuenched = asQuenchedHrc(carbon);
      const loss = 0.058 * Math.max(0, input.temperingTemperatureC - 100);
      const centre = Math.max(10, Math.min(65, asQuenched - loss));
      return {
        level: levelFromHrc(centre),
        detail: formatIntegerRange(centre - 2, centre + 2) + " HRC (tempered martensite; approximate)"
      };
    }
    case "Hardening": {
      const throughHardened = isThroughHardenable(carbon, input.sectionThicknessMm, input.medium);
      const surfaceHardened = hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium);
      if (throughHardened || surfaceHardened) {
        const centre = asQuenchedHrc(carbon);
        if (throughHardened) {
          return {
            level: levelFromHrc(centre),
            detail: formatIntegerRange(centre - 3, centre + 3) + " HRC (martensite; approximate)"
          };
        }
        const core = normalizedHardnessHb(carbon);
        return {
          level: "High (case)",
          detail:
            "Case ≈ " + formatIntegerRange(centre - 3, centre + 3) +
            " HRC; core ≈ " + formatIntegerRange(core - 12, core + 12) + " HB"
        };
      }
      const slowCooled =
        mediumSeverity(input.medium) <= 0 ? annealedHardnessHb(carbon) : normalizedHardnessHb(carbon);
      return {
        level: levelFromHb(slowCooled),
        detail: "≈ " + formatIntegerRange(slowCooled - 12, slowCooled + 12) + " HB (martensite not formed)"
      };
    }
    case "FullAnnealing":
    case "Equilibrium": {
      const hb = annealedHardnessHb(carbon);
      return {
        level: levelFromHb(hb),
        detail: "≈ " + formatIntegerRange(hb - 10, hb + 10) + " HB (ferrite/pearlite; approximate)"
      };
    }
    case "ProcessAnnealing": {
      const hb = Math.min(210, 70 + 105 * carbon);
      return {
        level: levelFromHb(hb),
        detail: "≈ " + formatIntegerRange(hb - 10, hb + 10) + " HB (stress-relieved; approximate)"
      };
    }
    case "Spheroidizing": {
      const hb = Math.min(220, 65 + 85 * carbon);
      return {
        level: levelFromHb(hb),
        detail: "≈ " + formatIntegerRange(hb - 10, hb + 10) + " HB (spheroidite; approximate)"
      };
    }
    case "Normalizing": {
      const hb = normalizedHardnessHb(carbon);
      return {
        level: levelFromHb(hb),
        detail: "≈ " + formatIntegerRange(hb - 12, hb + 12) + " HB (fine pearlite; approximate)"
      };
    }
    default: {
      const hb = annealedHardnessHb(carbon);
      return { level: levelFromHb(hb), detail: "≈ " + formatIntegerRange(hb - 10, hb + 10) + " HB" };
    }
  }
}

function estimateDuctility(carbon, input) {
  if (carbon > 2.0) return "Very low (cast iron is brittle in tension)";

  if (input.process === "Nitriding") {
    return "Low at the case / moderate in the core (hard compound layer)";
  }
  if (input.process === "Carburising") {
    return "Low at the case / moderate–high in the core";
  }
  if (
    input.process === "Hardening" &&
    (isThroughHardenable(carbon, input.sectionThicknessMm, input.medium) ||
      hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium))
  ) {
    return "Very low (as-quenched martensite)";
  }

  let score = baseDuctility(carbon);
  switch (input.process) {
    case "FullAnnealing":
      score += 0.8;
      break;
    case "ProcessAnnealing":
      score += 0.9;
      break;
    case "Spheroidizing":
      score += 1.0;
      break;
    case "Normalizing":
      score += 0.1;
      break;
    case "Hardening":
      score -= 0.2;
      break;
    case "Tempering":
      if (input.temperingTemperatureC < 200) score = 1.2 + 0.2 * score;
      else if (input.temperingTemperatureC < 500) score = 2.0 + 0.3 * score;
      else score = 3.0 + 0.4 * score;
      break;
    default:
      break;
  }
  return ratingWord(score) + " (" + ductilityReason(input.process) + ")";
}

function ductilityReason(process) {
  switch (process) {
    case "FullAnnealing":
      return "coarse pearlite, low dislocation density";
    case "ProcessAnnealing":
      return "recrystallised, stress-relieved";
    case "Spheroidizing":
      return "soft ferrite matrix";
    case "Normalizing":
      return "fine pearlite";
    case "Tempering":
      return "tempered martensite";
    default:
      return "ferrite/pearlite balance";
  }
}

function estimateToughness(carbon, input) {
  if (carbon > 2.0) return "Very low (cast iron)";
  if (input.process === "Nitriding") return "Low case toughness / moderate core toughness";
  if (input.process === "Carburising") return "Low case toughness / high core toughness";
  if (
    input.process === "Hardening" &&
    (isThroughHardenable(carbon, input.sectionThicknessMm, input.medium) ||
      hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium))
  ) {
    return "Very low (untempered martensite is brittle)";
  }

  let score = baseToughness(carbon);
  switch (input.process) {
    case "FullAnnealing":
      score += 0.5;
      break;
    case "ProcessAnnealing":
      score += 0.8;
      break;
    case "Spheroidizing":
      score += 0.8;
      break;
    case "Normalizing":
      score += 0.2;
      break;
    case "Hardening":
      score -= 0.1;
      break;
    case "Tempering":
      score = Math.min(4.6, 1.0 + (input.temperingTemperatureC / 700) * 2.5 + score * 0.25);
      break;
    default:
      break;
  }
  return ratingWord(score) + " (" + toughnessReason(input.process) + ")";
}

function toughnessReason(process) {
  switch (process) {
    case "FullAnnealing":
      return "coarse microstructure";
    case "ProcessAnnealing":
      return "stress relief";
    case "Spheroidizing":
      return "spheroidal carbides";
    case "Normalizing":
      return "finer grain";
    case "Tempering":
      return "tempering";
    default:
      return "microstructural condition";
  }
}

function estimateTensileStrength(carbon, input) {
  if (carbon > 2.0) {
    return "Low · ≈ 150–350 MPa (cast iron; approximate)";
  }

  const baseUts = annealedUts(carbon);
  let centre;
  let explanation = "approximate";

  switch (input.process) {
    case "Normalizing":
      centre = Math.min(1200, baseUts * 1.15 + 20);
      explanation = "fine pearlite";
      break;
    case "ProcessAnnealing":
      centre = baseUts * 0.95;
      explanation = "stress-relieved";
      break;
    case "Spheroidizing":
      centre = baseUts * 0.88;
      explanation = "spheroidite";
      break;
    case "FullAnnealing":
    case "Equilibrium":
      centre = baseUts;
      explanation = "annealed/equilibrium";
      break;
    case "Hardening":
      if (
        isThroughHardenable(carbon, input.sectionThicknessMm, input.medium) ||
        hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium)
      ) {
        centre = Math.min(2100, 600 + 1600 * carbon);
        explanation = "martensite";
      } else {
        centre = Math.min(1200, baseUts * 1.1);
        explanation = "cooling did not form martensite";
      }
      break;
    case "Tempering": {
      const hardened = Math.min(2100, 600 + 1600 * carbon);
      if (input.temperingTemperatureC < 200) centre = hardened * 0.9;
      else if (input.temperingTemperatureC < 500) centre = hardened * 0.78;
      else centre = hardened * 0.62;
      explanation = "tempered martensite";
      break;
    }
    case "Nitriding":
      centre = baseUts;
      explanation = "core; the nitride case is a wear layer, not a bulk strength gain";
      break;
    case "Carburising":
      centre = baseUts;
      explanation = "core; the carburised case is much stronger in wear";
      break;
    default:
      centre = baseUts;
      break;
  }

  return (
    ratingFromTensile(centre) +
    " · ≈ " + formatIntegerRange(centre * 0.9, centre * 1.1) +
    " MPa (" + explanation + ")"
  );
}

function estimateMachinability(carbon, input) {
  if (carbon > 2.0) return "Fair–good (graphite assists chip breaking)";

  switch (input.process) {
    case "FullAnnealing":
      if (carbon < 0.8) return "Excellent (coarse pearlite; best machinability)";
      return "Good (coarse pearlite + cementite)";
    case "ProcessAnnealing":
      return "Good–excellent (stress-relieved, recrystallised)";
    case "Spheroidizing":
      return "Excellent (spheroidal Fe3C reduces tool wear)";
    case "Normalizing":
      return "Good (uniform fine pearlite)";
    case "Hardening":
      if (
        isThroughHardenable(carbon, input.sectionThicknessMm, input.medium) ||
        hasSurfaceMartensite(carbon, input.sectionThicknessMm, input.medium)
      ) {
        return "Poor (martensite; grind rather than machine)";
      }
      return "Fair (selected cooling did not form martensite)";
    case "Tempering":
      if (input.temperingTemperatureC < 200) return "Poor (high-hardness tempered martensite)";
      if (input.temperingTemperatureC < 500) return "Fair (medium-tempered martensite)";
      return "Good (high-tempered martensite)";
    case "Nitriding":
      return "Poor after case formation (hard, thin case)";
    case "Carburising":
      return "Fair before quench; poor after case hardening";
    default:
      if (carbon < 0.25) return "Good (soft, ferrite-rich matrix)";
      if (carbon < 0.6) return "Fair–good (pearlite content increases tool wear)";
      if (carbon <= 1.0) return "Fair (coarse pearlite preferred)";
      return "Poor (high cementite fraction)";
  }
}

function estimateStressRisk(carbon, input) {
  let risk;
  let detail = "";

  switch (input.process) {
    case "Hardening":
      switch (input.medium) {
        case "Brine":
          risk = "Very high";
          detail = "Brine produces violent, non-uniform cooling and the highest cracking/distortion risk.";
          break;
        case "Water":
          risk = "High";
          detail = "Water can form a vapor blanket, causing soft spots and severe distortion.";
          break;
        case "Oil":
          risk = "Moderate";
          detail = "Oil cools more uniformly than water but may not through-harden thick sections.";
          break;
        case "MoltenSalt":
          risk = "Low–moderate";
          detail = "Molten salt gives more uniform, isothermal cooling and lower distortion.";
          break;
        case "StillAir":
          risk = "Low";
          detail = "Still air gives low thermal stress but cannot form martensite in most sections.";
          break;
        case "Furnace":
          risk = "Low";
          detail = "Furnace cooling is slow and uniform; no martensite forms.";
          break;
        case "AmmoniaGas":
          risk = "Low";
          detail = "Ammonia gas is a nitriding atmosphere, not a hardening quench.";
          break;
        default:
          risk = "Moderate";
          detail = "Thermal gradients depend on the selected medium.";
          break;
      }
      if (carbon > 0.6) detail += " High-carbon martensite is crack-sensitive; temper immediately.";
      if (input.sectionThicknessMm >= 50) detail += " The thick section increases the core–surface gradient.";
      break;

    case "Tempering":
      risk = "Low–moderate";
      detail = "Tempering relieves quench stress and lowers distortion; cool in still air after the hold.";
      if (input.temperingTemperatureC < 200) {
        detail += " Low-temperature tempering removes only part of the residual stress.";
      }
      break;

    case "Nitriding":
      risk = "Low";
      detail = "No quench is used, so distortion is low; a thin compound layer can crack under impact.";
      break;

    case "Carburising":
      if (mediumSeverity(input.medium) >= 4) {
        risk = "High";
        detail = "A severe quench after carburising adds case/core mismatch and distortion risk.";
      } else {
        risk = "Moderate";
        detail = "The case/core carbon gradient adds residual stress, especially after quenching.";
      }
      break;

    case "FullAnnealing":
      risk = "Very low";
      detail = "Slow furnace cooling keeps thermal gradients and distortion low.";
      break;

    case "ProcessAnnealing":
    case "Spheroidizing":
      risk = "Low";
      detail = "Subcritical heating and slow cooling relieve rather than introduce stress.";
      break;

    case "Normalizing":
      risk = "Low";
      detail = "Still-air cooling produces modest thermal gradients; thick sections cool less uniformly.";
      break;

    default:
      risk = "Depends on prior condition";
      detail = "No new thermal cycle is applied, so existing residual stress remains.";
      break;
  }

  if (
    input.prior === "ColdWorked" &&
    input.process !== "ProcessAnnealing" &&
    input.process !== "FullAnnealing"
  ) {
    detail += " Prior cold work adds stored energy and distortion potential.";
  }

  return risk + " · " + detail;
}

function buildApplications(carbon, input) {
  let baseText;
  if (carbon < 0.008) {
    baseText = "Research iron, magnetic cores and specialty low-carbon components.";
  } else if (carbon < 0.15) {
    baseText = "Sheet, wire, nails, chain and deep-drawn parts.";
  } else if (carbon < 0.25) {
    baseText = "Bolts, nuts, brackets, shafts and carburised case-hardened parts.";
  } else if (carbon < 0.6) {
    baseText = "Axles, gears, crankshafts, connecting rods and railway components.";
  } else if (carbon <= 1.0) {
    baseText = "Springs, knives, files, hammers, drills and cutting tools.";
  } else if (carbon <= 2.0) {
    baseText = "Dies, punches, wear plates and high-carbon tooling.";
  } else {
    baseText = "Engine blocks, machine bases, pipes, brake discs and wear liners.";
  }

  let treatmentFit;
  switch (input.process) {
    case "FullAnnealing":
      treatmentFit = "Treatment fit: machining stock or components needing maximum ductility.";
      break;
    case "ProcessAnnealing":
      treatmentFit = "Treatment fit: cold-formed wire, sheet and fasteners.";
      break;
    case "Spheroidizing":
      treatmentFit = "Treatment fit: high-carbon tool and bearing stock before machining or hardening.";
      break;
    case "Normalizing":
      treatmentFit = "Treatment fit: forgings and castings needing uniform grain and moderate strength.";
      break;
    case "Hardening":
      treatmentFit = "Treatment fit: wear parts, cutting edges and tools; always follow with tempering.";
      break;
    case "Tempering":
      treatmentFit = "Treatment fit: tools, springs and shafts after hardening, tuned for toughness.";
      break;
    case "Nitriding":
      treatmentFit = "Treatment fit: gears, camshafts and wear surfaces where low distortion matters.";
      break;
    case "Carburising":
      treatmentFit = "Treatment fit: gears, pins and shafts needing a hard case and tough core.";
      break;
    default:
      treatmentFit = "Treatment fit: reference structure and process baseline.";
      break;
  }

  let presetText = "";
  switch (input.preset) {
    case "Gears":
      presetText = " Preset context: gears (wear resistance with a tough core).";
      break;
    case "CuttingTools":
      presetText = " Preset context: cutting tools (high hardness, limited toughness).";
      break;
    case "Shafts":
      presetText = " Preset context: shafts (strength with moderate toughness).";
      break;
    case "BoltsAndWires":
      presetText = " Preset context: bolts and wire (formability and stress relief).";
      break;
    default:
      break;
  }

  return baseText + " " + treatmentFit + presetText;
}

function buildNotes(carbon, input, guidance) {
  const notes = [];
  const processTempC = processTemperature(input);
  if (guidance.description) notes.push(guidance.description);
  if (!guidance.isApplicable && guidance.applicabilityNote) notes.push(guidance.applicabilityNote);

  if (guidance.rangeMinC !== null && guidance.rangeMaxC !== null) {
    if (processTempC < guidance.rangeMinC - 0.5) {
      notes.push("The process temperature is below the recommended range for this treatment.");
    } else if (processTempC > guidance.rangeMaxC + 0.5) {
      notes.push("The process temperature is above the recommended range for this treatment.");
    }
  }

  switch (input.process) {
    case "FullAnnealing":
      if (input.medium !== "Furnace") {
        notes.push("Full annealing assumes slow furnace cooling; the selected medium may prevent coarse pearlite.");
      }
      break;
    case "Normalizing":
      if (mediumSeverity(input.medium) >= 2) {
        notes.push("Normalizing requires still-air cooling; a faster medium can produce martensite or fine pearlite instead.");
      }
      break;
    case "Hardening":
      notes.push(assessHardenability(carbon, input.sectionThicknessMm, input.medium));
      if (input.medium === "Furnace" || input.medium === "AmmoniaGas") {
        notes.push("Select water, brine, oil or another quenching medium to attempt martensite formation.");
      }
      if (carbon > 0.6) {
        notes.push("High-carbon martensite is crack-sensitive; temper immediately after the quench.");
      }
      break;
    case "Tempering":
      if (input.medium !== "StillAir") {
        notes.push("After tempering, still-air cooling is normally sufficient; the selected medium is not the tempering atmosphere.");
      }
      break;
    case "Nitriding":
      if (input.medium !== "AmmoniaGas") {
        notes.push("Nitriding needs an ammonia-bearing atmosphere; the selected cooling medium is not the nitriding atmosphere.");
      }
      notes.push("Plain-carbon steel forms a thinner, less robust nitride case than dedicated nitriding steels.");
      break;
    case "Carburising":
      if (carbon > 0.25) {
        notes.push("Carburising is intended for a low-carbon core; this composition already contains substantial carbon.");
      }
      if (input.medium === "Furnace" || input.medium === "StillAir") {
        notes.push("The carburised case normally needs a quench and temper to develop high hardness.");
      }
      break;
    case "ProcessAnnealing":
      if (carbon >= 0.25) {
        notes.push("For this carbon level, full annealing or normalizing is a more typical softening route.");
      }
      break;
    case "Spheroidizing":
      if (carbon < 0.6) {
        notes.push("Spheroidizing gives the largest benefit when the cementite fraction is high.");
      }
      break;
    default:
      break;
  }

  switch (input.prior) {
    case "ColdWorked":
      notes.push("Prior cold work raises stored energy; process annealing is the direct stress-relief route.");
      break;
    case "Cast":
      notes.push("Casting segregation may persist unless a homogenising anneal is used before the final treatment.");
      break;
    case "Quenched":
      notes.push("Prior quenched material contains martensite; temper it before any further austenitising treatment.");
      break;
    default:
      break;
  }

  if (processTempC >= 769) {
    notes.push("Above A2 (769 °C) the ferromagnetic order is lost; austenite is also nonmagnetic.");
  }
  if (input.sectionThicknessMm > 50) {
    notes.push("For thick sections, use a longer soak and verify core hardenability; the ratings here are indicative.");
  }

  notes.push("Values are indicative for plain-carbon steel and should be confirmed against the specific grade and process data.");
  return notes.join(" ");
}
