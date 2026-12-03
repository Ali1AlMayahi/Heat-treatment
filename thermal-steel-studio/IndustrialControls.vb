Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    ''' <summary>
    ''' A flat, hairline-bordered section container. It deliberately replaces the
    ''' system-themed GroupBox chrome with the instrument-panel surface.
    ''' </summary>
    Friend Class IndustrialGroupBox
        Inherits GroupBox

        Public Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Surface
            ForeColor = Theme.TextPrimary
            Font = Theme.FontSection
            Padding = New Padding(12, 30, 12, 12)
            TabStop = False
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            ' Do not call the base painter: the native themed border is replaced.
            e.Graphics.Clear(BackColor)
            If Width < 2 OrElse Height < 2 Then Return
            Using borderPen As New Pen(Theme.Border, 1.0F)
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1)
            End Using

            Using accentBrush As New SolidBrush(Theme.Accent)
                e.Graphics.FillRectangle(accentBrush, 11, 10, 3, 11)
            End Using

            Dim titleRect As New Rectangle(21, 6, Math.Max(10, Width - 33), 20)
            TextRenderer.DrawText(e.Graphics, Text, Font, titleRect, Theme.TextPrimary,
                                  TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or
                                  TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis)
        End Sub

        Protected Overrides Sub OnTextChanged(e As EventArgs)
            MyBase.OnTextChanged(e)
            Invalidate()
        End Sub
    End Class

    ''' <summary>
    ''' Owner-drawn tab strip with a dark surface and an amber active rule.
    ''' The tab pages themselves are filled by dark panels, keeping the content area on-theme.
    ''' </summary>
    Friend Class IndustrialTabControl
        Inherits TabControl

        Private Const WmEraseBackground As Integer = &H14

        Public Sub New()
            SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            DrawMode = TabDrawMode.OwnerDrawFixed
            SizeMode = TabSizeMode.Fixed
            Appearance = TabAppearance.FlatButtons
            ItemSize = New Size(360, 42)
            Padding = New Point(18, 7)
            BackColor = Theme.Ink
            ForeColor = Theme.TextPrimary
            Font = Theme.FontSection
            AddHandler DrawItem, AddressOf DrawTab
        End Sub

        Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
            ' The native tab strip otherwise paints a light system background.
            e.Graphics.Clear(Theme.Ink)
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            If m.Msg = WmEraseBackground Then
                If m.WParam <> IntPtr.Zero Then
                    Using g As Graphics = Graphics.FromHdc(m.WParam)
                        g.Clear(Theme.Ink)
                    End Using
                End If
                m.Result = New IntPtr(1)
                Return
            End If
            MyBase.WndProc(m)
        End Sub

        Private Sub DrawTab(sender As Object, e As DrawItemEventArgs)
            Dim page As TabPage = TabPages(e.Index)
            Dim selected As Boolean = (SelectedIndex = e.Index)

            Using background As New SolidBrush(If(selected, Theme.Surface, Theme.Ink))
                e.Graphics.FillRectangle(background, e.Bounds)
            End Using

            Using rulePen As New Pen(If(selected, Theme.Accent, Theme.Border), 1.0F)
                e.Graphics.DrawLine(rulePen, e.Bounds.Left, e.Bounds.Bottom - 1,
                                    e.Bounds.Right, e.Bounds.Bottom - 1)
                If Not selected Then
                    e.Graphics.DrawLine(rulePen, e.Bounds.Right - 1, e.Bounds.Top + 9,
                                        e.Bounds.Right - 1, e.Bounds.Bottom - 9)
                End If
            End Using

            If selected Then
                Using accentBrush As New SolidBrush(Theme.Accent)
                    e.Graphics.FillRectangle(accentBrush, e.Bounds.Left, e.Bounds.Top + 1,
                                             e.Bounds.Width, 2)
                End Using
            End If

            Dim numberRect As New Rectangle(e.Bounds.Left + 16, e.Bounds.Top, 26, e.Bounds.Height)
            Dim textRect As New Rectangle(e.Bounds.Left + 46, e.Bounds.Top, e.Bounds.Width - 58,
                                          e.Bounds.Height)
            TextRenderer.DrawText(e.Graphics, (e.Index + 1).ToString("00"), Theme.FontSmall,
                                  numberRect, If(selected, Theme.Accent, Theme.TextDim),
                                  TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or
                                  TextFormatFlags.NoPadding)
            TextRenderer.DrawText(e.Graphics, page.Text, Theme.FontSection, textRect,
                                  If(selected, Theme.TextPrimary, Theme.TextMuted),
                                  TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or
                                  TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis)
        End Sub
    End Class

    ''' <summary>
    ''' Compact readout tile used for the headline result in each workspace.
    ''' </summary>
    Friend Class MetricTile
        Inherits Panel

        Private _caption As String = String.Empty
        Private _valueText As String = "—"
        Private _unitText As String = String.Empty
        Private _accent As Boolean = False

        Public Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            BackColor = Theme.Surface
            ForeColor = Theme.TextPrimary
            Margin = New Padding(0)
            TabStop = False
        End Sub

        Public Property Caption As String
            Get
                Return _caption
            End Get
            Set(value As String)
                _caption = If(value, String.Empty)
                Invalidate()
            End Set
        End Property

        Public Property ValueText As String
            Get
                Return _valueText
            End Get
            Set(value As String)
                _valueText = If(value, "—")
                Invalidate()
            End Set
        End Property

        Public Property UnitText As String
            Get
                Return _unitText
            End Get
            Set(value As String)
                _unitText = If(value, String.Empty)
                Invalidate()
            End Set
        End Property

        Public Property Accent As Boolean
            Get
                Return _accent
            End Get
            Set(value As Boolean)
                _accent = value
                Invalidate()
            End Set
        End Property

        Public Sub SetReadout(captionText As String, valueText As String, unitText As String, useAccent As Boolean)
            _caption = captionText
            _valueText = valueText
            _unitText = unitText
            _accent = useAccent
            Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            e.Graphics.Clear(Theme.Surface)
            If Width < 2 OrElse Height < 2 Then Return
            Using borderPen As New Pen(Theme.Border, 1.0F)
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1)
            End Using

            Dim unitWidth As Integer = 0
            If Not String.IsNullOrEmpty(_unitText) Then
                Dim unitSize As Size = TextRenderer.MeasureText(_unitText, Theme.FontSmall)
                unitWidth = unitSize.Width + 10
                Dim unitRect As New Rectangle(Math.Max(10, Width - unitSize.Width - 11), 8,
                                              unitSize.Width + 1, 18)
                TextRenderer.DrawText(e.Graphics, _unitText, Theme.FontSmall, unitRect,
                                      Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
            End If

            Dim captionRect As New Rectangle(11, 8, Math.Max(10, Width - 22 - unitWidth), 18)
            TextRenderer.DrawText(e.Graphics, _caption.ToUpperInvariant(), Theme.FontTiny, captionRect,
                                  Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)

            Dim valueRect As New Rectangle(10, Height - 38, Math.Max(10, Width - 20), 30)
            TextRenderer.DrawText(e.Graphics, _valueText, Theme.FontMetricSmall, valueRect,
                                  If(_accent, Theme.Accent, Theme.TextPrimary),
                                  TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or
                                  TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis)
        End Sub
    End Class

    ''' <summary>
    ''' A PictureBox that enables double buffering for the custom GDI+ plots.
    ''' </summary>
    Friend Class BufferedPictureBox
        Inherits PictureBox

        Public Sub New()
            SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.AllPaintingInWmPaint, True)
            UpdateStyles()
        End Sub
    End Class

    ''' <summary>
    ''' One-pixel rule used to separate header, status and content zones.
    ''' </summary>
    Friend Class RulePanel
        Inherits Panel

        Public Property RuleColor As Color = Theme.Border

        Public Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer, True)
            BackColor = Theme.Ink
            Height = 1
            TabStop = False
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            e.Graphics.Clear(BackColor)
            Using pen As New Pen(RuleColor, 1.0F)
                e.Graphics.DrawLine(pen, 0, 0, Width, 0)
            End Using
        End Sub
    End Class
End Namespace
