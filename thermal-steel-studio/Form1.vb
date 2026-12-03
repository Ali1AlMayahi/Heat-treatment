Imports System
Imports System.Drawing
Imports System.Globalization
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Partial Class Form1
        Private _carnotReady As Boolean
        Private _steelReady As Boolean
        Private _suppressCarnotEvents As Boolean
        Private _suppressSteelEvents As Boolean
        Private _temperatureUnit As TemperatureUnit = TemperatureUnit.Kelvin
        Private _pressureDrives As Boolean = False
        Private _carnotCursor As Point = Point.Empty
        Private _carnotResult As CarnotResult
        Private _steelResult As SteelResult

        Private Const DwmUseImmersiveDarkMode As Integer = 20
        Private Const DwmUseImmersiveDarkModeLegacy As Integer = 19

        <DllImport("dwmapi.dll", PreserveSig:=True)>
        Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, dwAttribute As Integer,
                                                      ByRef pvAttribute As Integer,
                                                      cbAttribute As Integer) As Integer
        End Function

        Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            KeyPreview = True
            Try
                ApplyDarkTitleBar()
            Catch
                ' The title bar stays in the system theme if DWM is unavailable.
            End Try

            _suppressCarnotEvents = True
            _suppressSteelEvents = True
            Try
                ApplyCarnotDefaults()
                ApplySteelDefaults()
            Finally
                _suppressCarnotEvents = False
                _suppressSteelEvents = False
            End Try

            _carnotReady = True
            _steelReady = True
            UpdateStatusContext()
            CalculateCarnot(True)
            CalculateSteel(True)
        End Sub

        Private Sub ApplyDarkTitleBar()
            If Not OperatingSystem.IsWindows() Then Return
            Dim darkMode As Integer = 1
            ' Attribute 20 is used by current Windows 10/11 builds; 19 covers older builds.
            DwmSetWindowAttribute(Handle, DwmUseImmersiveDarkMode, darkMode, 4)
            DwmSetWindowAttribute(Handle, DwmUseImmersiveDarkModeLegacy, darkMode, 4)
        End Sub

        ' -----------------------------------------------------------------
        ' Defaults and resets
        ' -----------------------------------------------------------------
        Private Sub ApplyCarnotDefaults()
            _temperatureUnit = TemperatureUnit.Kelvin
            ConfigureTemperatureControls(_temperatureUnit)
            cboTemperatureUnit.SelectedIndex = 0
            SetNumericValue(nudHotTemperature, 800.0)
            SetNumericValue(nudColdTemperature, 300.0)
            SetNumericValue(nudVolume1, 0.05)
            SetNumericValue(nudVolume2, 0.1)
            SetNumericValue(nudPressure1, 229.6)
            SetNumericValue(nudGamma, 1.4)
            SetNumericValue(nudGasConstant, 0.287)
            SetNumericValue(nudMass, 0.05)
            SetNumericValue(nudCycleRate, 600.0)
            cboGasType.SelectedIndex = 0
            cboCarnotDiagram.SelectedIndex = 0
            _pressureDrives = False
            UpdateTemperatureCaptions()
        End Sub

        Private Sub ApplySteelDefaults()
            SetNumericValue(nudCarbon, 0.45)
            SetNumericValue(nudTargetTemp, 850.0)
            SetNumericValue(nudHold, 45.0)
            SetNumericValue(nudTemper, 400.0)
            SetNumericValue(nudThickness, 25.0)
            cboProcess.SelectedIndex = 4
            cboMedium.SelectedIndex = 1
            cboPrior.SelectedIndex = 1
            cboPreset.SelectedIndex = 0
            cboSteelDiagram.SelectedIndex = 0
            UpdateTemperingState()
        End Sub

        Private Sub ResetCarnotInputs()
            _suppressCarnotEvents = True
            Try
                ApplyCarnotDefaults()
            Finally
                _suppressCarnotEvents = False
            End Try
            CalculateCarnot(True)
        End Sub

        Private Sub ResetSteelInputs()
            _suppressSteelEvents = True
            Try
                ApplySteelDefaults()
            Finally
                _suppressSteelEvents = False
            End Try
            CalculateSteel(True)
        End Sub

        Private Sub btnResetCarnot_Click(sender As Object, e As EventArgs) Handles btnResetCarnot.Click
            ResetCarnotInputs()
        End Sub

        Private Sub btnResetSteel_Click(sender As Object, e As EventArgs) Handles btnResetSteel.Click
            ResetSteelInputs()
        End Sub

        Private Sub btnCalculateCarnot_Click(sender As Object, e As EventArgs) Handles btnCalculateCarnot.Click
            CalculateCarnot(True)
        End Sub

        Private Sub btnCalculateSteel_Click(sender As Object, e As EventArgs) Handles btnCalculateSteel.Click
            CalculateSteel(True)
        End Sub

        Private Sub btnRecalculateAll_Click(sender As Object, e As EventArgs) Handles btnRecalculateAll.Click
            CalculateCarnot(True)
            CalculateSteel(True)
        End Sub

        ' -----------------------------------------------------------------
        ' Carnot input events
        ' -----------------------------------------------------------------
        Private Sub CarnotInputChanged(sender As Object, e As EventArgs) Handles nudHotTemperature.ValueChanged,
                nudColdTemperature.ValueChanged,
                nudVolume1.ValueChanged,
                nudVolume2.ValueChanged,
                nudPressure1.ValueChanged,
                nudGamma.ValueChanged,
                nudGasConstant.ValueChanged,
                nudMass.ValueChanged,
                nudCycleRate.ValueChanged

            If Not _carnotReady OrElse _suppressCarnotEvents Then Return

            If sender Is nudPressure1 Then
                _pressureDrives = True
                UpdateMassFromPressure()
            ElseIf sender Is nudMass Then
                _pressureDrives = False
                UpdatePressureFromMass()
            ElseIf sender Is nudHotTemperature OrElse sender Is nudVolume1 OrElse sender Is nudGasConstant Then
                SyncLinkedState()
            End If

            If sender Is nudGamma OrElse sender Is nudGasConstant Then MarkGasCustom()
            CalculateCarnot(False)
        End Sub

        Private Sub cboGasType_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboGasType.SelectedIndexChanged
            If Not _carnotReady OrElse _suppressCarnotEvents Then Return
            Dim gasName As String = SelectedGasName()
            If gasName <> "Custom" Then
                ApplyGasProperties(gasName)
                SyncLinkedState()
            End If
            CalculateCarnot(False)
        End Sub

        Private Sub cboTemperatureUnit_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboTemperatureUnit.SelectedIndexChanged
            If Not _carnotReady OrElse _suppressCarnotEvents Then Return
            Dim newUnit As TemperatureUnit = If(cboTemperatureUnit.SelectedIndex = 1,
                                                TemperatureUnit.Celsius, TemperatureUnit.Kelvin)
            If newUnit = _temperatureUnit Then Return

            Dim hotKelvin As Double = UnitConversions.ToKelvin(CDbl(nudHotTemperature.Value), _temperatureUnit)
            Dim coldKelvin As Double = UnitConversions.ToKelvin(CDbl(nudColdTemperature.Value), _temperatureUnit)

            _suppressCarnotEvents = True
            Try
                _temperatureUnit = newUnit
                ConfigureTemperatureControls(newUnit)
                SetNumericValue(nudHotTemperature, UnitConversions.FromKelvin(hotKelvin, newUnit))
                SetNumericValue(nudColdTemperature, UnitConversions.FromKelvin(coldKelvin, newUnit))
                UpdateTemperatureCaptions()
            Finally
                _suppressCarnotEvents = False
            End Try

            CalculateCarnot(False)
        End Sub

        Private Sub cboCarnotDiagram_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboCarnotDiagram.SelectedIndexChanged
            If Not _carnotReady OrElse _suppressCarnotEvents Then Return
            CalculateCarnot(False)
        End Sub

        Private Sub ConfigureTemperatureControls(unit As TemperatureUnit)
            If unit = TemperatureUnit.Kelvin Then
                nudHotTemperature.DecimalPlaces = 1
                nudHotTemperature.Increment = 5D
                nudHotTemperature.Minimum = 1D
                nudHotTemperature.Maximum = 5000D
                nudColdTemperature.DecimalPlaces = 1
                nudColdTemperature.Increment = 5D
                nudColdTemperature.Minimum = 1D
                nudColdTemperature.Maximum = 5000D
            Else
                nudHotTemperature.DecimalPlaces = 2
                nudHotTemperature.Increment = 5D
                nudHotTemperature.Minimum = -272.15D
                nudHotTemperature.Maximum = 4726.85D
                nudColdTemperature.DecimalPlaces = 2
                nudColdTemperature.Increment = 5D
                nudColdTemperature.Minimum = -272.15D
                nudColdTemperature.Maximum = 4726.85D
            End If
        End Sub

        Private Sub UpdateTemperatureCaptions()
            If _temperatureUnit = TemperatureUnit.Kelvin Then
                lblHotTempCaption.Text = "High reservoir T_H [K]"
                lblColdTempCaption.Text = "Low reservoir T_C [K]"
            Else
                lblHotTempCaption.Text = "High reservoir T_H [°C]"
                lblColdTempCaption.Text = "Low reservoir T_C [°C]"
            End If
        End Sub

        Private Function SelectedGasName() As String
            If cboGasType.SelectedItem Is Nothing Then Return "Custom"
            Return cboGasType.SelectedItem.ToString()
        End Function

        Private Sub ApplyGasProperties(gasName As String)
            Dim gamma As Double
            Dim gasConstant As Double
            Select Case gasName
                Case "Air"
                    gamma = 1.4
                    gasConstant = 0.287
                Case "Helium"
                    gamma = 1.667
                    gasConstant = 2.0769
                Case "Nitrogen"
                    gamma = 1.4
                    gasConstant = 0.2968
                Case "Argon"
                    gamma = 1.667
                    gasConstant = 0.2081
                Case Else
                    Return
            End Select

            _suppressCarnotEvents = True
            Try
                SetNumericValue(nudGamma, gamma)
                SetNumericValue(nudGasConstant, gasConstant)
            Finally
                _suppressCarnotEvents = False
            End Try
        End Sub

        Private Sub MarkGasCustom()
            If cboGasType.SelectedIndex = 4 Then Return
            _suppressCarnotEvents = True
            Try
                cboGasType.SelectedIndex = 4
            Finally
                _suppressCarnotEvents = False
            End Try
        End Sub

        Private Sub SyncLinkedState()
            If _pressureDrives Then
                UpdateMassFromPressure()
            Else
                UpdatePressureFromMass()
            End If
        End Sub

        Private Sub UpdateMassFromPressure()
            Try
                Dim hotKelvin As Double = UnitConversions.ToKelvin(CDbl(nudHotTemperature.Value), _temperatureUnit)
                Dim volume1 As Double = CDbl(nudVolume1.Value)
                Dim gasConstant As Double = CDbl(nudGasConstant.Value)
                Dim pressure As Double = CDbl(nudPressure1.Value)
                If hotKelvin <= 0.0 OrElse volume1 <= 0.0 OrElse gasConstant <= 0.0 OrElse pressure <= 0.0 Then Return
                Dim mass As Double = pressure * volume1 / (gasConstant * hotKelvin)
                If Double.IsNaN(mass) OrElse Double.IsInfinity(mass) OrElse mass <= 0.0 Then Return
                _suppressCarnotEvents = True
                Try
                    SetNumericValue(nudMass, mass)
                Finally
                    _suppressCarnotEvents = False
                End Try
            Catch
                ' A validation message will be produced by the cycle calculation.
            End Try
        End Sub

        Private Sub UpdatePressureFromMass()
            Try
                Dim hotKelvin As Double = UnitConversions.ToKelvin(CDbl(nudHotTemperature.Value), _temperatureUnit)
                Dim volume1 As Double = CDbl(nudVolume1.Value)
                Dim gasConstant As Double = CDbl(nudGasConstant.Value)
                Dim mass As Double = CDbl(nudMass.Value)
                If hotKelvin <= 0.0 OrElse volume1 <= 0.0 OrElse gasConstant <= 0.0 OrElse mass <= 0.0 Then Return
                Dim pressure As Double = mass * gasConstant * hotKelvin / volume1
                If Double.IsNaN(pressure) OrElse Double.IsInfinity(pressure) OrElse pressure <= 0.0 Then Return
                _suppressCarnotEvents = True
                Try
                    SetNumericValue(nudPressure1, pressure)
                Finally
                    _suppressCarnotEvents = False
                End Try
            Catch
                ' A validation message will be produced by the cycle calculation.
            End Try
        End Sub

        ' -----------------------------------------------------------------
        ' Steel input events
        ' -----------------------------------------------------------------
        Private Sub SteelInputChanged(sender As Object, e As EventArgs) Handles nudCarbon.ValueChanged,
                nudTargetTemp.ValueChanged,
                cboProcess.SelectedIndexChanged,
                cboMedium.SelectedIndexChanged,
                nudHold.ValueChanged,
                nudTemper.ValueChanged,
                nudThickness.ValueChanged,
                cboPrior.SelectedIndexChanged

            If Not _steelReady OrElse _suppressSteelEvents Then Return
            If sender Is cboProcess Then UpdateTemperingState()
            MarkPresetCustom()
            CalculateSteel(False)
        End Sub

        Private Sub cboPreset_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPreset.SelectedIndexChanged
            If Not _steelReady OrElse _suppressSteelEvents Then Return
            Dim preset As ApplicationPreset = PresetFromIndex(cboPreset.SelectedIndex)
            If preset = ApplicationPreset.Custom Then
                CalculateSteel(False)
                Return
            End If
            ApplySteelPreset(preset)
        End Sub

        Private Sub cboSteelDiagram_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSteelDiagram.SelectedIndexChanged
            If Not _steelReady OrElse _suppressSteelEvents Then Return
            CalculateSteel(False)
        End Sub

        Private Sub ApplySteelPreset(preset As ApplicationPreset)
            Dim data As SteelPreset = SteelMetallurgy.GetPreset(preset)
            If data Is Nothing Then Return

            _suppressSteelEvents = True
            Try
                SetNumericValue(nudCarbon, data.CarbonWtPct)
                SetNumericValue(nudTargetTemp, data.TargetTemperatureC)
                SetNumericValue(nudTemper, data.TemperingTemperatureC)
                cboProcess.SelectedIndex = ProcessIndex(data.Process)
                cboMedium.SelectedIndex = MediumIndex(data.Medium)
                cboPrior.SelectedIndex = PriorIndex(data.Prior)
            Finally
                _suppressSteelEvents = False
            End Try

            UpdateTemperingState()
            CalculateSteel(False)
        End Sub

        Private Sub MarkPresetCustom()
            If cboPreset.SelectedIndex <= 0 Then Return
            _suppressSteelEvents = True
            Try
                cboPreset.SelectedIndex = 0
            Finally
                _suppressSteelEvents = False
            End Try
        End Sub

        Private Sub UpdateTemperingState()
            Dim isTempering As Boolean = (cboProcess.SelectedIndex = 6)
            nudTemper.Enabled = isTempering
            lblTemperCaption.ForeColor = If(isTempering, Theme.TextMuted, Theme.TextDim)
        End Sub

        ' -----------------------------------------------------------------
        ' Combo-to-enum mapping
        ' -----------------------------------------------------------------
        Private Shared Function ProcessIndex(process As SteelProcess) As Integer
            Select Case process
                Case SteelProcess.Equilibrium
                    Return 0
                Case SteelProcess.FullAnnealing
                    Return 1
                Case SteelProcess.ProcessAnnealing
                    Return 2
                Case SteelProcess.Spheroidizing
                    Return 3
                Case SteelProcess.Normalizing
                    Return 4
                Case SteelProcess.Hardening
                    Return 5
                Case SteelProcess.Tempering
                    Return 6
                Case SteelProcess.Nitriding
                    Return 7
                Case SteelProcess.Carburising
                    Return 8
                Case Else
                    Return 0
            End Select
        End Function

        Private Shared Function MediumIndex(medium As CoolingMedium) As Integer
            Select Case medium
                Case CoolingMedium.Furnace
                    Return 0
                Case CoolingMedium.StillAir
                    Return 1
                Case CoolingMedium.Oil
                    Return 2
                Case CoolingMedium.Water
                    Return 3
                Case CoolingMedium.Brine
                    Return 4
                Case CoolingMedium.MoltenSalt
                    Return 5
                Case CoolingMedium.AmmoniaGas
                    Return 6
                Case Else
                    Return 0
            End Select
        End Function

        Private Shared Function PriorIndex(prior As PriorCondition) As Integer
            Select Case prior
                Case PriorCondition.ColdWorked
                    Return 0
                Case PriorCondition.HotRolled
                    Return 1
                Case PriorCondition.Cast
                    Return 2
                Case PriorCondition.Quenched
                    Return 3
                Case Else
                    Return 1
            End Select
        End Function

        Private Shared Function PresetFromIndex(index As Integer) As ApplicationPreset
            Select Case index
                Case 1
                    Return ApplicationPreset.Gears
                Case 2
                    Return ApplicationPreset.CuttingTools
                Case 3
                    Return ApplicationPreset.Shafts
                Case 4
                    Return ApplicationPreset.BoltsAndWires
                Case Else
                    Return ApplicationPreset.Custom
            End Select
        End Function

        Private Function SelectedProcess() As SteelProcess
            Select Case cboProcess.SelectedIndex
                Case 1
                    Return SteelProcess.FullAnnealing
                Case 2
                    Return SteelProcess.ProcessAnnealing
                Case 3
                    Return SteelProcess.Spheroidizing
                Case 4
                    Return SteelProcess.Normalizing
                Case 5
                    Return SteelProcess.Hardening
                Case 6
                    Return SteelProcess.Tempering
                Case 7
                    Return SteelProcess.Nitriding
                Case 8
                    Return SteelProcess.Carburising
                Case Else
                    Return SteelProcess.Equilibrium
            End Select
        End Function

        Private Function SelectedMedium() As CoolingMedium
            Select Case cboMedium.SelectedIndex
                Case 0
                    Return CoolingMedium.Furnace
                Case 2
                    Return CoolingMedium.Oil
                Case 3
                    Return CoolingMedium.Water
                Case 4
                    Return CoolingMedium.Brine
                Case 5
                    Return CoolingMedium.MoltenSalt
                Case 6
                    Return CoolingMedium.AmmoniaGas
                Case Else
                    Return CoolingMedium.StillAir
            End Select
        End Function

        Private Function SelectedPrior() As PriorCondition
            Select Case cboPrior.SelectedIndex
                Case 0
                    Return PriorCondition.ColdWorked
                Case 2
                    Return PriorCondition.Cast
                Case 3
                    Return PriorCondition.Quenched
                Case Else
                    Return PriorCondition.HotRolled
            End Select
        End Function

        Private Function SelectedPreset() As ApplicationPreset
            Return PresetFromIndex(cboPreset.SelectedIndex)
        End Function

        Private Function GetCarnotDiagramMode() As CarnotDiagramMode
            If cboCarnotDiagram Is Nothing Then Return CarnotDiagramMode.PressureVolume
            Return If(cboCarnotDiagram.SelectedIndex = 1,
                      CarnotDiagramMode.TemperatureEntropy,
                      CarnotDiagramMode.PressureVolume)
        End Function

        Private Function GetSteelDiagramMode() As SteelDiagramMode
            If cboSteelDiagram Is Nothing Then Return SteelDiagramMode.PhaseDiagram
            Return If(cboSteelDiagram.SelectedIndex = 1,
                      SteelDiagramMode.TimeTemperatureCurve,
                      SteelDiagramMode.PhaseDiagram)
        End Function

        ' -----------------------------------------------------------------
        ' Window events and plot events
        ' -----------------------------------------------------------------
        Private Sub tabMain_SelectedIndexChanged(sender As Object, e As EventArgs) Handles tabMain.SelectedIndexChanged
            If lblHeaderStatus Is Nothing Then Return
            UpdateStatusContext()
            UpdateHeaderStatus()
            If tabMain Is Nothing Then Return
            If tabMain.SelectedIndex = 0 Then
                If picCarnot IsNot Nothing Then picCarnot.Invalidate()
            Else
                If picSteel IsNot Nothing Then picSteel.Invalidate()
            End If
        End Sub

        Private Sub Form1_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.F5 Then
                e.SuppressKeyPress = True
                CalculateCarnot(True)
                CalculateSteel(True)
            End If
        End Sub

        Private Sub UpdateStatusContext()
            If lblStatusLeft Is Nothing Then Return
            If tabMain IsNot Nothing AndAlso tabMain.SelectedIndex = 1 Then
                lblStatusLeft.Text = "A1/A3/Acm follow the simplified Fe–Fe₃C diagram; ratings are indicative."
            Else
                lblStatusLeft.Text = "Calculations update live. P₁ and m stay linked by the ideal-gas relation."
            End If
        End Sub

        Private Sub UpdateHeaderStatus()
            If lblHeaderStatus Is Nothing Then Return
            Dim isValid As Boolean = False
            If tabMain IsNot Nothing AndAlso tabMain.SelectedIndex = 1 Then
                If _steelResult IsNot Nothing Then isValid = _steelResult.IsValid
            Else
                If _carnotResult IsNot Nothing Then isValid = _carnotResult.IsValid
            End If
            If isValid Then
                lblHeaderStatus.Text = "INPUTS VALID"
                lblHeaderStatus.ForeColor = Theme.TextMuted
            Else
                lblHeaderStatus.Text = "CHECK INPUTS"
                lblHeaderStatus.ForeColor = Theme.Accent
            End If
        End Sub

        Private Sub picCarnot_Paint(sender As Object, e As PaintEventArgs) Handles picCarnot.Paint
            CarnotDiagramRenderer.Draw(e.Graphics, picCarnot.ClientRectangle, _carnotResult,
                                       GetCarnotDiagramMode(), _carnotCursor)
        End Sub

        Private Sub picSteel_Paint(sender As Object, e As PaintEventArgs) Handles picSteel.Paint
            SteelDiagramRenderer.Draw(e.Graphics, picSteel.ClientRectangle, _steelResult,
                                      GetSteelDiagramMode())
        End Sub

        Private Sub picCarnot_MouseMove(sender As Object, e As MouseEventArgs) Handles picCarnot.MouseMove
            If _carnotResult Is Nothing OrElse Not _carnotResult.IsValid Then Return
            Dim description As String = CarnotDiagramRenderer.GetCursorDescription(
                picCarnot.ClientRectangle, _carnotResult, GetCarnotDiagramMode(), e.Location)
            If String.IsNullOrEmpty(description) Then
                If _carnotCursor <> Point.Empty Then
                    _carnotCursor = Point.Empty
                    picCarnot.Invalidate()
                End If
                lblCarnotCursor.Text = "Hover a process line to inspect its local coordinates."
                lblCarnotCursor.ForeColor = Theme.TextMuted
                Return
            End If

            If e.Location <> _carnotCursor Then
                _carnotCursor = e.Location
                picCarnot.Invalidate()
            End If
            lblCarnotCursor.Text = description
            lblCarnotCursor.ForeColor = Theme.TextPrimary
        End Sub

        Private Sub picCarnot_MouseLeave(sender As Object, e As EventArgs) Handles picCarnot.MouseLeave
            _carnotCursor = Point.Empty
            lblCarnotCursor.Text = "Hover a process line to inspect its local coordinates."
            lblCarnotCursor.ForeColor = Theme.TextMuted
            picCarnot.Invalidate()
        End Sub

        ' -----------------------------------------------------------------
        ' Small numeric helper
        ' -----------------------------------------------------------------
        Private Shared Sub SetNumericValue(control As NumericUpDown, value As Double)
            If Double.IsNaN(value) OrElse Double.IsInfinity(value) Then Return
            Dim minimum As Double = CDbl(control.Minimum)
            Dim maximum As Double = CDbl(control.Maximum)
            Dim clamped As Double = Math.Max(minimum, Math.Min(maximum, value))
            Dim rounded As Decimal
            Try
                rounded = Math.Round(CDec(clamped), control.DecimalPlaces, MidpointRounding.AwayFromZero)
            Catch
                rounded = CDec(clamped)
            End Try
            If rounded < control.Minimum Then rounded = control.Minimum
            If rounded > control.Maximum Then rounded = control.Maximum
            control.Value = rounded
        End Sub
    End Class
End Namespace
