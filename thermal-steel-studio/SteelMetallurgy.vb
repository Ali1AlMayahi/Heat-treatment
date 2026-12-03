Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Text

Namespace ThermalSteelStudio
    Public Enum SteelProcess
        Equilibrium
        FullAnnealing
        ProcessAnnealing
        Spheroidizing
        Normalizing
        Hardening
        Tempering
        Nitriding
        Carburising
    End Enum

    Public Enum CoolingMedium
        Furnace
        StillAir
        Oil
        Water
        Brine
        MoltenSalt
        AmmoniaGas
    End Enum

    Public Enum PriorCondition
        ColdWorked
        HotRolled
        Cast
        Quenched
    End Enum

    Public Enum SteelDiagramMode
        PhaseDiagram
        TimeTemperatureCurve
    End Enum

    Public Enum ApplicationPreset
        Custom
        Gears
        CuttingTools
        Shafts
        BoltsAndWires
    End Enum

    Public Class SteelInput
        Public Property CarbonWtPct As Double = 0.45
        Public Property TargetTemperatureC As Double = 850.0
        Public Property Process As SteelProcess = SteelProcess.Normalizing
        Public Property Medium As CoolingMedium = CoolingMedium.StillAir
        Public Property HoldingMinutes As Double = 45.0
        Public Property TemperingTemperatureC As Double = 400.0
        Public Property SectionThicknessMm As Double = 25.0
        Public Property Prior As PriorCondition = PriorCondition.HotRolled
        Public Property Preset As ApplicationPreset = ApplicationPreset.Custom
        Public Property DiagramMode As SteelDiagramMode = SteelDiagramMode.PhaseDiagram
    End Class

    Public Class ProcessGuidance
        Public Property Title As String = String.Empty
        Public Property RangeMinC As Double? = Nothing
        Public Property RangeMaxC As Double? = Nothing
        Public Property RangeText As String = "—"
        Public Property Description As String = String.Empty
        Public Property ApplicabilityNote As String = String.Empty
        Public Property IsApplicable As Boolean = True
    End Class

    Public Class SteelPreset
        Public Property Name As String = String.Empty
        Public Property CarbonWtPct As Double
        Public Property Process As SteelProcess
        Public Property Medium As CoolingMedium
        Public Property TargetTemperatureC As Double
        Public Property TemperingTemperatureC As Double
        Public Property Prior As PriorCondition
    End Class

    Public Class SteelResult
        Public Property IsValid As Boolean
        Public Property ValidationMessage As String = String.Empty
        Public Property Input As New SteelInput()
        Public Property AlloyCategory As String = "—"
        Public Property AlloySubtype As String = String.Empty
        Public Property AisiGrade As String = "—"
        Public Property A1C As Double = 723.0
        Public Property UpperCriticalC As Double? = Nothing
        Public Property UpperCriticalLabel As String = "A3"
        Public Property CriticalTemperatures As String = "—"
        Public Property RecommendedRange As String = "—"
        Public Property RecommendedRangeMinC As Double? = Nothing
        Public Property RecommendedRangeMaxC As Double? = Nothing
        Public Property RecommendedMedium As String = "—"
        Public Property ProcessTitle As String = "—"
        Public Property ProcessDescription As String = String.Empty
        Public Property IsProcessApplicable As Boolean = True
        Public Property ProcessApplicabilityNote As String = String.Empty
        Public Property ProcessTemperatureC As Double = 850.0
        Public Property EquilibriumPhases As String = "—"
        Public Property Microstructure As String = "—"
        Public Property HardnessLevel As String = "—"
        Public Property HardnessEstimate As String = "—"
        Public Property DuctilityRating As String = "—"
        Public Property ToughnessRating As String = "—"
        Public Property TensileRating As String = "—"
        Public Property MachinabilityRating As String = "—"
        Public Property StressRisk As String = "—"
        Public Property MagneticState As String = "—"
        Public Property Applications As String = String.Empty
        Public Property Notes As String = String.Empty
        Public Property IsTargetInRecommendedRange As Boolean? = Nothing
        Public Property HardenabilityAssessment As String = String.Empty
        Public Property CoolingSeverity As Integer = 0
    End Class

    Partial Public NotInheritable Class SteelMetallurgy
        Private Sub New()
        End Sub

        Public Shared Function Calculate(input As SteelInput) As SteelResult
            Dim result As New SteelResult()
            result.Input = input

            If input Is Nothing Then
                result.ValidationMessage = "No steel input was supplied."
                Return result
            End If

            If Not IsFinite(input.CarbonWtPct) OrElse input.CarbonWtPct < 0.01 OrElse input.CarbonWtPct > 6.67 Then
                result.ValidationMessage = "Carbon content must be between 0.01 and 6.67 wt%."
                Return result
            End If
            If Not IsFinite(input.TargetTemperatureC) OrElse input.TargetTemperatureC < 20.0 OrElse input.TargetTemperatureC > 1600.0 Then
                result.ValidationMessage = "Target temperature must be between 20 and 1600 °C."
                Return result
            End If
            If Not IsFinite(input.HoldingMinutes) OrElse input.HoldingMinutes <= 0.0 Then
                result.ValidationMessage = "Holding time must be greater than zero."
                Return result
            End If
            If Not IsFinite(input.TemperingTemperatureC) OrElse input.TemperingTemperatureC < 20.0 OrElse input.TemperingTemperatureC > 700.0 Then
                result.ValidationMessage = "Tempering temperature must be between 20 and 700 °C."
                Return result
            End If
            If Not IsFinite(input.SectionThicknessMm) OrElse input.SectionThicknessMm <= 0.0 Then
                result.ValidationMessage = "Section thickness must be greater than zero."
                Return result
            End If

            Try
                Dim carbon As Double = input.CarbonWtPct
                result.IsValid = True
                result.ValidationMessage = "Inputs valid."
                result.AlloyCategory = ClassifyAlloy(carbon, result.AlloySubtype)
                result.AisiGrade = ApproximateGrade(carbon)
                result.A1C = 723.0
                result.UpperCriticalC = UpperCriticalTemperature(carbon)
                result.UpperCriticalLabel = UpperCriticalLabel(carbon)
                result.CriticalTemperatures = FormatCriticalTemperatures(carbon, result.UpperCriticalC, result.UpperCriticalLabel)

                Dim guidance As ProcessGuidance = GetProcessGuidance(carbon, input.Process, input.TemperingTemperatureC)
                result.ProcessTitle = guidance.Title
                result.ProcessDescription = guidance.Description
                result.IsProcessApplicable = guidance.IsApplicable
                result.ProcessApplicabilityNote = guidance.ApplicabilityNote
                result.ProcessTemperatureC = ProcessTemperature(input)
                result.RecommendedRange = guidance.RangeText
                result.RecommendedRangeMinC = guidance.RangeMinC
                result.RecommendedRangeMaxC = guidance.RangeMaxC
                result.RecommendedMedium = RecommendedMediumFor(input.Process)

                If guidance.RangeMinC.HasValue AndAlso guidance.RangeMaxC.HasValue Then
                    result.IsTargetInRecommendedRange = (result.ProcessTemperatureC >= guidance.RangeMinC.Value - 0.5 AndAlso
                                                        result.ProcessTemperatureC <= guidance.RangeMaxC.Value + 0.5)
                End If

                result.CoolingSeverity = MediumSeverity(input.Medium)
                result.HardenabilityAssessment = AssessHardenability(carbon, input.SectionThicknessMm, input.Medium)
                result.EquilibriumPhases = EquilibriumPhasesAt(carbon, result.ProcessTemperatureC)
                result.Microstructure = ResultingMicrostructure(carbon, input, result.HardenabilityAssessment)
                Dim hardness As HardnessEstimate = EstimateHardness(carbon, input, result.HardenabilityAssessment)
                result.HardnessLevel = hardness.Level
                result.HardnessEstimate = hardness.Detail
                result.DuctilityRating = EstimateDuctility(carbon, input, result.HardenabilityAssessment)
                result.ToughnessRating = EstimateToughness(carbon, input, result.HardenabilityAssessment)
                result.TensileRating = EstimateTensileStrength(carbon, input, result.HardenabilityAssessment)
                result.MachinabilityRating = EstimateMachinability(carbon, input)
                result.StressRisk = EstimateStressRisk(carbon, input, result.HardenabilityAssessment)
                result.MagneticState = If(result.ProcessTemperatureC < 769.0,
                                           "Ferromagnetic (below A2 = 769 °C)",
                                           "Paramagnetic / nonmagnetic (above A2 = 769 °C)")
                result.Applications = BuildApplications(carbon, input)
                result.Notes = BuildNotes(carbon, input, guidance, result.HardenabilityAssessment)

                Return result
            Catch ex As Exception
                result.IsValid = False
                result.ValidationMessage = "The metallurgical assessment could not be calculated: " + ex.Message
            End Try

            Return result
        End Function

        Public Shared Function ClassifyAlloy(carbon As Double, ByRef subtype As String) As String
            subtype = String.Empty
            If carbon < 0.008 Then
                subtype = "Ferrite"
                Return "Commercially pure iron"
            ElseIf carbon < 0.15 Then
                subtype = "Hypoeutectoid"
                Return "Dead-mild steel"
            ElseIf carbon < 0.25 Then
                subtype = "Hypoeutectoid"
                Return "Low-carbon / mild steel"
            ElseIf carbon < 0.6 Then
                subtype = "Hypoeutectoid"
                Return "Medium-carbon steel"
            ElseIf carbon <= 2.0 Then
                If carbon < 0.76 Then
                    subtype = "Hypoeutectoid"
                ElseIf carbon <= 0.83 Then
                    subtype = "Eutectoid"
                Else
                    subtype = "Hypereutectoid"
                End If
                Return "High-carbon steel"
            Else
                If carbon < 4.3 Then
                    subtype = "Hypoeutectic cast iron"
                ElseIf Math.Abs(carbon - 4.3) < 0.001 Then
                    subtype = "Eutectic cast iron"
                Else
                    subtype = "Hypereutectic cast iron"
                End If
                Return "Cast iron"
            End If
        End Function

        Public Shared Function ApproximateGrade(carbon As Double) As String
            If carbon < 0.008 Then Return "No AISI/SAE grade (pure iron)"
            If carbon > 2.0 Then Return "No AISI/SAE 10xx grade (cast iron)"
            If carbon < 0.08 Then Return "No standard 10xx grade"
            If carbon > 0.98 Then Return "No common 10xx grade; near 1095"
            Dim points As Integer = CInt(Math.Round(carbon * 100.0, MidpointRounding.AwayFromZero))
            If points < 8 Then points = 8
            If points > 98 Then points = 98
            Return "10" + points.ToString("00", CultureInfo.InvariantCulture) + " (approx.)"
        End Function

        Public Shared Function UpperCriticalTemperature(carbon As Double) As Double?
            If carbon > 2.0 Then Return Nothing
            If carbon < 0.8 Then
                Dim a3 As Double = 911.0 - 235.0 * carbon
                Return Math.Max(723.0, a3)
            ElseIf carbon > 0.8 Then
                Dim acm As Double = 723.0 + (carbon - 0.8) * (1147.0 - 723.0) / (2.0 - 0.8)
                Return Math.Min(1147.0, acm)
            Else
                Return 723.0
            End If
        End Function

        Public Shared Function UpperCriticalLabel(carbon As Double) As String
            If carbon > 2.0 Then Return "n/a"
            If carbon < 0.8 Then Return "A3"
            If carbon > 0.8 Then Return "Acm"
            Return "A3/A1"
        End Function

        ''' <summary>
        ''' Temperature at which the selected treatment is actually assessed.
        ''' Tempering is evaluated at the tempering temperature; all other processes
        ''' are evaluated at the target austenitising / treatment temperature.
        ''' </summary>
        Public Shared Function ProcessTemperature(input As SteelInput) As Double
            If input Is Nothing Then Return 0.0
            If input.Process = SteelProcess.Tempering Then Return input.TemperingTemperatureC
            Return input.TargetTemperatureC
        End Function

        Private Shared Function FormatCriticalTemperatures(carbon As Double, upper As Double?, label As String) As String
            If carbon > 2.0 Then
                Return "A1 = 723 °C; A3/Acm = n/a (cast iron); eutectic = 1147 °C"
            End If
            Dim upperText As String = If(upper.HasValue, upper.Value.ToString("0", CultureInfo.InvariantCulture) + " °C", "n/a")
            Return "A1 = 723 °C; " + label + " = " + upperText + "; A2 = 769 °C"
        End Function

        Public Shared Function GetProcessGuidance(carbon As Double, process As SteelProcess,
                                                  temperingTemperatureC As Double) As ProcessGuidance
            Dim guidance As New ProcessGuidance()
            Dim upper As Double? = UpperCriticalTemperature(carbon)
            Dim upperValue As Double = If(upper.HasValue, upper.Value, 1147.0)
            Dim isSteel As Boolean = carbon <= 2.0

            Select Case process
                Case SteelProcess.Equilibrium
                    guidance.Title = "Equilibrium / no treatment"
                    guidance.RangeText = "No austenitising hold"
                    guidance.Description = "Hold at the target temperature to examine the equilibrium Fe–Fe3C phases; no thermal treatment is applied."
                Case SteelProcess.FullAnnealing
                    guidance.Title = "Full annealing"
                    If Not isSteel Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Full-annealing rules in this tool apply to steels (≤ 2.0 wt% C)."
                        guidance.Description = "Heat above the upper critical temperature, soak, then cool slowly in the furnace."
                        guidance.RangeText = "n/a (cast iron)"
                    Else
                        Dim low As Double
                        Dim high As Double
                        If carbon < 0.8 Then
                            low = upperValue + 30.0
                            high = upperValue + 50.0
                            guidance.Description = "Heat 30–50 °C above A3, soak, then cool slowly in the furnace. The result is coarse pearlite with the lowest hardness and highest ductility."
                        Else
                            low = 723.0 + 30.0
                            high = 723.0 + 50.0
                            guidance.Description = "Heat 30–50 °C above A1, soak, then cool slowly in the furnace. Avoid excessive Acm heating so the cementite network is not coarsened."
                        End If
                        guidance.RangeMinC = low
                        guidance.RangeMaxC = high
                        guidance.RangeText = FormatRange(low, high)
                    End If
                Case SteelProcess.ProcessAnnealing
                    guidance.Title = "Process annealing"
                    Dim low As Double = 723.0 - 170.0
                    Dim high As Double = 723.0 - 80.0
                    guidance.RangeMinC = low
                    guidance.RangeMaxC = high
                    guidance.RangeText = FormatRange(low, high)
                    guidance.Description = "Heat 80–170 °C below A1, soak, and cool. This recrystallises cold-worked low-carbon steel and relieves internal stress without full austenitisation."
                    If carbon >= 0.25 Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Process annealing is intended for cold-worked steel below 0.25 wt% C."
                    End If
                Case SteelProcess.Spheroidizing
                    guidance.Title = "Spheroidizing"
                    Dim low As Double = 723.0 - 30.0
                    Dim high As Double = 723.0 - 10.0
                    guidance.RangeMinC = low
                    guidance.RangeMaxC = high
                    guidance.RangeText = FormatRange(low, high)
                    guidance.Description = "Hold for several hours just below A1, then cool slowly. Cementite spheroids form in a soft ferrite matrix, improving machinability and cold formability."
                    If carbon < 0.6 Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Spheroidizing is most useful for high-carbon steels (≥ 0.60 wt% C) with a substantial Fe3C fraction."
                    End If
                    If carbon > 2.0 Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "In cast iron the carbon is largely present as graphite or massive cementite; the steel spheroidizing rule does not apply."
                    End If
                Case SteelProcess.Normalizing
                    guidance.Title = "Normalizing"
                    If Not isSteel Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Normalizing rules here apply to steels (≤ 2.0 wt% C)."
                        guidance.Description = "Austenitise, soak, then cool in still air to obtain a finer, more uniform pearlitic structure."
                        guidance.RangeText = "n/a (cast iron)"
                    Else
                        Dim low As Double = upperValue + 30.0
                        Dim high As Double = upperValue + 55.0
                        guidance.RangeMinC = low
                        guidance.RangeMaxC = high
                        guidance.RangeText = FormatRange(low, high)
                        guidance.Description = "Heat 30–55 °C above A3 or Acm, soak, then cool in still air. The result is fine pearlite with higher strength and hardness than full annealing."
                    End If
                Case SteelProcess.Hardening
                    guidance.Title = "Hardening"
                    If Not isSteel Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Hardening rules here apply to steels (≤ 2.0 wt% C)."
                        guidance.Description = "Austenitise, soak, then quench rapidly to form martensite."
                        guidance.RangeText = "n/a (cast iron)"
                    Else
                        Dim low As Double = upperValue + 30.0
                        Dim high As Double = upperValue + 40.0
                        guidance.RangeMinC = low
                        guidance.RangeMaxC = high
                        guidance.RangeText = FormatRange(low, high)
                        guidance.Description = "Heat 30–40 °C above the upper critical temperature, soak, then quench. Martensite is hard and brittle and should be tempered immediately."
                        If carbon > 1.2 Then
                            guidance.ApplicabilityNote = "Above ~1.2 wt% C, commercial practice often austenitises just above A1 to limit retained austenite and grain growth; the stated rule uses Acm +30–40 °C."
                        End If
                    End If
                Case SteelProcess.Tempering
                    guidance.Title = "Tempering"
                    If Not isSteel Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Tempering rules in this tool are for hardened plain-carbon steels."
                        guidance.Description = "Tempering is a post-quench steel treatment; cast iron is assessed here as an equilibrium structure."
                        guidance.RangeText = "n/a (cast iron)"
                    ElseIf temperingTemperatureC < 100.0 OrElse temperingTemperatureC > 700.0 Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Tempering is normally performed between 100 and 700 °C, below A1."
                        guidance.Description = "Hold below A1 at a temperature between 100 and 700 °C to relieve quench stress and tune hardness."
                        guidance.RangeText = "n/a (use 100–700 °C)"
                    ElseIf temperingTemperatureC < 200.0 Then
                        guidance.RangeMinC = 100.0
                        guidance.RangeMaxC = 200.0
                        guidance.RangeText = FormatRange(100.0, 200.0)
                        guidance.Description = "Low-temperature temper: relieves some stress while retaining high hardness and wear resistance."
                    ElseIf temperingTemperatureC < 500.0 Then
                        guidance.RangeMinC = 200.0
                        guidance.RangeMaxC = 500.0
                        guidance.RangeText = FormatRange(200.0, 500.0)
                        guidance.Description = "Medium-temperature temper: reduces brittleness and stress while preserving useful strength and hardness."
                    Else
                        guidance.RangeMinC = 500.0
                        guidance.RangeMaxC = 700.0
                        guidance.RangeText = FormatRange(500.0, 700.0)
                        guidance.Description = "High-temperature temper: maximises toughness and dimensional stability at the expense of hardness."
                    End If
                Case SteelProcess.Nitriding
                    guidance.Title = "Nitriding"
                    guidance.RangeMinC = 450.0
                    guidance.RangeMaxC = 510.0
                    guidance.RangeText = FormatRange(450.0, 510.0)
                    guidance.Description = "Heat in an ammonia-bearing atmosphere at 450–510 °C. Nitrogen forms a hard iron-nitride case without a quench."
                    guidance.ApplicabilityNote = "Plain-carbon steel responds less strongly than nitriding steels such as 4140; the case is thin and should not be ground away."
                Case SteelProcess.Carburising
                    guidance.Title = "Carburising / case hardening"
                    guidance.RangeMinC = 900.0
                    guidance.RangeMaxC = 950.0
                    guidance.RangeText = FormatRange(900.0, 950.0)
                    guidance.Description = "Hold in a carbon-rich atmosphere at 900–950 °C, then quench and temper. A high-carbon case forms over a low-carbon, tough core."
                    If carbon > 0.25 Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Carburising is normally applied to low-carbon core steels (≤ 0.25 wt% C)."
                    End If
                    If Not isSteel Then
                        guidance.IsApplicable = False
                        guidance.ApplicabilityNote = "Carburising applies to low-carbon steel, not cast iron."
                    End If
            End Select

            Return guidance
        End Function

        Public Shared Function RecommendedMediumFor(process As SteelProcess) As String
            Select Case process
                Case SteelProcess.FullAnnealing, SteelProcess.ProcessAnnealing, SteelProcess.Spheroidizing
                    Return "Furnace"
                Case SteelProcess.Normalizing
                    Return "Still air"
                Case SteelProcess.Hardening
                    Return "Water or oil, depending on hardenability"
                Case SteelProcess.Tempering
                    Return "Still air"
                Case SteelProcess.Nitriding
                    Return "Ammonia gas"
                Case SteelProcess.Carburising
                    Return "Oil (after the carbon-rich soak)"
                Case SteelProcess.Equilibrium
                    Return "None (no treatment)"
                Case Else
                    Return "—"
            End Select
        End Function

        Private Shared Function FormatRange(low As Double, high As Double) As String
            Return low.ToString("0", CultureInfo.InvariantCulture) + "–" +
                   high.ToString("0", CultureInfo.InvariantCulture) + " °C"
        End Function

        Public Shared Function MediumSeverity(medium As CoolingMedium) As Integer
            Select Case medium
                Case CoolingMedium.Furnace
                    Return 0
                Case CoolingMedium.StillAir
                    Return 1
                Case CoolingMedium.Oil
                    Return 2
                Case CoolingMedium.MoltenSalt
                    Return 3
                Case CoolingMedium.Water
                    Return 4
                Case CoolingMedium.Brine
                    Return 5
                Case CoolingMedium.AmmoniaGas
                    Return 0
                Case Else
                    Return 0
            End Select
        End Function

        Private Shared Function AssessHardenability(carbon As Double, thicknessMm As Double, medium As CoolingMedium) As String
            If carbon > 2.0 Then Return "Not applicable to cast iron."
            If carbon < 0.15 Then Return "Low-carbon steel has limited martensite hardness even with a severe quench."
            Dim severity As Integer = MediumSeverity(medium)
            If medium = CoolingMedium.AmmoniaGas Then Return "Ammonia gas is a nitriding atmosphere, not a hardening quench."
            Dim required As Double = 1.0 + thicknessMm / 12.0 - (carbon - 0.25) * 2.0
            If severity <= 0 Then Return "Furnace cooling cannot produce martensite."
            If severity + 1.0 < required Then Return "Cooling is too slow to harden beyond a shallow surface layer."
            If severity < required Then Return "Surface martensite is likely, but the core will not through-harden."
            Return "Selected medium is severe enough for through-hardening at this section size."
        End Function

        Private Shared Function IsThroughHardenable(carbon As Double, thicknessMm As Double, medium As CoolingMedium) As Boolean
            If carbon > 2.0 Then Return False
            Dim severity As Integer = MediumSeverity(medium)
            If severity <= 0 Then Return False
            Dim required As Double = 1.0 + thicknessMm / 12.0 - (carbon - 0.25) * 2.0
            Return severity >= required
        End Function

        Private Shared Function HasSurfaceMartensite(carbon As Double, thicknessMm As Double, medium As CoolingMedium) As Boolean
            If carbon > 2.0 Then Return False
            Dim severity As Integer = MediumSeverity(medium)
            If severity <= 0 Then Return False
            Dim required As Double = 1.0 + thicknessMm / 12.0 - (carbon - 0.25) * 2.0
            Return severity >= 2 AndAlso severity + 1.0 >= required
        End Function

        Private Shared Function IsFinite(value As Double) As Boolean
            Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
        End Function
    End Class
End Namespace
