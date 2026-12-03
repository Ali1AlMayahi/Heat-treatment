Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Partial Class Form1
        Inherits Form

        ' Window shell.
        Friend WithEvents tabMain As IndustrialTabControl
        Friend WithEvents tpCarnot As TabPage
        Friend WithEvents tpSteel As TabPage
        Friend pnlHeader As Panel
        Friend lblTitle As Label
        Friend lblSubtitle As Label
        Friend lblHeaderStatus As Label
        Friend lblUnitsTag As Label
        Friend WithEvents btnRecalculateAll As Button
        Friend pnlStatusBar As Panel
        Friend lblStatusLeft As Label
        Friend lblStatusRight As Label

        ' Carnot workspace.
        Friend grpCarnotInputs As IndustrialGroupBox
        Friend tblCarnotInputs As TableLayoutPanel
        Friend lblHotTempCaption As Label
        Friend lblColdTempCaption As Label
        Friend WithEvents cboTemperatureUnit As ComboBox
        Friend WithEvents nudHotTemperature As NumericUpDown
        Friend WithEvents nudColdTemperature As NumericUpDown
        Friend WithEvents nudVolume1 As NumericUpDown
        Friend WithEvents nudVolume2 As NumericUpDown
        Friend WithEvents nudPressure1 As NumericUpDown
        Friend WithEvents cboGasType As ComboBox
        Friend WithEvents nudGamma As NumericUpDown
        Friend WithEvents nudGasConstant As NumericUpDown
        Friend WithEvents nudMass As NumericUpDown
        Friend WithEvents nudCycleRate As NumericUpDown
        Friend WithEvents cboCarnotDiagram As ComboBox
        Friend WithEvents btnCalculateCarnot As Button
        Friend WithEvents btnResetCarnot As Button
        Friend lblCarnotInputNote As Label
        Friend grpCarnotDiagram As IndustrialGroupBox
        Friend WithEvents picCarnot As PictureBox
        Friend lblCarnotCursor As Label
        Friend grpCarnotPerformance As IndustrialGroupBox
        Friend WithEvents dgvCarnotPerformance As DataGridView
        Friend grpCarnotStates As IndustrialGroupBox
        Friend WithEvents dgvCarnotStates As DataGridView
        Friend metricEfficiency As MetricTile
        Friend metricNetWork As MetricTile
        Friend metricPower As MetricTile
        Friend metricMep As MetricTile

        ' Steel workspace.
        Friend grpSteelInputs As IndustrialGroupBox
        Friend tblSteelInputs As TableLayoutPanel
        Friend WithEvents nudCarbon As NumericUpDown
        Friend WithEvents nudTargetTemp As NumericUpDown
        Friend WithEvents cboProcess As ComboBox
        Friend WithEvents cboMedium As ComboBox
        Friend WithEvents nudHold As NumericUpDown
        Friend WithEvents nudTemper As NumericUpDown
        Friend lblTemperCaption As Label
        Friend WithEvents nudThickness As NumericUpDown
        Friend WithEvents cboPrior As ComboBox
        Friend WithEvents cboPreset As ComboBox
        Friend WithEvents cboSteelDiagram As ComboBox
        Friend WithEvents btnCalculateSteel As Button
        Friend WithEvents btnResetSteel As Button
        Friend lblSteelInputNote As Label
        Friend grpSteelDiagram As IndustrialGroupBox
        Friend WithEvents picSteel As PictureBox
        Friend lblSteelDiagramHint As Label
        Friend grpSteelAssessment As IndustrialGroupBox
        Friend WithEvents dgvSteelAssessment As DataGridView
        Friend grpSteelNotes As IndustrialGroupBox
        Friend WithEvents txtSteelNotes As TextBox
        Friend metricAlloy As MetricTile
        Friend metricGrade As MetricTile
        Friend metricRange As MetricTile
        Friend metricHardness As MetricTile

        Private components As System.ComponentModel.IContainer
        Private tblMain As TableLayoutPanel

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing AndAlso components IsNot Nothing Then components.Dispose()
            MyBase.Dispose(disposing)
        End Sub

        Private Sub InitializeComponent()
            components = New System.ComponentModel.Container()
            Me.SuspendLayout()

            Me.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            Me.AutoScaleMode = AutoScaleMode.Dpi
            Me.BackColor = Theme.Ink
            Me.ForeColor = Theme.TextPrimary
            Me.Font = Theme.FontBody
            Me.ClientSize = New Size(1600, 980)
            Me.MinimumSize = New Size(1360, 840)
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.Text = "Carnot / Carbon — Engineering Workbench"
            Me.DoubleBuffered = True

            tblMain = New TableLayoutPanel()
            tblMain.Dock = DockStyle.Fill
            tblMain.BackColor = Theme.Ink
            tblMain.Margin = New Padding(0)
            tblMain.Padding = New Padding(0)
            tblMain.ColumnCount = 1
            tblMain.RowCount = 3
            tblMain.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tblMain.RowStyles.Add(New RowStyle(SizeType.Absolute, 82.0F))
            tblMain.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tblMain.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))

            BuildHeader()
            BuildStatusBar()

            tabMain = New IndustrialTabControl()
            tabMain.Dock = DockStyle.Fill
            tabMain.Margin = New Padding(0)
            tabMain.BackColor = Theme.Ink
            tabMain.Font = Theme.FontSection
            tabMain.TabPages.Clear()

            tpCarnot = New TabPage("Carnot Thermodynamic Cycle")
            tpCarnot.BackColor = Theme.Ink
            tpCarnot.ForeColor = Theme.TextPrimary
            tpCarnot.UseVisualStyleBackColor = False
            tpCarnot.Padding = New Padding(0)
            tabMain.TabPages.Add(tpCarnot)

            tpSteel = New TabPage("Plain Carbon Steel & Heat Treatment")
            tpSteel.BackColor = Theme.Ink
            tpSteel.ForeColor = Theme.TextPrimary
            tpSteel.UseVisualStyleBackColor = False
            tpSteel.Padding = New Padding(0)
            tabMain.TabPages.Add(tpSteel)

            BuildCarnotTab()
            BuildSteelTab()

            tblMain.Controls.Add(pnlHeader, 0, 0)
            tblMain.Controls.Add(tabMain, 0, 1)
            tblMain.Controls.Add(pnlStatusBar, 0, 2)
            Me.Controls.Add(tblMain)

            Me.ResumeLayout(False)
        End Sub

        Private Sub BuildHeader()
            pnlHeader = New Panel()
            pnlHeader.Dock = DockStyle.Fill
            pnlHeader.BackColor = Theme.Ink
            pnlHeader.Margin = New Padding(0)
            pnlHeader.Padding = New Padding(0, 0, 0, 1)

            Dim tblHeader As New TableLayoutPanel()
            tblHeader.Dock = DockStyle.Fill
            tblHeader.BackColor = Theme.Ink
            tblHeader.Margin = New Padding(0)
            tblHeader.ColumnCount = 2
            tblHeader.RowCount = 1
            tblHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tblHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 460.0F))
            tblHeader.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            Dim pnlBrand As New Panel()
            pnlBrand.Dock = DockStyle.Fill
            pnlBrand.BackColor = Theme.Ink
            pnlBrand.Margin = New Padding(0)
            pnlBrand.Padding = New Padding(0)

            Dim brandRule As New Panel()
            brandRule.Location = New Point(24, 17)
            brandRule.Size = New Size(4, 43)
            brandRule.BackColor = Theme.Accent
            brandRule.Anchor = AnchorStyles.Left Or AnchorStyles.Top
            pnlBrand.Controls.Add(brandRule)

            lblTitle = New Label()
            lblTitle.AutoSize = True
            lblTitle.Location = New Point(38, 13)
            lblTitle.Font = Theme.FontTitle
            lblTitle.ForeColor = Theme.TextPrimary
            lblTitle.Text = "CARNOT / CARBON"
            lblTitle.BackColor = Theme.Ink
            pnlBrand.Controls.Add(lblTitle)

            lblSubtitle = New Label()
            lblSubtitle.AutoSize = True
            lblSubtitle.Location = New Point(40, 45)
            lblSubtitle.Font = Theme.FontSmall
            lblSubtitle.ForeColor = Theme.TextMuted
            lblSubtitle.Text = "Thermodynamic cycle + plain-carbon steel heat-treatment simulator"
            lblSubtitle.BackColor = Theme.Ink
            pnlBrand.Controls.Add(lblSubtitle)

            Dim pnlTools As New Panel()
            pnlTools.Dock = DockStyle.Fill
            pnlTools.BackColor = Theme.Ink
            pnlTools.Margin = New Padding(0)
            pnlTools.Padding = New Padding(0, 0, 18, 0)

            Dim tblTools As New TableLayoutPanel()
            tblTools.Dock = DockStyle.Fill
            tblTools.BackColor = Theme.Ink
            tblTools.Margin = New Padding(0)
            tblTools.Padding = New Padding(0)
            tblTools.ColumnCount = 4
            tblTools.RowCount = 1
            tblTools.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tblTools.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 88.0F))
            tblTools.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 12.0F))
            tblTools.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 160.0F))
            tblTools.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            lblHeaderStatus = New Label()
            lblHeaderStatus.Dock = DockStyle.Fill
            lblHeaderStatus.Font = Theme.FontSmall
            lblHeaderStatus.ForeColor = Theme.TextMuted
            lblHeaderStatus.Text = "READY"
            lblHeaderStatus.TextAlign = ContentAlignment.MiddleRight
            lblHeaderStatus.Margin = New Padding(0, 0, 16, 0)
            lblHeaderStatus.BackColor = Theme.Ink
            tblTools.Controls.Add(lblHeaderStatus, 0, 0)

            lblUnitsTag = New Label()
            lblUnitsTag.Anchor = AnchorStyles.None
            lblUnitsTag.Size = New Size(78, 26)
            lblUnitsTag.Font = Theme.FontTiny
            lblUnitsTag.ForeColor = Theme.TextMuted
            lblUnitsTag.Text = "SI UNITS"
            lblUnitsTag.TextAlign = ContentAlignment.MiddleCenter
            lblUnitsTag.BorderStyle = BorderStyle.FixedSingle
            lblUnitsTag.BackColor = Theme.Ink
            tblTools.Controls.Add(lblUnitsTag, 1, 0)

            btnRecalculateAll = New Button()
            btnRecalculateAll.Anchor = AnchorStyles.None
            btnRecalculateAll.Size = New Size(154, 32)
            btnRecalculateAll.Text = "Recalculate all"
            btnRecalculateAll.Margin = New Padding(0)
            Theme.StyleButton(btnRecalculateAll)
            tblTools.Controls.Add(btnRecalculateAll, 3, 0)

            pnlTools.Controls.Add(tblTools)
            tblHeader.Controls.Add(pnlBrand, 0, 0)
            tblHeader.Controls.Add(pnlTools, 1, 0)
            pnlHeader.Controls.Add(tblHeader)

            Dim headerRule As New RulePanel()
            headerRule.Dock = DockStyle.Bottom
            headerRule.RuleColor = Theme.Border
            headerRule.BackColor = Theme.Ink
            pnlHeader.Controls.Add(headerRule)
        End Sub

        Private Sub BuildStatusBar()
            pnlStatusBar = New Panel()
            pnlStatusBar.Dock = DockStyle.Fill
            pnlStatusBar.BackColor = Theme.Ink
            pnlStatusBar.Margin = New Padding(0)
            pnlStatusBar.Padding = New Padding(18, 1, 18, 0)

            Dim statusRule As New RulePanel()
            statusRule.Dock = DockStyle.Top
            statusRule.RuleColor = Theme.Border
            statusRule.BackColor = Theme.Ink

            Dim tblStatus As New TableLayoutPanel()
            tblStatus.Dock = DockStyle.Fill
            tblStatus.BackColor = Theme.Ink
            tblStatus.Margin = New Padding(0)
            tblStatus.Padding = New Padding(0)
            tblStatus.ColumnCount = 2
            tblStatus.RowCount = 1
            tblStatus.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tblStatus.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tblStatus.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            lblStatusLeft = New Label()
            lblStatusLeft.Dock = DockStyle.Fill
            lblStatusLeft.Font = Theme.FontTiny
            lblStatusLeft.ForeColor = Theme.TextDim
            lblStatusLeft.Text = "Calculations update live. P₁ and m stay linked by the ideal-gas relation."
            lblStatusLeft.TextAlign = ContentAlignment.MiddleLeft
            lblStatusLeft.BackColor = Theme.Ink
            lblStatusLeft.Margin = New Padding(0)
            tblStatus.Controls.Add(lblStatusLeft, 0, 0)

            lblStatusRight = New Label()
            lblStatusRight.AutoSize = True
            lblStatusRight.Dock = DockStyle.Fill
            lblStatusRight.Font = Theme.FontTiny
            lblStatusRight.ForeColor = Theme.TextDim
            lblStatusRight.Text = "INDICATIVE OUTPUTS · VERIFY AGAINST DESIGN DATA"
            lblStatusRight.TextAlign = ContentAlignment.MiddleRight
            lblStatusRight.BackColor = Theme.Ink
            lblStatusRight.Margin = New Padding(12, 0, 0, 0)
            tblStatus.Controls.Add(lblStatusRight, 1, 0)

            pnlStatusBar.Controls.Add(tblStatus)
            pnlStatusBar.Controls.Add(statusRule)
        End Sub

        ' -----------------------------------------------------------------
        ' Shared construction helpers used by the workspace partials.
        ' -----------------------------------------------------------------
        Friend Function CreateInputGroup(title As String) As IndustrialGroupBox
            Dim group As New IndustrialGroupBox()
            group.Text = title
            group.Dock = DockStyle.Fill
            group.Padding = New Padding(12, 32, 12, 12)
            Return group
        End Function

        Friend Function CreateInputTable(rowCount As Integer) As TableLayoutPanel
            Dim table As New TableLayoutPanel()
            table.Dock = DockStyle.Fill
            table.BackColor = Theme.Surface
            table.Margin = New Padding(0)
            table.Padding = New Padding(0)
            table.ColumnCount = 2
            table.RowCount = rowCount
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 48.0F))
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 52.0F))
            Return table
        End Function

        Friend Function AddInputRow(table As TableLayoutPanel, row As Integer,
                                    caption As String, input As Control) As Label
            Dim captionLabel As New Label()
            captionLabel.AutoSize = False
            captionLabel.Dock = DockStyle.Fill
            captionLabel.Font = Theme.FontLabel
            captionLabel.ForeColor = Theme.TextMuted
            captionLabel.Text = caption
            captionLabel.TextAlign = ContentAlignment.MiddleLeft
            captionLabel.Margin = New Padding(0, 0, 8, 0)
            captionLabel.BackColor = Theme.Surface
            table.Controls.Add(captionLabel, 0, row)

            input.Dock = DockStyle.Fill
            input.Margin = New Padding(0, 4, 0, 4)
            table.Controls.Add(input, 1, row)
            Return captionLabel
        End Function

        Friend Sub StyleNumeric(control As NumericUpDown, decimals As Integer, increment As Decimal,
                                minimum As Decimal, maximum As Decimal, value As Decimal)
            control.BeginInit()
            control.DecimalPlaces = decimals
            control.Increment = increment
            control.Minimum = minimum
            control.Maximum = maximum
            control.Value = value
            control.ThousandsSeparator = True
            control.BackColor = Theme.Field
            control.ForeColor = Theme.TextPrimary
            control.Font = Theme.FontInput
            control.BorderStyle = BorderStyle.FixedSingle
            control.TextAlign = HorizontalAlignment.Right
            control.EndInit()
        End Sub

        Friend Sub StyleCombo(control As ComboBox)
            Theme.StyleCombo(control)
            control.BackColor = Theme.Field
            control.ForeColor = Theme.TextPrimary
            control.Font = Theme.FontBody
        End Sub

        Friend Function CreateReadOnlyGrid() As DataGridView
            Dim grid As New DataGridView()
            Theme.StyleGrid(grid)
            grid.Dock = DockStyle.Fill
            grid.Margin = New Padding(0)
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None
            grid.RowTemplate.Height = 28
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False
            grid.ScrollBars = ScrollBars.Vertical
            grid.MultiSelect = False
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            grid.ColumnHeadersVisible = True
            Return grid
        End Function

        Friend Sub AddTextColumn(grid As DataGridView, name As String, header As String,
                                 fillWeight As Single, alignment As DataGridViewContentAlignment)
            Dim column As New DataGridViewTextBoxColumn()
            column.Name = name
            column.HeaderText = header
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            column.FillWeight = fillWeight
            column.SortMode = DataGridViewColumnSortMode.NotSortable
            column.ReadOnly = True
            column.DefaultCellStyle.Alignment = alignment
            grid.Columns.Add(column)
        End Sub

        Friend Function CreateOutputGroup(title As String) As IndustrialGroupBox
            Dim group As New IndustrialGroupBox()
            group.Text = title
            group.Dock = DockStyle.Fill
            group.Padding = New Padding(8, 30, 8, 8)
            Return group
        End Function

        Friend Function CreateMetricGrid() As TableLayoutPanel
            Dim table As New TableLayoutPanel()
            table.Dock = DockStyle.Fill
            table.BackColor = Theme.Ink
            table.Margin = New Padding(0)
            table.Padding = New Padding(0)
            table.ColumnCount = 2
            table.RowCount = 2
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
            table.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
            table.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
            Return table
        End Function

        Friend Function CreateMetric(caption As String, unitText As String, accent As Boolean) As MetricTile
            Dim tile As New MetricTile()
            tile.Caption = caption
            tile.UnitText = unitText
            tile.ValueText = "—"
            tile.Accent = accent
            tile.Dock = DockStyle.Fill
            tile.Margin = New Padding(0, 0, 4, 4)
            Return tile
        End Function
    End Class
End Namespace
