Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Partial Class Form1
        Private Sub BuildCarnotTab()
            Dim root As New TableLayoutPanel()
            root.Dock = DockStyle.Fill
            root.BackColor = Theme.Ink
            root.Margin = New Padding(0)
            root.Padding = New Padding(14)
            root.ColumnCount = 3
            root.RowCount = 1
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 336.0F))
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 430.0F))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tpCarnot.Controls.Add(root)

            BuildCarnotInputs(root)
            BuildCarnotDiagram(root)
            BuildCarnotOutputs(root)
        End Sub

        Private Sub BuildCarnotInputs(root As TableLayoutPanel)
            grpCarnotInputs = CreateInputGroup("Cycle inputs")
            grpCarnotInputs.Margin = New Padding(0, 0, 7, 0)
            root.Controls.Add(grpCarnotInputs, 0, 0)

            tblCarnotInputs = CreateInputTable(15)
            For row As Integer = 0 To 11
                tblCarnotInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 36.0F))
            Next
            tblCarnotInputs.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tblCarnotInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 48.0F))
            tblCarnotInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
            grpCarnotInputs.Controls.Add(tblCarnotInputs)

            cboTemperatureUnit = New ComboBox()
            StyleCombo(cboTemperatureUnit)
            cboTemperatureUnit.Items.AddRange(New Object() {"Kelvin (K)", "Celsius (°C)"})
            AddInputRow(tblCarnotInputs, 0, "Temperature unit", cboTemperatureUnit)

            nudHotTemperature = New NumericUpDown()
            StyleNumeric(nudHotTemperature, 1, 5D, 1D, 5000D, 800D)
            lblHotTempCaption = AddInputRow(tblCarnotInputs, 1, "High reservoir T_H [K]", nudHotTemperature)

            nudColdTemperature = New NumericUpDown()
            StyleNumeric(nudColdTemperature, 1, 5D, 1D, 5000D, 300D)
            lblColdTempCaption = AddInputRow(tblCarnotInputs, 2, "Low reservoir T_C [K]", nudColdTemperature)

            nudVolume1 = New NumericUpDown()
            StyleNumeric(nudVolume1, 6, 0.005D, 0.000001D, 1000D, 0.05D)
            AddInputRow(tblCarnotInputs, 3, "Minimum volume V₁ [m³]", nudVolume1)

            nudVolume2 = New NumericUpDown()
            StyleNumeric(nudVolume2, 6, 0.005D, 0.000002D, 1000D, 0.1D)
            AddInputRow(tblCarnotInputs, 4, "Expansion volume V₂ [m³]", nudVolume2)

            nudPressure1 = New NumericUpDown()
            StyleNumeric(nudPressure1, 3, 5D, 0.001D, 100000D, 229.6D)
            AddInputRow(tblCarnotInputs, 5, "Initial pressure P₁ [kPa]", nudPressure1)

            cboGasType = New ComboBox()
            StyleCombo(cboGasType)
            cboGasType.Items.AddRange(New Object() {"Air", "Helium", "Nitrogen", "Argon", "Custom"})
            AddInputRow(tblCarnotInputs, 6, "Working gas", cboGasType)

            nudGamma = New NumericUpDown()
            StyleNumeric(nudGamma, 4, 0.01D, 1.001D, 2D, 1.4D)
            AddInputRow(tblCarnotInputs, 7, "Specific-heat ratio γ", nudGamma)

            nudGasConstant = New NumericUpDown()
            StyleNumeric(nudGasConstant, 4, 0.01D, 0.001D, 10D, 0.287D)
            AddInputRow(tblCarnotInputs, 8, "Gas constant R [kJ/kg·K]", nudGasConstant)

            nudMass = New NumericUpDown()
            StyleNumeric(nudMass, 6, 0.01D, 0.000001D, 10000D, 0.05D)
            AddInputRow(tblCarnotInputs, 9, "Working mass m [kg]", nudMass)

            nudCycleRate = New NumericUpDown()
            StyleNumeric(nudCycleRate, 2, 10D, 0.01D, 100000D, 600D)
            AddInputRow(tblCarnotInputs, 10, "Cycle rate [cycles/min]", nudCycleRate)

            cboCarnotDiagram = New ComboBox()
            StyleCombo(cboCarnotDiagram)
            cboCarnotDiagram.Items.AddRange(New Object() {"P–V diagram", "T–S diagram"})
            AddInputRow(tblCarnotInputs, 11, "Diagram view", cboCarnotDiagram)

            lblCarnotInputNote = New Label()
            lblCarnotInputNote.Dock = DockStyle.Fill
            lblCarnotInputNote.AutoSize = False
            lblCarnotInputNote.Font = Theme.FontTiny
            lblCarnotInputNote.ForeColor = Theme.TextDim
            lblCarnotInputNote.BackColor = Theme.Surface
            lblCarnotInputNote.Padding = New Padding(2, 4, 2, 4)
            lblCarnotInputNote.Text = "P₁ and m are linked by P₁V₁ = mRT₁. Selecting a gas fills γ and R; editing either value switches the gas to Custom."
            lblCarnotInputNote.Margin = New Padding(0, 4, 0, 4)
            tblCarnotInputs.Controls.Add(lblCarnotInputNote, 0, 13)
            tblCarnotInputs.SetColumnSpan(lblCarnotInputNote, 2)

            Dim buttons As New TableLayoutPanel()
            buttons.Dock = DockStyle.Fill
            buttons.BackColor = Theme.Surface
            buttons.Margin = New Padding(0)
            buttons.Padding = New Padding(0)
            buttons.ColumnCount = 2
            buttons.RowCount = 1
            buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 56.0F))
            buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 44.0F))
            buttons.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            btnCalculateCarnot = New Button()
            btnCalculateCarnot.Text = "Calculate cycle"
            btnCalculateCarnot.Dock = DockStyle.Fill
            btnCalculateCarnot.Margin = New Padding(0, 4, 4, 0)
            Theme.StyleButton(btnCalculateCarnot)
            buttons.Controls.Add(btnCalculateCarnot, 0, 0)

            btnResetCarnot = New Button()
            btnResetCarnot.Text = "Reset"
            btnResetCarnot.Dock = DockStyle.Fill
            btnResetCarnot.Margin = New Padding(4, 4, 0, 0)
            Theme.StyleSecondaryButton(btnResetCarnot)
            buttons.Controls.Add(btnResetCarnot, 1, 0)

            tblCarnotInputs.Controls.Add(buttons, 0, 14)
            tblCarnotInputs.SetColumnSpan(buttons, 2)
        End Sub

        Private Sub BuildCarnotDiagram(root As TableLayoutPanel)
            grpCarnotDiagram = New IndustrialGroupBox()
            grpCarnotDiagram.Text = "Cycle plot"
            grpCarnotDiagram.Dock = DockStyle.Fill
            grpCarnotDiagram.Padding = New Padding(10, 32, 10, 10)
            grpCarnotDiagram.Margin = New Padding(0, 0, 7, 0)
            root.Controls.Add(grpCarnotDiagram, 1, 0)

            Dim centerTable As New TableLayoutPanel()
            centerTable.Dock = DockStyle.Fill
            centerTable.BackColor = Theme.Surface
            centerTable.Margin = New Padding(0)
            centerTable.Padding = New Padding(0)
            centerTable.ColumnCount = 1
            centerTable.RowCount = 2
            centerTable.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            centerTable.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            centerTable.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))

            picCarnot = New BufferedPictureBox()
            picCarnot.Dock = DockStyle.Fill
            picCarnot.BackColor = Theme.Surface
            picCarnot.Margin = New Padding(0)
            picCarnot.TabStop = False
            centerTable.Controls.Add(picCarnot, 0, 0)

            lblCarnotCursor = New Label()
            lblCarnotCursor.Dock = DockStyle.Fill
            lblCarnotCursor.AutoSize = False
            lblCarnotCursor.Font = Theme.FontSmall
            lblCarnotCursor.ForeColor = Theme.TextMuted
            lblCarnotCursor.BackColor = Theme.Surface
            lblCarnotCursor.TextAlign = ContentAlignment.MiddleLeft
            lblCarnotCursor.Padding = New Padding(2, 0, 0, 0)
            lblCarnotCursor.Text = "Hover the plot to inspect a point on the cycle."
            lblCarnotCursor.Margin = New Padding(0)
            centerTable.Controls.Add(lblCarnotCursor, 0, 1)

            grpCarnotDiagram.Controls.Add(centerTable)
        End Sub

        Private Sub BuildCarnotOutputs(root As TableLayoutPanel)
            Dim outputs As New TableLayoutPanel()
            outputs.Dock = DockStyle.Fill
            outputs.BackColor = Theme.Ink
            outputs.Margin = New Padding(0)
            outputs.Padding = New Padding(0)
            outputs.ColumnCount = 1
            outputs.RowCount = 3
            outputs.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            outputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 152.0F))
            outputs.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            outputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 218.0F))
            root.Controls.Add(outputs, 2, 0)

            Dim metrics As TableLayoutPanel = CreateMetricGrid()
            metrics.Margin = New Padding(0, 0, 0, 8)
            metricEfficiency = CreateMetric("Thermal efficiency", "%", True)
            metricNetWork = CreateMetric("Net work", "kJ", False)
            metricPower = CreateMetric("Power", "kW", False)
            metricMep = CreateMetric("MEP", "kPa", False)
            metricEfficiency.Margin = New Padding(0, 0, 4, 4)
            metricNetWork.Margin = New Padding(4, 0, 0, 4)
            metricPower.Margin = New Padding(0, 4, 4, 0)
            metricMep.Margin = New Padding(4, 4, 0, 0)
            metrics.Controls.Add(metricEfficiency, 0, 0)
            metrics.Controls.Add(metricNetWork, 1, 0)
            metrics.Controls.Add(metricPower, 0, 1)
            metrics.Controls.Add(metricMep, 1, 1)
            outputs.Controls.Add(metrics, 0, 0)

            grpCarnotPerformance = CreateOutputGroup("Cycle performance")
            grpCarnotPerformance.Margin = New Padding(0, 0, 0, 8)
            dgvCarnotPerformance = CreateReadOnlyGrid()
            AddTextColumn(dgvCarnotPerformance, "Quantity", "QUANTITY", 58.0F,
                          DataGridViewContentAlignment.MiddleLeft)
            AddTextColumn(dgvCarnotPerformance, "Value", "VALUE", 42.0F,
                          DataGridViewContentAlignment.MiddleRight)
            grpCarnotPerformance.Controls.Add(dgvCarnotPerformance)
            outputs.Controls.Add(grpCarnotPerformance, 0, 1)

            grpCarnotStates = CreateOutputGroup("State points")
            grpCarnotStates.Margin = New Padding(0)
            dgvCarnotStates = CreateReadOnlyGrid()
            AddTextColumn(dgvCarnotStates, "State", "ST", 16.0F,
                          DataGridViewContentAlignment.MiddleCenter)
            AddTextColumn(dgvCarnotStates, "Temperature", "T [K]", 22.0F,
                          DataGridViewContentAlignment.MiddleRight)
            AddTextColumn(dgvCarnotStates, "Pressure", "P [kPa]", 25.0F,
                          DataGridViewContentAlignment.MiddleRight)
            AddTextColumn(dgvCarnotStates, "Volume", "V [m³]", 27.0F,
                          DataGridViewContentAlignment.MiddleRight)
            AddTextColumn(dgvCarnotStates, "Entropy", "S−S₁ [kJ/K]", 32.0F,
                          DataGridViewContentAlignment.MiddleRight)
            grpCarnotStates.Controls.Add(dgvCarnotStates)
            outputs.Controls.Add(grpCarnotStates, 0, 2)
        End Sub
    End Class
End Namespace
