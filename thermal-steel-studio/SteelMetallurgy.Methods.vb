Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Text

Namespace ThermalSteelStudio
    Public Class HardnessEstimate
        Public Property Level As String = "—"
        Public Property Detail As String = "—"
    End Class

    Partial Public NotInheritable Class SteelMetallurgy
        Public Shared Function LiquidusTemperature(carbon As Double) As Double
            If carbon <= 4.3 Then
                Return 1538.0 - (1538.0 - 1147.0) * (carbon / 4.3)
            End If
            Dim bounded As Double = Math.Min(6.67, carbon)
            Return 1147.0 + (bounded - 4.3) * (1250.0 - 1147.0) / (6.67 - 4.3)
        End Function

        Public Shared Function EquilibriumPhasesAt(carbon As Double, temperatureC As Double) As String
            Dim t As Double = temperatureC
            Dim c As Double = carbon
            Dim liquidus As Double = LiquidusTemperature(c)

            If c < 0.008 Then
                If t >= 1538.0 Then Return "Liquid"
                If t >= 1394.0 Then Return "Delta ferrite (δ) + austenite (γ)"
                If t >= 911.0 Then Return "Austenite (γ)"
                Return "Ferrite (α)"
            End If

            If c <= 2.0 Then
                If t > liquidus + 0.5 Then Return "Liquid"
                If t >= 1147.0 - 0.5 Then Return "Liquid + austenite (γ)"

                Dim upper As Double? = UpperCriticalTemperature(c)
                Dim upperValue As Double = If(upper.HasValue, upper.Value, 723.0)

                If t > 723.5 Then
                    If t >= upperValue - 0.5 Then Return "Austenite (γ)"
                    If c < 0.8 Then Return "Ferrite (α) + austenite (γ)"
                    If c > 0.8 Then Return "Austenite (γ) + cementite (Fe3C)"
                    Return "Austenite (γ) at the eutectoid boundary"
                End If

                If t >= 722.5 Then
                    Return "At A1 boundary: ferrite/cementite and austenite coexist"
                End If

                If c < 0.8 Then
                    Return "Ferrite (α) + cementite (Fe3C); pearlite present"
                Else
                    Return "Ferrite (α) + cementite (Fe3C); pearlite + proeutectoid cementite"
                End If
            End If

            ' Cast iron branch: simplified Fe-Fe3C equilibria above 2.0 wt% C.
            If t > liquidus + 0.5 Then Return "Liquid"
            If t >= 1147.0 - 0.5 Then
                If c < 4.3 Then Return "Liquid + austenite (γ)"
                If c > 4.3 Then Return "Liquid + cementite (Fe3C)"
                Return "Liquid + austenite (γ) + cementite (Fe3C) at the eutectic"
            End If
            If t > 723.5 Then Return "Austenite (γ) + cementite (Fe3C); ledeburite family"
            Return "Pearlite + cementite (white cast iron); graphite if graphitised"
        End Function

        Private Shared Function ResultingMicrostructure(carbon As Double, input As SteelInput,
                                                       hardenability As String) As String
            If input.Process = SteelProcess.Equilibrium Then
                If input.Prior = PriorCondition.Quenched Then
                    Return "Untempered martensite from the prior quench; not an equilibrium structure"
                ElseIf input.Prior = PriorCondition.ColdWorked Then
                    Return "Deformed ferrite + pearlite with retained cold work"
                ElseIf input.Prior = PriorCondition.Cast Then
                    Return "Cast ferrite/pearlite with interdendritic segregation"
                End If
            End If

            If carbon > 2.0 Then
                Select Case input.Process
                    Case SteelProcess.Nitriding
                        Return "Nitride case on cast iron; graphite interrupts a continuous hard layer"
                    Case SteelProcess.Carburising
                        Return "Not applicable: carburising is a low-carbon steel process"
                    Case SteelProcess.Hardening
                        Return "Not applicable: cast iron is outside the plain-carbon hardening rules"
                    Case Else
                        Return "Pearlite + cementite (white cast iron); graphite if graphitised"
                End Select
            End If

            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    If carbon < 0.8 Then
                        Return "Coarse pearlite + proeutectoid ferrite (soft, ductile)"
                    ElseIf Math.Abs(carbon - 0.8) <= 0.03 Then
                        Return "Coarse pearlite"
                    Else
                        Return "Coarse pearlite + proeutectoid cementite network"
                    End If
                Case SteelProcess.ProcessAnnealing
                    If carbon >= 0.25 Then
                        Return "Stress-relieved structure; process annealing is not intended above 0.25 wt% C"
                    End If
                    If input.Prior = PriorCondition.ColdWorked Then
                        Return "Recrystallised ferrite + fine pearlite; cold-work stresses relieved"
                    End If
                    Return "Ferrite + fine pearlite; internal stresses relieved"
                Case SteelProcess.Spheroidizing
                    Return "Spheroidite: Fe3C spheroids in a soft ferrite matrix"
                Case SteelProcess.Normalizing
                    If carbon < 0.76 Then
                        Return "Fine pearlite + proeutectoid ferrite"
                    ElseIf carbon <= 0.83 Then
                        Return "Fine pearlite"
                    Else
                        Return "Fine pearlite + proeutectoid cementite"
                    End If
                Case SteelProcess.Hardening
                    If MediumSeverity(input.Medium) <= 0 Then
                        If input.Medium = CoolingMedium.AmmoniaGas Then
                            Return "Ferrite + pearlite; ammonia gas is not a hardening quench"
                        End If
                        Return "Ferrite + pearlite; slow cooling cannot form martensite"
                    End If
                    If IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium) Then
                        If carbon > 0.8 Then
                            Return "Martensite + retained austenite (high-carbon steel)"
                        ElseIf carbon < 0.2 Then
                            Return "Low-carbon martensite (limited hardness)"
                        Else
                            Return "Martensite (acicular, hard and brittle)"
                        End If
                    End If
                    If HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium) Then
                        Return "Surface martensite + fine-pearlite/ferrite core (incomplete through-hardening)"
                    End If
                    Return "Fine pearlite + ferrite; selected cooling is too slow for martensite"
                Case SteelProcess.Tempering
                    If input.TemperingTemperatureC < 200.0 Then
                        Return "Low-tempered martensite (high hardness, limited stress relief)"
                    ElseIf input.TemperingTemperatureC < 500.0 Then
                        Return "Medium-tempered martensite with a fine carbide dispersion"
                    Else
                        Return "High-tempered martensite (tempered sorbite) with spheroidising carbides"
                    End If
                Case SteelProcess.Nitriding
                    Return "Iron-nitride compound case (ε/γ′) + diffusion zone; ferrite/pearlite core"
                Case SteelProcess.Carburising
                    Return "High-carbon martensitic case + low-carbon ferrite/pearlite core (after quench)"
                Case Else
                    If carbon < 0.8 Then
                        Return "Ferrite + coarse pearlite (equilibrium)"
                    ElseIf carbon <= 0.83 Then
                        Return "Coarse pearlite (equilibrium)"
                    Else
                        Return "Pearlite + proeutectoid cementite network (equilibrium)"
                    End If
            End Select
        End Function

        Private Shared Function EstimateHardness(carbon As Double, input As SteelInput,
                                                 hardenability As String) As HardnessEstimate
            Dim estimate As New HardnessEstimate()

            If carbon > 2.0 Then
                estimate.Level = "Medium"
                estimate.Detail = "≈ 170–250 HB (cast iron; strongly structure dependent)"
                Return estimate
            End If

            Select Case input.Process
                Case SteelProcess.Nitriding
                    Dim core As Double = AnnealedHardnessHb(carbon)
                    estimate.Level = "Very high (case)"
                    estimate.Detail = "Case ≈ 58–65 HRC equivalent; core ≈ " +
                                     FormatIntegerRange(core - 15.0, core + 15.0) + " HB"
                    Return estimate
                Case SteelProcess.Carburising
                    Dim core As Double = AnnealedHardnessHb(carbon)
                    estimate.Level = "Very high (case)"
                    estimate.Detail = "Case ≈ 58–63 HRC; core ≈ " +
                                     FormatIntegerRange(core - 15.0, core + 15.0) + " HB"
                    Return estimate
                Case SteelProcess.Tempering
                    Dim asQuenched As Double = AsQuenchedHrc(carbon)
                    Dim loss As Double = 0.058 * Math.Max(0.0, input.TemperingTemperatureC - 100.0)
                    Dim centre As Double = Clamp(asQuenched - loss, 10.0, 65.0)
                    estimate.Level = LevelFromHrc(centre)
                    estimate.Detail = FormatDecimalRange(centre - 2.0, centre + 2.0) +
                                      " HRC (tempered martensite; approximate)"
                    Return estimate
                Case SteelProcess.Hardening
                    Dim throughHardened As Boolean = IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium)
                    Dim surfaceHardened As Boolean = HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium)
                    If throughHardened OrElse surfaceHardened Then
                        Dim centre As Double = AsQuenchedHrc(carbon)
                        If throughHardened Then
                            estimate.Level = LevelFromHrc(centre)
                            estimate.Detail = FormatDecimalRange(centre - 3.0, centre + 3.0) +
                                              " HRC (martensite; approximate)"
                        Else
                            Dim core As Double = NormalizedHardnessHb(carbon)
                            estimate.Level = "High (case)"
                            estimate.Detail = "Case ≈ " + FormatDecimalRange(centre - 3.0, centre + 3.0) +
                                              " HRC; core ≈ " + FormatIntegerRange(core - 12.0, core + 12.0) + " HB"
                        End If
                        Return estimate
                    End If
                    Dim slowCooled As Double
                    If MediumSeverity(input.Medium) <= 0 Then
                        slowCooled = AnnealedHardnessHb(carbon)
                    Else
                        slowCooled = NormalizedHardnessHb(carbon)
                    End If
                    estimate.Level = LevelFromHb(slowCooled)
                    estimate.Detail = "≈ " + FormatIntegerRange(slowCooled - 12.0, slowCooled + 12.0) +
                                      " HB (martensite not formed)"
                    Return estimate
                Case SteelProcess.FullAnnealing, SteelProcess.Equilibrium
                    Dim hb As Double = AnnealedHardnessHb(carbon)
                    estimate.Level = LevelFromHb(hb)
                    estimate.Detail = "≈ " + FormatIntegerRange(hb - 10.0, hb + 10.0) +
                                      " HB (ferrite/pearlite; approximate)"
                    Return estimate
                Case SteelProcess.ProcessAnnealing
                    Dim hb As Double = Math.Min(210.0, 70.0 + 105.0 * carbon)
                    estimate.Level = LevelFromHb(hb)
                    estimate.Detail = "≈ " + FormatIntegerRange(hb - 10.0, hb + 10.0) +
                                      " HB (stress-relieved; approximate)"
                    Return estimate
                Case SteelProcess.Spheroidizing
                    Dim hb As Double = Math.Min(220.0, 65.0 + 85.0 * carbon)
                    estimate.Level = LevelFromHb(hb)
                    estimate.Detail = "≈ " + FormatIntegerRange(hb - 10.0, hb + 10.0) +
                                      " HB (spheroidite; approximate)"
                    Return estimate
                Case SteelProcess.Normalizing
                    Dim hb As Double = NormalizedHardnessHb(carbon)
                    estimate.Level = LevelFromHb(hb)
                    estimate.Detail = "≈ " + FormatIntegerRange(hb - 12.0, hb + 12.0) +
                                      " HB (fine pearlite; approximate)"
                    Return estimate
                Case Else
                    Dim hb As Double = AnnealedHardnessHb(carbon)
                    estimate.Level = LevelFromHb(hb)
                    estimate.Detail = "≈ " + FormatIntegerRange(hb - 10.0, hb + 10.0) + " HB"
                    Return estimate
            End Select
        End Function

        Private Shared Function EstimateDuctility(carbon As Double, input As SteelInput,
                                                  hardenability As String) As String
            If carbon > 2.0 Then Return "Very low (cast iron is brittle in tension)"

            If input.Process = SteelProcess.Nitriding Then
                Return "Low at the case / moderate in the core (hard compound layer)"
            End If
            If input.Process = SteelProcess.Carburising Then
                Return "Low at the case / moderate–high in the core"
            End If
            If input.Process = SteelProcess.Hardening AndAlso
               (IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium) OrElse
                HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium)) Then
                Return "Very low (as-quenched martensite)"
            End If

            Dim score As Double = BaseDuctility(carbon)
            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    score += 0.8
                Case SteelProcess.ProcessAnnealing
                    score += 0.9
                Case SteelProcess.Spheroidizing
                    score += 1.0
                Case SteelProcess.Normalizing
                    score += 0.1
                Case SteelProcess.Hardening
                    score -= 0.2
                Case SteelProcess.Tempering
                    If input.TemperingTemperatureC < 200.0 Then
                        score = 1.2 + 0.2 * score
                    ElseIf input.TemperingTemperatureC < 500.0 Then
                        score = 2.0 + 0.3 * score
                    Else
                        score = 3.0 + 0.4 * score
                    End If
            End Select
            Return RatingWord(score) + " (" + DuctilityReason(input.Process) + ")"
        End Function

        Private Shared Function EstimateToughness(carbon As Double, input As SteelInput,
                                                  hardenability As String) As String
            If carbon > 2.0 Then Return "Very low (cast iron)"
            If input.Process = SteelProcess.Nitriding Then
                Return "Low case toughness / moderate core toughness"
            End If
            If input.Process = SteelProcess.Carburising Then
                Return "Low case toughness / high core toughness"
            End If
            If input.Process = SteelProcess.Hardening AndAlso
               (IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium) OrElse
                HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium)) Then
                Return "Very low (untempered martensite is brittle)"
            End If

            Dim score As Double = BaseToughness(carbon)
            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    score += 0.5
                Case SteelProcess.ProcessAnnealing
                    score += 0.8
                Case SteelProcess.Spheroidizing
                    score += 0.8
                Case SteelProcess.Normalizing
                    score += 0.2
                Case SteelProcess.Hardening
                    score -= 0.1
                Case SteelProcess.Tempering
                    score = Math.Min(4.6, 1.0 + (input.TemperingTemperatureC / 700.0) * 2.5 + score * 0.25)
            End Select
            Return RatingWord(score) + " (" + ToughnessReason(input.Process) + ")"
        End Function

        Private Shared Function EstimateTensileStrength(carbon As Double, input As SteelInput,
                                                        hardenability As String) As String
            If carbon > 2.0 Then
                Return "Low · ≈ 150–350 MPa (cast iron; approximate)"
            End If

            Dim baseUts As Double = AnnealedUts(carbon)
            Dim centre As Double
            Dim explanation As String = "approximate"

            Select Case input.Process
                Case SteelProcess.Normalizing
                    centre = Math.Min(1200.0, baseUts * 1.15 + 20.0)
                    explanation = "fine pearlite"
                Case SteelProcess.ProcessAnnealing
                    centre = baseUts * 0.95
                    explanation = "stress-relieved"
                Case SteelProcess.Spheroidizing
                    centre = baseUts * 0.88
                    explanation = "spheroidite"
                Case SteelProcess.FullAnnealing, SteelProcess.Equilibrium
                    centre = baseUts
                    explanation = "annealed/equilibrium"
                Case SteelProcess.Hardening
                    If IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium) OrElse
                       HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium) Then
                        centre = Math.Min(2100.0, 600.0 + 1600.0 * carbon)
                        explanation = "martensite"
                    Else
                        centre = Math.Min(1200.0, baseUts * 1.1)
                        explanation = "cooling did not form martensite"
                    End If
                Case SteelProcess.Tempering
                    Dim hardened As Double = Math.Min(2100.0, 600.0 + 1600.0 * carbon)
                    If input.TemperingTemperatureC < 200.0 Then
                        centre = hardened * 0.9
                    ElseIf input.TemperingTemperatureC < 500.0 Then
                        centre = hardened * 0.78
                    Else
                        centre = hardened * 0.62
                    End If
                    explanation = "tempered martensite"
                Case SteelProcess.Nitriding
                    centre = baseUts
                    explanation = "core; the nitride case is a wear layer, not a bulk strength gain"
                Case SteelProcess.Carburising
                    centre = baseUts
                    explanation = "core; the carburised case is much stronger in wear"
                Case Else
                    centre = baseUts
            End Select

            Dim rating As String = RatingFromTensile(centre)
            Return rating + " · ≈ " + FormatIntegerRange(centre * 0.9, centre * 1.1) +
                   " MPa (" + explanation + ")"
        End Function

        Private Shared Function EstimateMachinability(carbon As Double, input As SteelInput) As String
            If carbon > 2.0 Then Return "Fair–good (graphite assists chip breaking)"

            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    If carbon < 0.8 Then Return "Excellent (coarse pearlite; best machinability)"
                    Return "Good (coarse pearlite + cementite)"
                Case SteelProcess.ProcessAnnealing
                    Return "Good–excellent (stress-relieved, recrystallised)"
                Case SteelProcess.Spheroidizing
                    Return "Excellent (spheroidal Fe3C reduces tool wear)"
                Case SteelProcess.Normalizing
                    Return "Good (uniform fine pearlite)"
                Case SteelProcess.Hardening
                    If IsThroughHardenable(carbon, input.SectionThicknessMm, input.Medium) OrElse
                       HasSurfaceMartensite(carbon, input.SectionThicknessMm, input.Medium) Then
                        Return "Poor (martensite; grind rather than machine)"
                    End If
                    Return "Fair (selected cooling did not form martensite)"
                Case SteelProcess.Tempering
                    If input.TemperingTemperatureC < 200.0 Then Return "Poor (high-hardness tempered martensite)"
                    If input.TemperingTemperatureC < 500.0 Then Return "Fair (medium-tempered martensite)"
                    Return "Good (high-tempered martensite)"
                Case SteelProcess.Nitriding
                    Return "Poor after case formation (hard, thin case)"
                Case SteelProcess.Carburising
                    Return "Fair before quench; poor after case hardening"
                Case Else
                    If carbon < 0.25 Then Return "Good (soft, ferrite-rich matrix)"
                    If carbon < 0.6 Then Return "Fair–good (pearlite content increases tool wear)"
                    If carbon <= 1.0 Then Return "Fair (coarse pearlite preferred)"
                    Return "Poor (high cementite fraction)"
            End Select
        End Function

        Private Shared Function EstimateStressRisk(carbon As Double, input As SteelInput,
                                                   hardenability As String) As String
            Dim risk As String
            Dim detail As String = String.Empty

            Select Case input.Process
                Case SteelProcess.Hardening
                    Select Case input.Medium
                        Case CoolingMedium.Brine
                            risk = "Very high"
                            detail = "Brine produces violent, non-uniform cooling and the highest cracking/distortion risk."
                        Case CoolingMedium.Water
                            risk = "High"
                            detail = "Water can form a vapor blanket, causing soft spots and severe distortion."
                        Case CoolingMedium.Oil
                            risk = "Moderate"
                            detail = "Oil cools more uniformly than water but may not through-harden thick sections."
                        Case CoolingMedium.MoltenSalt
                            risk = "Low–moderate"
                            detail = "Molten salt gives more uniform, isothermal cooling and lower distortion."
                        Case CoolingMedium.StillAir
                            risk = "Low"
                            detail = "Still air gives low thermal stress but cannot form martensite in most sections."
                        Case CoolingMedium.Furnace
                            risk = "Low"
                            detail = "Furnace cooling is slow and uniform; no martensite forms."
                        Case CoolingMedium.AmmoniaGas
                            risk = "Low"
                            detail = "Ammonia gas is a nitriding atmosphere, not a hardening quench."
                        Case Else
                            risk = "Moderate"
                            detail = "Thermal gradients depend on the selected medium."
                    End Select
                    If carbon > 0.6 Then detail += " High-carbon martensite is crack-sensitive; temper immediately."
                    If input.SectionThicknessMm >= 50.0 Then detail += " The thick section increases the core–surface gradient."
                Case SteelProcess.Tempering
                    risk = "Low–moderate"
                    detail = "Tempering relieves quench stress and lowers distortion; cool in still air after the hold."
                    If input.TemperingTemperatureC < 200.0 Then detail += " Low-temperature tempering removes only part of the residual stress."
                Case SteelProcess.Nitriding
                    risk = "Low"
                    detail = "No quench is used, so distortion is low; a thin compound layer can crack under impact."
                Case SteelProcess.Carburising
                    If MediumSeverity(input.Medium) >= 4 Then
                        risk = "High"
                        detail = "A severe quench after carburising adds case/core mismatch and distortion risk."
                    Else
                        risk = "Moderate"
                        detail = "The case/core carbon gradient adds residual stress, especially after quenching."
                    End If
                Case SteelProcess.FullAnnealing
                    risk = "Very low"
                    detail = "Slow furnace cooling keeps thermal gradients and distortion low."
                Case SteelProcess.ProcessAnnealing, SteelProcess.Spheroidizing
                    risk = "Low"
                    detail = "Subcritical heating and slow cooling relieve rather than introduce stress."
                Case SteelProcess.Normalizing
                    risk = "Low"
                    detail = "Still-air cooling produces modest thermal gradients; thick sections cool less uniformly."
                Case Else
                    risk = "Depends on prior condition"
                    detail = "No new thermal cycle is applied, so existing residual stress remains."
            End Select

            If input.Prior = PriorCondition.ColdWorked AndAlso
               input.Process <> SteelProcess.ProcessAnnealing AndAlso input.Process <> SteelProcess.FullAnnealing Then
                detail += " Prior cold work adds stored energy and distortion potential."
            End If

            Return risk + " · " + detail
        End Function

        Private Shared Function BuildApplications(carbon As Double, input As SteelInput) As String
            Dim baseText As String
            If carbon < 0.008 Then
                baseText = "Research iron, magnetic cores and specialty low-carbon components."
            ElseIf carbon < 0.15 Then
                baseText = "Sheet, wire, nails, chain and deep-drawn parts."
            ElseIf carbon < 0.25 Then
                baseText = "Bolts, nuts, brackets, shafts and carburised case-hardened parts."
            ElseIf carbon < 0.6 Then
                baseText = "Axles, gears, crankshafts, connecting rods and railway components."
            ElseIf carbon <= 1.0 Then
                baseText = "Springs, knives, files, hammers, drills and cutting tools."
            ElseIf carbon <= 2.0 Then
                baseText = "Dies, punches, wear plates and high-carbon tooling."
            Else
                baseText = "Engine blocks, machine bases, pipes, brake discs and wear liners."
            End If

            Dim treatmentFit As String
            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    treatmentFit = "Treatment fit: machining stock or components needing maximum ductility."
                Case SteelProcess.ProcessAnnealing
                    treatmentFit = "Treatment fit: cold-formed wire, sheet and fasteners."
                Case SteelProcess.Spheroidizing
                    treatmentFit = "Treatment fit: high-carbon tool and bearing stock before machining or hardening."
                Case SteelProcess.Normalizing
                    treatmentFit = "Treatment fit: forgings and castings needing uniform grain and moderate strength."
                Case SteelProcess.Hardening
                    treatmentFit = "Treatment fit: wear parts, cutting edges and tools; always follow with tempering."
                Case SteelProcess.Tempering
                    treatmentFit = "Treatment fit: tools, springs and shafts after hardening, tuned for toughness."
                Case SteelProcess.Nitriding
                    treatmentFit = "Treatment fit: gears, camshafts and wear surfaces where low distortion matters."
                Case SteelProcess.Carburising
                    treatmentFit = "Treatment fit: gears, pins and shafts needing a hard case and tough core."
                Case Else
                    treatmentFit = "Treatment fit: reference structure and process baseline."
            End Select

            Dim presetText As String = String.Empty
            Select Case input.Preset
                Case ApplicationPreset.Gears
                    presetText = " Preset context: gears (wear resistance with a tough core)."
                Case ApplicationPreset.CuttingTools
                    presetText = " Preset context: cutting tools (high hardness, limited toughness)."
                Case ApplicationPreset.Shafts
                    presetText = " Preset context: shafts (strength with moderate toughness)."
                Case ApplicationPreset.BoltsAndWires
                    presetText = " Preset context: bolts and wire (formability and stress relief)."
            End Select

            Return baseText + " " + treatmentFit + presetText
        End Function

        Private Shared Function BuildNotes(carbon As Double, input As SteelInput,
                                           guidance As ProcessGuidance, hardenability As String) As String
            Dim notes As New List(Of String)()
            Dim processTempC As Double = ProcessTemperature(input)
            If Not String.IsNullOrWhiteSpace(guidance.Description) Then notes.Add(guidance.Description)
            If Not guidance.IsApplicable AndAlso Not String.IsNullOrWhiteSpace(guidance.ApplicabilityNote) Then
                notes.Add(guidance.ApplicabilityNote)
            End If

            If guidance.RangeMinC.HasValue AndAlso guidance.RangeMaxC.HasValue Then
                If processTempC < guidance.RangeMinC.Value - 0.5 Then
                    notes.Add("The process temperature is below the recommended range for this treatment.")
                ElseIf processTempC > guidance.RangeMaxC.Value + 0.5 Then
                    notes.Add("The process temperature is above the recommended range for this treatment.")
                End If
            End If

            Select Case input.Process
                Case SteelProcess.FullAnnealing
                    If input.Medium <> CoolingMedium.Furnace Then
                        notes.Add("Full annealing assumes slow furnace cooling; the selected medium may prevent coarse pearlite.")
                    End If
                Case SteelProcess.Normalizing
                    If MediumSeverity(input.Medium) >= 2 Then
                        notes.Add("Normalizing requires still-air cooling; a faster medium can produce martensite or fine pearlite instead.")
                    End If
                Case SteelProcess.Hardening
                    notes.Add(hardenability)
                    If input.Medium = CoolingMedium.Furnace OrElse input.Medium = CoolingMedium.AmmoniaGas Then
                        notes.Add("Select water, brine, oil or another quenching medium to attempt martensite formation.")
                    End If
                    If carbon > 0.6 Then
                        notes.Add("High-carbon martensite is crack-sensitive; temper immediately after the quench.")
                    End If
                Case SteelProcess.Tempering
                    If input.Medium <> CoolingMedium.StillAir Then
                        notes.Add("After tempering, still-air cooling is normally sufficient; the selected medium is not the tempering atmosphere.")
                    End If
                Case SteelProcess.Nitriding
                    If input.Medium <> CoolingMedium.AmmoniaGas Then
                        notes.Add("Nitriding needs an ammonia-bearing atmosphere; the selected cooling medium is not the nitriding atmosphere.")
                    End If
                    notes.Add("Plain-carbon steel forms a thinner, less robust nitride case than dedicated nitriding steels.")
                Case SteelProcess.Carburising
                    If carbon > 0.25 Then
                        notes.Add("Carburising is intended for a low-carbon core; this composition already contains substantial carbon.")
                    End If
                    If input.Medium = CoolingMedium.Furnace OrElse input.Medium = CoolingMedium.StillAir Then
                        notes.Add("The carburised case normally needs a quench and temper to develop high hardness.")
                    End If
                Case SteelProcess.ProcessAnnealing
                    If carbon >= 0.25 Then
                        notes.Add("For this carbon level, full annealing or normalizing is a more typical softening route.")
                    End If
                Case SteelProcess.Spheroidizing
                    If carbon < 0.6 Then
                        notes.Add("Spheroidizing gives the largest benefit when the cementite fraction is high.")
                    End If
            End Select

            Select Case input.Prior
                Case PriorCondition.ColdWorked
                    notes.Add("Prior cold work raises stored energy; process annealing is the direct stress-relief route.")
                Case PriorCondition.Cast
                    notes.Add("Casting segregation may persist unless a homogenising anneal is used before the final treatment.")
                Case PriorCondition.Quenched
                    notes.Add("Prior quenched material contains martensite; temper it before any further austenitising treatment.")
            End Select

            If processTempC >= 769.0 Then
                notes.Add("Above A2 (769 °C) the ferromagnetic order is lost; austenite is also nonmagnetic.")
            End If
            If input.SectionThicknessMm > 50.0 Then
                notes.Add("For thick sections, use a longer soak and verify core hardenability; the ratings here are indicative.")
            End If

            notes.Add("Values are indicative for plain-carbon steel and should be confirmed against the specific grade and process data.")
            Return String.Join(" ", notes)
        End Function

        Public Shared Function GetPreset(preset As ApplicationPreset) As SteelPreset
            Select Case preset
                Case ApplicationPreset.Gears
                    Return New SteelPreset With {
                        .Name = "Gears",
                        .CarbonWtPct = 0.45,
                        .Process = SteelProcess.Hardening,
                        .Medium = CoolingMedium.Oil,
                        .TargetTemperatureC = 840.0,
                        .TemperingTemperatureC = 350.0,
                        .Prior = PriorCondition.HotRolled
                    }
                Case ApplicationPreset.CuttingTools
                    Return New SteelPreset With {
                        .Name = "Cutting tools",
                        .CarbonWtPct = 1.0,
                        .Process = SteelProcess.Hardening,
                        .Medium = CoolingMedium.Water,
                        .TargetTemperatureC = 830.0,
                        .TemperingTemperatureC = 180.0,
                        .Prior = PriorCondition.HotRolled
                    }
                Case ApplicationPreset.Shafts
                    Return New SteelPreset With {
                        .Name = "Shafts",
                        .CarbonWtPct = 0.4,
                        .Process = SteelProcess.Hardening,
                        .Medium = CoolingMedium.Oil,
                        .TargetTemperatureC = 850.0,
                        .TemperingTemperatureC = 500.0,
                        .Prior = PriorCondition.HotRolled
                    }
                Case ApplicationPreset.BoltsAndWires
                    Return New SteelPreset With {
                        .Name = "Bolts and wires",
                        .CarbonWtPct = 0.15,
                        .Process = SteelProcess.ProcessAnnealing,
                        .Medium = CoolingMedium.Furnace,
                        .TargetTemperatureC = 620.0,
                        .TemperingTemperatureC = 400.0,
                        .Prior = PriorCondition.ColdWorked
                    }
                Case Else
                    Return Nothing
            End Select
        End Function

        Private Shared Function AnnealedHardnessHb(carbon As Double) As Double
            Return Math.Min(285.0, 80.0 + 115.0 * carbon)
        End Function

        Private Shared Function NormalizedHardnessHb(carbon As Double) As Double
            Return Math.Min(320.0, 100.0 + 160.0 * carbon)
        End Function

        Private Shared Function AsQuenchedHrc(carbon As Double) As Double
            Dim value As Double = 26.0 + 42.0 * carbon + 8.0 * Math.Sqrt(Math.Max(0.0, carbon))
            Return Clamp(value, 18.0, 65.0)
        End Function

        Private Shared Function AnnealedUts(carbon As Double) As Double
            Return Math.Min(1050.0, 260.0 + 600.0 * carbon)
        End Function

        Private Shared Function BaseDuctility(carbon As Double) As Double
            If carbon < 0.15 Then Return 5.0
            If carbon < 0.25 Then Return 4.6
            If carbon < 0.4 Then Return 4.0
            If carbon < 0.6 Then Return 3.4
            If carbon < 0.8 Then Return 2.8
            If carbon <= 1.2 Then Return 2.2
            If carbon <= 2.0 Then Return 1.5
            Return 0.7
        End Function

        Private Shared Function BaseToughness(carbon As Double) As Double
            If carbon < 0.15 Then Return 5.0
            If carbon < 0.25 Then Return 4.4
            If carbon < 0.45 Then Return 3.6
            If carbon < 0.6 Then Return 3.0
            If carbon < 0.8 Then Return 2.4
            If carbon <= 1.2 Then Return 1.8
            If carbon <= 2.0 Then Return 1.1
            Return 0.5
        End Function

        Private Shared Function RatingWord(score As Double) As String
            If score >= 4.5 Then Return "High"
            If score >= 3.5 Then Return "Moderate–high"
            If score >= 2.5 Then Return "Moderate"
            If score >= 1.5 Then Return "Low"
            Return "Very low"
        End Function

        Private Shared Function DuctilityReason(process As SteelProcess) As String
            Select Case process
                Case SteelProcess.FullAnnealing
                    Return "coarse pearlite, low dislocation density"
                Case SteelProcess.ProcessAnnealing
                    Return "recrystallised, stress-relieved"
                Case SteelProcess.Spheroidizing
                    Return "soft ferrite matrix"
                Case SteelProcess.Normalizing
                    Return "fine pearlite"
                Case SteelProcess.Tempering
                    Return "tempered martensite"
                Case Else
                    Return "ferrite/pearlite balance"
            End Select
        End Function

        Private Shared Function ToughnessReason(process As SteelProcess) As String
            Select Case process
                Case SteelProcess.FullAnnealing
                    Return "coarse microstructure"
                Case SteelProcess.ProcessAnnealing
                    Return "stress relief"
                Case SteelProcess.Spheroidizing
                    Return "spheroidal carbides"
                Case SteelProcess.Normalizing
                    Return "finer grain"
                Case SteelProcess.Tempering
                    Return "tempering"
                Case Else
                    Return "microstructural condition"
            End Select
        End Function

        Private Shared Function RatingFromTensile(strengthMpa As Double) As String
            If strengthMpa < 500.0 Then Return "Low"
            If strengthMpa < 750.0 Then Return "Moderate"
            If strengthMpa < 1000.0 Then Return "High"
            Return "Very high"
        End Function

        Private Shared Function LevelFromHb(hb As Double) As String
            If hb < 150.0 Then Return "Low"
            If hb < 220.0 Then Return "Medium"
            If hb < 300.0 Then Return "High"
            Return "Very high"
        End Function

        Private Shared Function LevelFromHrc(hrc As Double) As String
            If hrc < 25.0 Then Return "Low"
            If hrc < 40.0 Then Return "Medium"
            If hrc < 50.0 Then Return "High"
            Return "Very high"
        End Function

        Private Shared Function FormatIntegerRange(low As Double, high As Double) As String
            Dim lo As Integer = CInt(Math.Round(Math.Max(0.0, low), MidpointRounding.AwayFromZero))
            Dim hi As Integer = CInt(Math.Round(Math.Max(lo, high), MidpointRounding.AwayFromZero))
            Return lo.ToString("0", CultureInfo.InvariantCulture) + "–" + hi.ToString("0", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatDecimalRange(low As Double, high As Double) As String
            Dim lo As Integer = CInt(Math.Round(Math.Max(0.0, low), MidpointRounding.AwayFromZero))
            Dim hi As Integer = CInt(Math.Round(Math.Max(lo, high), MidpointRounding.AwayFromZero))
            Return lo.ToString("0", CultureInfo.InvariantCulture) + "–" + hi.ToString("0", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function Clamp(value As Double, minimum As Double, maximum As Double) As Double
            If value < minimum Then Return minimum
            If value > maximum Then Return maximum
            Return value
        End Function
    End Class
End Namespace
