Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Partial Class Form1
        Private Sub BuildSteelTab()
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
            tpSteel.Controls.Add(root)

            BuildSteelInputs(root)
            BuildSteelDiagram(root)
            BuildSteelOutputs(root)
        End Sub

        Private Sub BuildSteelInputs(root As TableLayoutPanel)
            grpSteelInputs = CreateInputGroup("Steel & treatment inputs")
            grpSteelInputs.Margin = New Padding(0, 0, 7, 0)
            root.Controls.Add(grpSteelInputs, 0, 0)

            tblSteelInputs = CreateInputTable(13)
            For row As Integer = 0 To 9
                tblSteelInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 36.0F))
            Next
            tblSteelInputs.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tblSteelInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 48.0F))
            tblSteelInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
            grpSteelInputs.Controls.Add(tblSteelInputs)

            nudCarbon = New NumericUpDown()
            StyleNumeric(nudCarbon, 3, 0.01D, 0.01D, 6.67D, 0.45D)
            AddInputRow(tblSteelInputs, 0, "Carbon content [wt% C]", nudCarbon)

            nudTargetTemp = New NumericUpDown()
            StyleNumeric(nudTargetTemp, 0, 5D, 20D, 1600D, 850D)
            AddInputRow(tblSteelInputs, 1, "Target temperature [°C]", nudTargetTemp)

            cboProcess = New ComboBox()
            StyleCombo(cboProcess)
            cboProcess.Items.AddRange(New Object() {
                "Equilibrium / no treatment",
                "Full annealing",
                "Process annealing",
                "Spheroidizing",
                "Normalizing",
                "Hardening",
                "Tempering",
                "Nitriding",
                "Carburising"
            })
            AddInputRow(tblSteelInputs, 2, "Heat treatment", cboProcess)

            cboMedium = New ComboBox()
            StyleCombo(cboMedium)
            cboMedium.Items.AddRange(New Object() {
                "Furnace", "Still air", "Oil", "Water", "Brine", "Molten salt", "Ammonia gas"
            })
            AddInputRow(tblSteelInputs, 3, "Cooling medium", cboMedium)

            nudHold = New NumericUpDown()
            StyleNumeric(nudHold, 0, 5D, 1D, 600D, 45D)
            AddInputRow(tblSteelInputs, 4, "Holding time [min]", nudHold)

            nudTemper = New NumericUpDown()
            StyleNumeric(nudTemper, 0, 10D, 20D, 700D, 400D)
            nudTemper.Enabled = False
            lblTemperCaption = AddInputRow(tblSteelInputs, 5, "Tempering temperature [°C]", nudTemper)
            lblTemperCaption.ForeColor = Theme.TextDim

            nudThickness = New NumericUpDown()
            StyleNumeric(nudThickness, 1, 1D, 0.5D, 500D, 25D)
            AddInputRow(tblSteelInputs, 6, "Section thickness [mm]", nudThickness)

            cboPrior = New ComboBox()
            StyleCombo(cboPrior)
            cboPrior.Items.AddRange(New Object() {"Cold worked", "Hot rolled", "Cast", "Quenched"})
            AddInputRow(tblSteelInputs, 7, "Prior condition", cboPrior)

            cboPreset = New ComboBox()
            StyleCombo(cboPreset)
            cboPreset.Items.AddRange(New Object() {"Custom", "Gears", "Cutting tools", "Shafts", "Bolts and wires"})
            AddInputRow(tblSteelInputs, 8, "Application preset", cboPreset)

            cboSteelDiagram = New ComboBox()
            StyleCombo(cboSteelDiagram)
            cboSteelDiagram.Items.AddRange(New Object() {"Fe–Fe₃C phase diagram", "Temperature–time cycle"})
            AddInputRow(tblSteelInputs, 9, "Diagram view", cboSteelDiagram)

            lblSteelInputNote = New Label()
            lblSteelInputNote.Dock = DockStyle.Fill
            lblSteelInputNote.AutoSize = False
            lblSteelInputNote.Font = Theme.FontTiny
            lblSteelInputNote.ForeColor = Theme.TextDim
            lblSteelInputNote.BackColor = Theme.Surface
            lblSteelInputNote.Padding = New Padding(2, 4, 2, 4)
            lblSteelInputNote.Text = "A1 = 723 °C. A3/Acm and ratings follow simplified plain-carbon Fe–Fe₃C rules. Presets fill a typical composition and treatment; manual edits return the preset to Custom."
            lblSteelInputNote.Margin = New Padding(0, 4, 0, 4)
            tblSteelInputs.Controls.Add(lblSteelInputNote, 0, 11)
            tblSteelInputs.SetColumnSpan(lblSteelInputNote, 2)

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

            btnCalculateSteel = New Button()
            btnCalculateSteel.Text = "Calculate treatment"
            btnCalculateSteel.Dock = DockStyle.Fill
            btnCalculateSteel.Margin = New Padding(0, 4, 4, 0)
            Theme.StyleButton(btnCalculateSteel)
            buttons.Controls.Add(btnCalculateSteel, 0, 0)

            btnResetSteel = New Button()
            btnResetSteel.Text = "Reset"
            btnResetSteel.Dock = DockStyle.Fill
            btnResetSteel.Margin = New Padding(4, 4, 0, 0)
            Theme.StyleSecondaryButton(btnResetSteel)
            buttons.Controls.Add(btnResetSteel, 1, 0)

            tblSteelInputs.Controls.Add(buttons, 0, 12)
            tblSteelInputs.SetColumnSpan(buttons, 2)
        End Sub

        Private Sub BuildSteelDiagram(root As TableLayoutPanel)
            grpSteelDiagram = New IndustrialGroupBox()
            grpSteelDiagram.Text = "Metallurgical diagram"
            grpSteelDiagram.Dock = DockStyle.Fill
            grpSteelDiagram.Padding = New Padding(10, 32, 10, 10)
            grpSteelDiagram.Margin = New Padding(0, 0, 7, 0)
            root.Controls.Add(grpSteelDiagram, 1, 0)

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

            picSteel = New BufferedPictureBox()
            picSteel.Dock = DockStyle.Fill
            picSteel.BackColor = Theme.Surface
            picSteel.Margin = New Padding(0)
            picSteel.TabStop = False
            centerTable.Controls.Add(picSteel, 0, 0)

            lblSteelDiagramHint = New Label()
            lblSteelDiagramHint.Dock = DockStyle.Fill
            lblSteelDiagramHint.AutoSize = False
            lblSteelDiagramHint.Font = Theme.FontSmall
            lblSteelDiagramHint.ForeColor = Theme.TextMuted
            lblSteelDiagramHint.BackColor = Theme.Surface
            lblSteelDiagramHint.TextAlign = ContentAlignment.MiddleLeft
            lblSteelDiagramHint.Padding = New Padding(2, 0, 0, 0)
            lblSteelDiagramHint.Text = "The marker tracks the current composition and temperature."
            lblSteelDiagramHint.Margin = New Padding(0)
            centerTable.Controls.Add(lblSteelDiagramHint, 0, 1)

            grpSteelDiagram.Controls.Add(centerTable)
        End Sub

        Private Sub BuildSteelOutputs(root As TableLayoutPanel)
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
            outputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 190.0F))
            root.Controls.Add(outputs, 2, 0)

            Dim metrics As TableLayoutPanel = CreateMetricGrid()
            metrics.Margin = New Padding(0, 0, 0, 8)
            metricAlloy = CreateMetric("Alloy class", "wt% C", False)
            metricGrade = CreateMetric("AISI / SAE", "approx.", False)
            metricRange = CreateMetric("Recommended", "°C", True)
            metricHardness = CreateMetric("Hardness", "HRC / HB", False)
            metricAlloy.Margin = New Padding(0, 0, 4, 4)
            metricGrade.Margin = New Padding(4, 0, 0, 4)
            metricRange.Margin = New Padding(0, 4, 4, 0)
            metricHardness.Margin = New Padding(4, 4, 0, 0)
            metrics.Controls.Add(metricAlloy, 0, 0)
            metrics.Controls.Add(metricGrade, 1, 0)
            metrics.Controls.Add(metricRange, 0, 1)
            metrics.Controls.Add(metricHardness, 1, 1)
            outputs.Controls.Add(metrics, 0, 0)

            grpSteelAssessment = CreateOutputGroup("Metallurgical assessment")
            grpSteelAssessment.Margin = New Padding(0, 0, 0, 8)
            dgvSteelAssessment = CreateReadOnlyGrid()
            dgvSteelAssessment.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            dgvSteelAssessment.DefaultCellStyle.WrapMode = DataGridViewTriState.True
            dgvSteelAssessment.RowTemplate.Height = 30
            AddTextColumn(dgvSteelAssessment, "Quantity", "QUANTITY", 38.0F,
                          DataGridViewContentAlignment.MiddleLeft)
            AddTextColumn(dgvSteelAssessment, "Value", "VALUE", 62.0F,
                          DataGridViewContentAlignment.MiddleLeft)
            grpSteelAssessment.Controls.Add(dgvSteelAssessment)
            outputs.Controls.Add(grpSteelAssessment, 0, 1)

            grpSteelNotes = CreateOutputGroup("Applications & metallurgy notes")
            grpSteelNotes.Margin = New Padding(0)
            txtSteelNotes = New TextBox()
            Theme.StyleReadOnlyTextBox(txtSteelNotes)
            txtSteelNotes.Dock = DockStyle.Fill
            txtSteelNotes.Margin = New Padding(0)
            grpSteelNotes.Controls.Add(txtSteelNotes)
            outputs.Controls.Add(grpSteelNotes, 0, 2)
        End Sub
    End Class
End Namespace
