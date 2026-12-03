Imports System
Imports System.Drawing
Imports System.Globalization
Imports System.Text
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Partial Class Form1
        Private Sub CalculateCarnot(forceRefresh As Boolean)
            If forceRefresh Then _carnotCursor = Point.Empty
            Dim input As CarnotInput = Nothing
            Try
                input = New CarnotInput With {
                    .HotReservoirK = UnitConversions.ToKelvin(CDbl(nudHotTemperature.Value), _temperatureUnit),
                    .ColdReservoirK = UnitConversions.ToKelvin(CDbl(nudColdTemperature.Value), _temperatureUnit),
                    .MinimumVolumeM3 = CDbl(nudVolume1.Value),
                    .ExpansionVolumeM3 = CDbl(nudVolume2.Value),
                    .InitialPressureKPa = CDbl(nudPressure1.Value),
                    .WorkingFluid = SelectedGasName(),
                    .Gamma = CDbl(nudGamma.Value),
                    .GasConstantKJkgK = CDbl(nudGasConstant.Value),
                    .MassKg = CDbl(nudMass.Value),
                    .CyclesPerMinute = CDbl(nudCycleRate.Value),
                    .DiagramMode = GetCarnotDiagramMode()
                }

                Dim result As CarnotResult = CarnotEngine.Calculate(input)
                _carnotResult = result
                UpdateCarnotOutputs(result)
            Catch ex As Exception
                Dim failed As New CarnotResult()
                failed.Input = input
                failed.IsValid = False
                failed.ValidationMessage = "Could not read the cycle inputs: " + ex.Message
                _carnotResult = failed
                UpdateCarnotOutputs(failed)
            End Try

            picCarnot.Invalidate()
            UpdateHeaderStatus()
        End Sub

        Private Sub UpdateCarnotOutputs(result As CarnotResult)
            If result Is Nothing Then Return

            If Not result.IsValid Then
                metricEfficiency.SetReadout("Thermal efficiency", "—", "%", True)
                metricNetWork.SetReadout("Net work", "—", "kJ", False)
                metricPower.SetReadout("Power", "—", "kW", False)
                metricMep.SetReadout("MEP", "—", "kPa", False)
                dgvCarnotPerformance.Rows.Clear()
                dgvCarnotPerformance.Rows.Add("Input status", result.ValidationMessage)
                dgvCarnotPerformance.ClearSelection()
                dgvCarnotStates.Rows.Clear()
                dgvCarnotStates.ClearSelection()
                lblCarnotCursor.Text = result.ValidationMessage
                lblCarnotCursor.ForeColor = Theme.Accent
                Return
            End If

            metricEfficiency.SetReadout("Thermal efficiency", Fmt(result.ThermalEfficiency * 100.0, "0.0"), "%", True)
            metricNetWork.SetReadout("Net work", Fmt(result.NetWorkKJ, "0.000"), "kJ", False)
            metricPower.SetReadout("Power", Fmt(result.PowerKW, "0.000"), "kW", False)
            metricMep.SetReadout("MEP", Fmt(result.MeanEffectivePressureKPa, "0.00"), "kPa", False)

            dgvCarnotPerformance.Rows.Clear()
            dgvCarnotPerformance.Rows.Add("Heat added Q_H", Fmt(result.HeatAddedKJ, "0.000") + " kJ")
            dgvCarnotPerformance.Rows.Add("Heat rejected Q_C", Fmt(result.HeatRejectedKJ, "0.000") + " kJ")
            dgvCarnotPerformance.Rows.Add("Entropy change ΔS", Fmt(result.EntropyChangeKJPerK, "0.00000") + " kJ/K")
            dgvCarnotPerformance.Rows.Add("Compression ratio r_v = V₃/V₁", Fmt(result.CompressionRatio, "0.000"))
            dgvCarnotPerformance.Rows.Add("Isothermal expansion V₂/V₁", Fmt(result.IsothermalExpansionRatio, "0.000"))
            dgvCarnotPerformance.Rows.Add("Isentropic volume ratio", Fmt(result.IsentropicVolumeRatio, "0.000"))
            dgvCarnotPerformance.Rows.Add("Refrigerator COP", Fmt(result.RefrigeratorCOP, "0.000"))
            dgvCarnotPerformance.Rows.Add("Heat-pump COP", Fmt(result.HeatPumpCOP, "0.000"))
            dgvCarnotPerformance.Rows.Add("Working mass m", Fmt(result.Input.MassKg, "0.######") + " kg")
            dgvCarnotPerformance.Rows.Add("Cycle rate", Fmt(result.Input.CyclesPerMinute, "0.##") + " /min")
            dgvCarnotPerformance.ClearSelection()

            dgvCarnotStates.Rows.Clear()
            For Each state As CarnotState In result.States
                dgvCarnotStates.Rows.Add(
                    state.Index.ToString(CultureInfo.InvariantCulture),
                    Fmt(state.TemperatureK, "0.0"),
                    FormatPressure(state.PressureKPa),
                    FormatVolume(state.VolumeM3),
                    Fmt(state.EntropyKJPerK, "0.00000"))
            Next
            dgvCarnotStates.ClearSelection()

            lblCarnotCursor.Text = "Hover a process line to inspect its local coordinates."
            lblCarnotCursor.ForeColor = Theme.TextMuted
        End Sub

        Private Sub CalculateSteel(forceRefresh As Boolean)
            If forceRefresh Then
                lblSteelDiagramHint.Text = "The marker tracks the current composition and temperature."
            End If
            Dim input As SteelInput = Nothing
            Try
                input = New SteelInput With {
                    .CarbonWtPct = CDbl(nudCarbon.Value),
                    .TargetTemperatureC = CDbl(nudTargetTemp.Value),
                    .Process = SelectedProcess(),
                    .Medium = SelectedMedium(),
                    .HoldingMinutes = CDbl(nudHold.Value),
                    .TemperingTemperatureC = CDbl(nudTemper.Value),
                    .SectionThicknessMm = CDbl(nudThickness.Value),
                    .Prior = SelectedPrior(),
                    .Preset = SelectedPreset(),
                    .DiagramMode = GetSteelDiagramMode()
                }

                Dim result As SteelResult = SteelMetallurgy.Calculate(input)
                _steelResult = result
                UpdateSteelOutputs(result)
            Catch ex As Exception
                Dim failed As New SteelResult()
                failed.Input = input
                failed.IsValid = False
                failed.ValidationMessage = "Could not read the metallurgical inputs: " + ex.Message
                _steelResult = failed
                UpdateSteelOutputs(failed)
            End Try

            picSteel.Invalidate()
            UpdateHeaderStatus()
        End Sub

        Private Sub UpdateSteelOutputs(result As SteelResult)
            If result Is Nothing Then Return

            If Not result.IsValid Then
                metricAlloy.SetReadout("Alloy class", "—", "wt% C", False)
                metricGrade.SetReadout("AISI / SAE", "—", "approx.", False)
                metricRange.SetReadout("Recommended", "—", "°C", True)
                metricHardness.SetReadout("Hardness", "—", "class", False)
                dgvSteelAssessment.Rows.Clear()
                dgvSteelAssessment.Rows.Add("Input status", result.ValidationMessage)
                dgvSteelAssessment.ClearSelection()
                txtSteelNotes.Text = result.ValidationMessage
                lblSteelDiagramHint.Text = result.ValidationMessage
                lblSteelDiagramHint.ForeColor = Theme.Accent
                Return
            End If

            Dim carbonText As String = Fmt(result.Input.CarbonWtPct, "0.###") + " wt% C"
            metricAlloy.SetReadout("Alloy class", result.AlloyCategory, carbonText, False)

            Dim gradeValue As String = result.AisiGrade
            Dim gradeUnit As String = "approx. AISI/SAE"
            If gradeValue.StartsWith("No", StringComparison.OrdinalIgnoreCase) Then
                gradeValue = "n/a"
                gradeUnit = "no 10xx grade"
            Else
                gradeValue = gradeValue.Replace(" (approx.)", String.Empty)
            End If
            metricGrade.SetReadout("AISI / SAE", gradeValue, gradeUnit, False)

            If result.RecommendedRangeMinC.HasValue AndAlso result.RecommendedRangeMaxC.HasValue Then
                metricRange.SetReadout("Recommended", FormatInteger(result.RecommendedRangeMinC.Value) + "–" +
                                       FormatInteger(result.RecommendedRangeMaxC.Value), "°C", True)
            Else
                metricRange.SetReadout("Recommended", "n/a", "not applicable", True)
            End If
            metricHardness.SetReadout("Hardness", result.HardnessLevel, "class", False)

            dgvSteelAssessment.Rows.Clear()
            dgvSteelAssessment.Rows.Add("Alloy category",
                                        result.AlloyCategory +
                                        If(String.IsNullOrEmpty(result.AlloySubtype), String.Empty, " · " + result.AlloySubtype))
            dgvSteelAssessment.Rows.Add("AISI / SAE approximate grade", result.AisiGrade)
            dgvSteelAssessment.Rows.Add("Critical temperatures", result.CriticalTemperatures)
            dgvSteelAssessment.Rows.Add("Recommended heating range",
                                        result.ProcessTitle + " · " + result.RecommendedRange)
            dgvSteelAssessment.Rows.Add("Recommended medium", result.RecommendedMedium)
            dgvSteelAssessment.Rows.Add("Process guidance", result.ProcessDescription)
            Dim applicabilityRow As Integer = dgvSteelAssessment.Rows.Add(
                "Applicability",
                If(result.IsProcessApplicable,
                   "Applies to this composition and treatment.",
                   result.ProcessApplicabilityNote))
            If Not result.IsProcessApplicable Then
                dgvSteelAssessment.Rows(applicabilityRow).DefaultCellStyle.ForeColor = Theme.Accent
            End If
            dgvSteelAssessment.Rows.Add("Hardenability / section response", result.HardenabilityAssessment)
            dgvSteelAssessment.Rows.Add("Equilibrium phases at marker", result.EquilibriumPhases)
            dgvSteelAssessment.Rows.Add("Room-temperature microstructure", result.Microstructure)
            dgvSteelAssessment.Rows.Add("Hardness level", result.HardnessLevel + " · " + result.HardnessEstimate)
            dgvSteelAssessment.Rows.Add("Ductility rating", result.DuctilityRating)
            dgvSteelAssessment.Rows.Add("Toughness rating", result.ToughnessRating)
            dgvSteelAssessment.Rows.Add("Relative tensile strength", result.TensileRating)
            dgvSteelAssessment.Rows.Add("Machinability", result.MachinabilityRating)
            dgvSteelAssessment.Rows.Add("Internal stress & distortion", result.StressRisk)
            dgvSteelAssessment.Rows.Add("Magnetic state at marker", result.MagneticState)
            dgvSteelAssessment.ClearSelection()

            Dim notes As New StringBuilder()
            notes.AppendLine("TYPICAL APPLICATIONS")
            notes.AppendLine(result.Applications)
            notes.AppendLine()
            notes.AppendLine("METALLURGY NOTES")
            notes.AppendLine(result.Notes)
            txtSteelNotes.Text = notes.ToString()
            txtSteelNotes.SelectionStart = 0
            txtSteelNotes.SelectionLength = 0

            If GetSteelDiagramMode() = SteelDiagramMode.PhaseDiagram Then
                lblSteelDiagramHint.Text = "Marker: " + Fmt(result.Input.CarbonWtPct, "0.###") + " wt% C at " +
                                           Fmt(result.ProcessTemperatureC, "0") + " °C · " +
                                           result.EquilibriumPhases
            Else
                lblSteelDiagramHint.Text = "Selected cycle: " + result.ProcessTitle + " · " +
                                           MediumName(result.Input.Medium) + " · process " +
                                           Fmt(result.ProcessTemperatureC, "0") + " °C"
            End If
            lblSteelDiagramHint.ForeColor = Theme.TextMuted
        End Sub

        Private Shared Function MediumName(medium As CoolingMedium) As String
            Select Case medium
                Case CoolingMedium.Furnace
                    Return "furnace cooling"
                Case CoolingMedium.StillAir
                    Return "still air"
                Case CoolingMedium.Oil
                    Return "oil quench"
                Case CoolingMedium.Water
                    Return "water quench"
                Case CoolingMedium.Brine
                    Return "brine quench"
                Case CoolingMedium.MoltenSalt
                    Return "molten salt"
                Case CoolingMedium.AmmoniaGas
                    Return "ammonia gas"
                Case Else
                    Return medium.ToString()
            End Select
        End Function

        Private Shared Function Fmt(value As Double, format As String) As String
            Return value.ToString(format, CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatInteger(value As Double) As String
            Return Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatPressure(value As Double) As String
            If Math.Abs(value) >= 1000.0 Then Return value.ToString("0", CultureInfo.InvariantCulture)
            If Math.Abs(value) >= 100.0 Then Return value.ToString("0.0", CultureInfo.InvariantCulture)
            If Math.Abs(value) >= 10.0 Then Return value.ToString("0.00", CultureInfo.InvariantCulture)
            Return value.ToString("0.000", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatVolume(value As Double) As String
            If Math.Abs(value) >= 1.0 Then Return value.ToString("0.####", CultureInfo.InvariantCulture)
            Return value.ToString("0.#####", CultureInfo.InvariantCulture)
        End Function
    End Class
End Namespace
