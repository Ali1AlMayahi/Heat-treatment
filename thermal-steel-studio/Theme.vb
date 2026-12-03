Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    ''' <summary>
    ''' Industrial instrument-panel palette and shared control styling.
    ''' One signal colour (amber) is used against near-black surfaces and hairline rules.
    ''' </summary>
    Friend NotInheritable Class Theme
        Private Sub New()
        End Sub

        ' Core surfaces.
        Public Shared ReadOnly Ink As Color = Color.FromArgb(11, 12, 10)
        Public Shared ReadOnly Surface As Color = Color.FromArgb(17, 20, 15)
        Public Shared ReadOnly SurfaceRaised As Color = Color.FromArgb(21, 24, 18)
        Public Shared ReadOnly Field As Color = Color.FromArgb(13, 15, 11)

        ' Rules and type.
        Public Shared ReadOnly Border As Color = Color.FromArgb(47, 52, 42)
        Public Shared ReadOnly GridLine As Color = Color.FromArgb(33, 37, 29)
        Public Shared ReadOnly TextPrimary As Color = Color.FromArgb(226, 230, 220)
        Public Shared ReadOnly TextMuted As Color = Color.FromArgb(142, 150, 136)
        Public Shared ReadOnly TextDim As Color = Color.FromArgb(96, 103, 91)

        ' The single signal colour, plus a translucent fill made from it.
        Public Shared ReadOnly Accent As Color = Color.FromArgb(255, 184, 0)
        Public Shared ReadOnly AccentDark As Color = Color.FromArgb(118, 83, 0)
        Public Shared ReadOnly AccentWash As Color = Color.FromArgb(28, 255, 184, 0)
        Public Shared ReadOnly AccentFaint As Color = Color.FromArgb(12, 255, 184, 0)

        ' Fonts. Consolas is a stock Windows font and gives the panel a technical register.
        Public Shared ReadOnly FontFamilyName As String = "Consolas"
        Public Shared ReadOnly FontBody As New Font(FontFamilyName, 9.0F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly FontSmall As New Font(FontFamilyName, 8.0F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly FontTiny As New Font(FontFamilyName, 7.25F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly FontLabel As New Font(FontFamilyName, 8.25F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly FontSection As New Font(FontFamilyName, 9.0F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly FontInput As New Font(FontFamilyName, 9.5F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly FontButton As New Font(FontFamilyName, 8.75F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly FontMetric As New Font(FontFamilyName, 19.0F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly FontMetricSmall As New Font(FontFamilyName, 13.0F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly FontTitle As New Font(FontFamilyName, 18.0F, FontStyle.Bold, GraphicsUnit.Point)

        Public Shared Sub StyleButton(button As Button)
            button.FlatStyle = FlatStyle.Flat
            button.FlatAppearance.BorderSize = 1
            button.FlatAppearance.BorderColor = Accent
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 255, 184, 0)
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(55, 255, 184, 0)
            button.BackColor = Accent
            button.ForeColor = Ink
            button.Font = FontButton
            button.Cursor = Cursors.Hand
            button.UseVisualStyleBackColor = False
            button.TabStop = True
        End Sub

        Public Shared Sub StyleSecondaryButton(button As Button)
            button.FlatStyle = FlatStyle.Flat
            button.FlatAppearance.BorderSize = 1
            button.FlatAppearance.BorderColor = Border
            button.FlatAppearance.MouseOverBackColor = SurfaceRaised
            button.FlatAppearance.MouseDownBackColor = Field
            button.BackColor = Surface
            button.ForeColor = TextPrimary
            button.Font = FontButton
            button.Cursor = Cursors.Hand
            button.UseVisualStyleBackColor = False
        End Sub

        Public Shared Sub StyleInput(control As Control)
            control.BackColor = Field
            control.ForeColor = TextPrimary
            control.Font = FontInput
        End Sub

        Public Shared Sub StyleCombo(combo As ComboBox)
            combo.BackColor = Field
            combo.ForeColor = TextPrimary
            combo.Font = FontBody
            combo.FlatStyle = FlatStyle.Flat
            combo.DropDownStyle = ComboBoxStyle.DropDownList
            combo.IntegralHeight = False
            combo.DropDownHeight = 260
        End Sub

        Public Shared Sub StyleGrid(grid As DataGridView)
            grid.BackgroundColor = Surface
            grid.BorderStyle = BorderStyle.None
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            grid.GridColor = GridLine
            grid.RowHeadersVisible = False
            grid.ColumnHeadersVisible = True
            grid.EnableHeadersVisualStyles = False
            grid.AllowUserToAddRows = False
            grid.AllowUserToDeleteRows = False
            grid.AllowUserToResizeRows = False
            grid.AllowUserToResizeColumns = False
            grid.ReadOnly = True
            grid.MultiSelect = False
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            grid.ColumnHeadersHeight = 26
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            grid.RowTemplate.Height = 26
            grid.DefaultCellStyle.BackColor = Surface
            grid.DefaultCellStyle.ForeColor = TextPrimary
            grid.DefaultCellStyle.SelectionBackColor = SurfaceRaised
            grid.DefaultCellStyle.SelectionForeColor = Accent
            grid.DefaultCellStyle.Font = FontBody
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True
            grid.DefaultCellStyle.Padding = New Padding(6, 4, 6, 4)
            grid.ColumnHeadersDefaultCellStyle.BackColor = Ink
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextMuted
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ink
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextMuted
            grid.ColumnHeadersDefaultCellStyle.Font = FontSmall
            grid.ColumnHeadersDefaultCellStyle.Padding = New Padding(6, 0, 6, 0)
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(19, 22, 17)
        End Sub

        Public Shared Sub StyleReadOnlyTextBox(box As TextBox)
            box.BackColor = Surface
            box.ForeColor = TextPrimary
            box.BorderStyle = BorderStyle.None
            box.Font = FontBody
            box.ReadOnly = True
            box.Multiline = True
            box.ScrollBars = ScrollBars.Vertical
            box.WordWrap = True
            box.TabStop = False
        End Sub

        Public Shared Function WithAlpha(color As Color, alpha As Integer) As Color
            Return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color.R, color.G, color.B)
        End Function
    End Class
End Namespace
