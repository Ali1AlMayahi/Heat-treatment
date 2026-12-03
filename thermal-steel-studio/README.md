# Carnot / Carbon — Engineering Workbench

A self-contained VB.NET Windows Forms application with two live workspaces:

1. **Carnot Thermodynamic Cycle** — ideal-gas Carnot cycle with P–V and T–S plots, state readouts, efficiency, work, heat, entropy, MEP, power and refrigeration/heat-pump COPs.
2. **Plain Carbon Steel & Heat Treatment** — composition classification, AISI/SAE approximation, critical temperatures, process guidance, phase/microstructure assessment, hardness and property ratings, plus an Fe–Fe₃C phase diagram and a temperature–time treatment cycle.

## Requirements

- Windows 10 or 11
- .NET 8 SDK (build) or .NET 8 Desktop Runtime (run a framework-dependent build)
- No third-party packages; only Windows Forms and System.Drawing

## Build and run

```powershell
dotnet build ThermalSteelStudio.sln -c Release
dotnet run --project ThermalSteelStudio.vbproj
```

To produce a self-contained Windows folder:

```powershell
dotnet publish ThermalSteelStudio.vbproj -c Release -r win-x64 --self-contained true
```

## Browser version

The `web/` folder contains a dependency-free browser port with the same engines,
calculations, presets, validation messages and industrial visual language. It
uses plain HTML, CSS, ES modules and Canvas 2D — no build step and no packages.

From the `web` folder:

```bash
python3 -m http.server 8080
```

Then open <http://localhost:8080/>. Serve the folder rather than opening
`index.html` directly: browsers block ES-module imports from `file://` URLs.

## Source layout

| File | Purpose |
| --- | --- |
| `ThermalSteelStudio.vbproj` | SDK-style VB WinForms project (`net8.0-windows`) |
| `ThermalSteelStudio.sln` | Visual Studio solution |
| `Program.vb` | Application entry point |
| `Theme.vb` | Palette, fonts and shared control styling |
| `IndustrialControls.vb` | Custom group box, tab strip, metric tile, buffered picture box, rule panel |
| `CarnotEngine.vb` | Carnot input/result models, validation and cycle calculations |
| `CarnotDiagramRenderer.vb` | P–V / T–S drawing, arrows, labels and hover readout |
| `SteelMetallurgy.vb` | Steel models, classification, critical temperatures and process rules |
| `SteelMetallurgy.Methods.vb` | Phase equilibria, microstructure, hardness and property assessments |
| `SteelDiagramRenderer.vb` | Fe–Fe₃C phase diagram and temperature–time cycle drawing |
| `Form1.Designer.vb` | Form shell, header, status bar and shared layout helpers |
| `Form1.CarnotLayout.vb` | Carnot tab construction |
| `Form1.SteelLayout.vb` | Steel tab construction |
| `Form1.Outputs.vb` | Live calculation and result-table updates |
| `Form1.vb` | Input synchronisation, presets, validation wiring and plot interaction |
| `web/index.html` | Browser shell with the two tabbed workspaces |
| `web/styles.css` | Industrial instrument-panel styling and responsive layout |
| `web/app.js` | Browser input state, live calculations, tables and canvas wiring |
| `web/engine.js` | JavaScript port of the Carnot and steel engines |
| `web/renderers.js` | Canvas P–V, T–S, Fe–Fe₃C and temperature–time diagrams |
| `web/util.js` | Numeric formatting, axis and escaping helpers |

## Model notes

- The Carnot engine enforces `P₁V₁ = mRT₁`; the UI keeps initial pressure and mass synchronised. Reservoir temperatures can be entered in kelvin or Celsius.
- The steel model uses a simplified plain-carbon Fe–Fe₃C equilibrium diagram: A1 = 723 °C, A2 = 769 °C, eutectoid ≈ 0.8 wt% C, eutectic 4.3 wt% C at 1147 °C.
- Hardenability, hardness, ductility, toughness, tensile and machinability outputs are indicative ratings for plain-carbon steel, not substitute for certified material data or heat-treatment trials.
- Tempering is assessed at the tempering temperature; other treatments are assessed at the target process temperature.
