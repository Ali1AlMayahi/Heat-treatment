Imports System
Imports System.Collections.Generic
Imports System.Globalization

Namespace ThermalSteelStudio
    Public Enum TemperatureUnit
        Kelvin
        Celsius
    End Enum

    Public Enum CarnotDiagramMode
        PressureVolume
        TemperatureEntropy
    End Enum

    Public NotInheritable Class UnitConversions
        Private Sub New()
        End Sub

        Public Shared Function ToKelvin(value As Double, unit As TemperatureUnit) As Double
            If unit = TemperatureUnit.Celsius Then Return value + 273.15
            Return value
        End Function

        Public Shared Function FromKelvin(valueK As Double, unit As TemperatureUnit) As Double
            If unit = TemperatureUnit.Celsius Then Return valueK - 273.15
            Return valueK
        End Function

        Public Shared Function FormatTemperature(valueK As Double, unit As TemperatureUnit) As String
            Dim converted As Double = FromKelvin(valueK, unit)
            Dim suffix As String = If(unit = TemperatureUnit.Celsius, " °C", " K")
            Return converted.ToString("0.0", CultureInfo.InvariantCulture) + suffix
        End Function
    End Class

    Public Class CarnotInput
        Public Property HotReservoirK As Double = 800.0
        Public Property ColdReservoirK As Double = 300.0
        Public Property MinimumVolumeM3 As Double = 0.05
        Public Property ExpansionVolumeM3 As Double = 0.1
        Public Property InitialPressureKPa As Double = 229.6
        Public Property WorkingFluid As String = "Air"
        Public Property Gamma As Double = 1.4
        Public Property GasConstantKJkgK As Double = 0.287
        Public Property MassKg As Double = 0.05
        Public Property CyclesPerMinute As Double = 600.0
        Public Property DiagramMode As CarnotDiagramMode = CarnotDiagramMode.PressureVolume
    End Class

    Public Class CarnotState
        Public Property Index As Integer
        Public Property TemperatureK As Double
        Public Property PressureKPa As Double
        Public Property VolumeM3 As Double
        Public Property EntropyKJPerK As Double
    End Class

    Public Class CarnotResult
        Public Property IsValid As Boolean
        Public Property ValidationMessage As String = String.Empty
        Public Property Input As New CarnotInput()
        Public Property States As New List(Of CarnotState)()
        Public Property ThermalEfficiency As Double
        Public Property NetWorkKJ As Double
        Public Property HeatAddedKJ As Double
        Public Property HeatRejectedKJ As Double
        Public Property EntropyChangeKJPerK As Double
        Public Property CompressionRatio As Double
        Public Property MeanEffectivePressureKPa As Double
        Public Property PowerKW As Double
        Public Property RefrigeratorCOP As Double
        Public Property HeatPumpCOP As Double
        Public Property IsothermalExpansionRatio As Double
        Public Property IsentropicVolumeRatio As Double
        Public Property DisplacementVolumeM3 As Double

        Public Function State(index As Integer) As CarnotState
            For Each item As CarnotState In States
                If item.Index = index Then Return item
            Next
            Return Nothing
        End Function
    End Class

    Public NotInheritable Class CarnotEngine
        Private Sub New()
        End Sub

        Public Shared Function Calculate(input As CarnotInput) As CarnotResult
            Dim result As New CarnotResult()
            result.Input = input

            If input Is Nothing Then
                result.ValidationMessage = "No cycle input was supplied."
                Return result
            End If

            If Not IsFinite(input.HotReservoirK) OrElse Not IsFinite(input.ColdReservoirK) Then
                result.ValidationMessage = "Reservoir temperatures must be finite numbers."
                Return result
            End If
            If input.ColdReservoirK <= 0.0 OrElse input.HotReservoirK <= 0.0 Then
                result.ValidationMessage = "Both reservoir temperatures must be above absolute zero."
                Return result
            End If
            If input.HotReservoirK <= input.ColdReservoirK Then
                result.ValidationMessage = "T_H must be greater than T_C for a power cycle."
                Return result
            End If
            If Not IsFinite(input.MinimumVolumeM3) OrElse input.MinimumVolumeM3 <= 0.0 Then
                result.ValidationMessage = "Minimum volume V1 must be greater than zero."
                Return result
            End If
            If Not IsFinite(input.ExpansionVolumeM3) OrElse input.ExpansionVolumeM3 <= input.MinimumVolumeM3 Then
                result.ValidationMessage = "Expansion volume V2 must be greater than V1."
                Return result
            End If
            If Not IsFinite(input.Gamma) OrElse input.Gamma <= 1.000001 Then
                result.ValidationMessage = "Specific-heat ratio γ must be greater than 1.0."
                Return result
            End If
            If Not IsFinite(input.GasConstantKJkgK) OrElse input.GasConstantKJkgK <= 0.0 Then
                result.ValidationMessage = "Gas constant R must be greater than zero."
                Return result
            End If
            If Not IsFinite(input.MassKg) OrElse input.MassKg <= 0.0 Then
                result.ValidationMessage = "Working-fluid mass must be greater than zero."
                Return result
            End If
            If Not IsFinite(input.CyclesPerMinute) OrElse input.CyclesPerMinute <= 0.0 Then
                result.ValidationMessage = "Cycle rate must be greater than zero."
                Return result
            End If

            Try
                Dim th As Double = input.HotReservoirK
                Dim tc As Double = input.ColdReservoirK
                Dim v1 As Double = input.MinimumVolumeM3
                Dim v2 As Double = input.ExpansionVolumeM3
                Dim gamma As Double = input.Gamma
                Dim gasConstant As Double = input.GasConstantKJkgK
                Dim mass As Double = input.MassKg

                Dim temperatureRatio As Double = th / tc
                Dim exponent As Double = 1.0 / (gamma - 1.0)
                Dim isentropicVolumeRatio As Double = Math.Pow(temperatureRatio, exponent)

                If Not IsFinite(isentropicVolumeRatio) OrElse isentropicVolumeRatio > 1.0E9 Then
                    result.ValidationMessage = "The temperature ratio is too large for the selected γ; volumes overflow."
                    Return result
                End If

                Dim v3 As Double = v2 * isentropicVolumeRatio
                Dim v4 As Double = v1 * isentropicVolumeRatio

                Dim p1 As Double = mass * gasConstant * th / v1
                Dim p2 As Double = mass * gasConstant * th / v2
                Dim p3 As Double = mass * gasConstant * tc / v3
                Dim p4 As Double = mass * gasConstant * tc / v4

                If Not AllFinite({p1, p2, p3, p4, v3, v4}) Then
                    result.ValidationMessage = "Calculated state values are outside the numeric range."
                    Return result
                End If

                Dim qH As Double = mass * gasConstant * th * Math.Log(v2 / v1)
                Dim qC As Double = mass * gasConstant * tc * Math.Log(v3 / v4)
                Dim netWork As Double = qH - qC
                Dim entropyChange As Double = qH / th
                Dim efficiency As Double = 1.0 - tc / th
                Dim compressionRatio As Double = v3 / v1
                Dim displacement As Double = v3 - v1
                Dim mep As Double = If(displacement > 0.0, netWork / displacement, 0.0)
                Dim power As Double = netWork * input.CyclesPerMinute / 60.0
                Dim deltaT As Double = th - tc
                Dim copRefrigerator As Double = tc / deltaT
                Dim copHeatPump As Double = th / deltaT

                result.IsValid = True
                result.ValidationMessage = "Inputs valid. P₁V₁ = mRT₁ is enforced."
                result.ThermalEfficiency = efficiency
                result.NetWorkKJ = netWork
                result.HeatAddedKJ = qH
                result.HeatRejectedKJ = qC
                result.EntropyChangeKJPerK = entropyChange
                result.CompressionRatio = compressionRatio
                result.MeanEffectivePressureKPa = mep
                result.PowerKW = power
                result.RefrigeratorCOP = copRefrigerator
                result.HeatPumpCOP = copHeatPump
                result.IsothermalExpansionRatio = v2 / v1
                result.IsentropicVolumeRatio = isentropicVolumeRatio
                result.DisplacementVolumeM3 = displacement

                result.States.Add(New CarnotState With {
                    .Index = 1,
                    .TemperatureK = th,
                    .PressureKPa = p1,
                    .VolumeM3 = v1,
                    .EntropyKJPerK = 0.0
                })
                result.States.Add(New CarnotState With {
                    .Index = 2,
                    .TemperatureK = th,
                    .PressureKPa = p2,
                    .VolumeM3 = v2,
                    .EntropyKJPerK = entropyChange
                })
                result.States.Add(New CarnotState With {
                    .Index = 3,
                    .TemperatureK = tc,
                    .PressureKPa = p3,
                    .VolumeM3 = v3,
                    .EntropyKJPerK = entropyChange
                })
                result.States.Add(New CarnotState With {
                    .Index = 4,
                    .TemperatureK = tc,
                    .PressureKPa = p4,
                    .VolumeM3 = v4,
                    .EntropyKJPerK = 0.0
                })

                Return result
            Catch ex As OverflowException
                result.ValidationMessage = "A numeric overflow occurred; reduce the temperature ratio or adjust the inputs."
            Catch ex As Exception
                result.ValidationMessage = "The cycle could not be calculated: " + ex.Message
            End Try

            Return result
        End Function

        Private Shared Function IsFinite(value As Double) As Boolean
            Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
        End Function

        Private Shared Function AllFinite(values As Double()) As Boolean
            For Each value As Double In values
                If Not IsFinite(value) Then Return False
            Next
            Return True
        End Function
    End Class
End Namespace
