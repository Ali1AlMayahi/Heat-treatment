Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Globalization
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    ''' <summary>
    ''' Draws the ideal-gas Carnot cycle on a PictureBox surface using GDI+ only.
    ''' Isotherms use the amber signal colour; isentropes use a neutral line style.
    ''' </summary>
    Public NotInheritable Class CarnotDiagramRenderer
        Private Sub New()
        End Sub

        Private Class AxisScale
            Public MinValue As Double
            Public MaxValue As Double
            Public StepValue As Double
            Public Ticks As New List(Of Double)()
        End Class

        Private Class PlotGeometry
            Public PlotRect As RectangleF
            Public XAxis As AxisScale
            Public YAxis As AxisScale
            Public Mode As CarnotDiagramMode
        End Class

        Private Class CurveSample
            Public Volume As Double
            Public Pressure As Double
            Public Entropy As Double
            Public Temperature As Double
            Public ProcessIndex As Integer
        End Class

        Private Shared ReadOnly IsothermColor As Color = Theme.Accent
        Private Shared ReadOnly IsentropeColor As Color = Color.FromArgb(189, 195, 182)
        Private Shared ReadOnly PlotBackground As Color = Theme.Ink

        Public Shared Sub Draw(g As Graphics, clientRect As Rectangle, result As CarnotResult,
                               mode As CarnotDiagramMode, cursor As Point)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
            g.Clear(Theme.Surface)

            If clientRect.Width < 240 OrElse clientRect.Height < 220 Then Return

            Using borderPen As New Pen(Theme.Border, 1.0F)
                g.DrawRectangle(borderPen, 0, 0, clientRect.Width - 1, clientRect.Height - 1)
            End Using

            Dim diagramTitle As String = If(mode = CarnotDiagramMode.PressureVolume,
                                            "P–V CARNOT CYCLE", "T–S CARNOT CYCLE")
            Using titleFont As New Font(Theme.FontFamilyName, 10.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, diagramTitle, titleFont, New Rectangle(18, 13, 260, 20),
                                      Theme.TextPrimary, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            End Using
            TextRenderer.DrawText(g, "IDEAL GAS · REVERSIBLE CYCLE", Theme.FontTiny,
                                  New Rectangle(18, 31, 260, 16), Theme.TextDim,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)

            If result Is Nothing OrElse Not result.IsValid OrElse result.States.Count < 4 Then
                DrawInvalidState(g, clientRect, If(result Is Nothing, "No calculation available.", result.ValidationMessage))
                Return
            End If

            Dim header As String = result.Input.WorkingFluid.ToUpperInvariant() +
                                   "  ·  γ " + result.Input.Gamma.ToString("0.###", CultureInfo.InvariantCulture) +
                                   "  ·  R " + result.Input.GasConstantKJkgK.ToString("0.####", CultureInfo.InvariantCulture) +
                                   " kJ/kg·K  ·  m " + result.Input.MassKg.ToString("0.######", CultureInfo.InvariantCulture) + " kg" +
                                   "  ·  " + result.Input.CyclesPerMinute.ToString("0.#", CultureInfo.InvariantCulture) + " cycles/min"
            TextRenderer.DrawText(g, header, Theme.FontTiny,
                                  New Rectangle(290, 16, Math.Max(60, clientRect.Width - 310), 18),
                                  Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)

            Dim geometry As PlotGeometry = BuildGeometry(clientRect, result, mode)
            Dim plot As RectangleF = geometry.PlotRect
            If plot.Width < 80 OrElse plot.Height < 80 Then Return

            Dim plotState As GraphicsState = g.Save()
            g.SetClip(plot)
            Using plotBrush As New SolidBrush(PlotBackground)
                g.FillRectangle(plotBrush, plot)
            End Using
            DrawGrid(g, geometry)
            g.Restore(plotState)

            DrawAxes(g, geometry)
            DrawCycle(g, geometry, result)
            DrawProcessLabels(g, geometry, result)
            DrawStatePoints(g, geometry, result)
            DrawFooter(g, clientRect, geometry, result)

            If cursor <> Point.Empty AndAlso plot.Contains(cursor.X, cursor.Y) Then
                DrawCursorReadout(g, geometry, result, cursor)
            End If
        End Sub

        Public Shared Function GetCursorDescription(clientRect As Rectangle, result As CarnotResult,
                                                     mode As CarnotDiagramMode, location As Point) As String
            If result Is Nothing OrElse Not result.IsValid OrElse result.States.Count < 4 Then Return String.Empty
            Dim geometry As PlotGeometry = BuildGeometry(clientRect, result, mode)
            If Not geometry.PlotRect.Contains(location.X, location.Y) Then Return String.Empty
            Dim samples As List(Of CurveSample) = BuildCurveSamples(result, mode)
            If samples.Count = 0 Then Return String.Empty
            Dim bestDistance As Double = Double.MaxValue
            Dim best As CurveSample = Nothing
            For Each sample As CurveSample In samples
                Dim px As Single = MapX(geometry, sample)
                Dim py As Single = MapY(geometry, sample)
                Dim dx As Double = px - location.X
                Dim dy As Double = py - location.Y
                Dim distance As Double = dx * dx + dy * dy
                If distance < bestDistance Then
                    bestDistance = distance
                    best = sample
                End If
            Next
            If best Is Nothing OrElse bestDistance > 24.0 * 24.0 Then Return String.Empty

            Dim processLabel As String = ProcessName(best.ProcessIndex)
            If mode = CarnotDiagramMode.PressureVolume Then
                Return processLabel + " · V " + FormatVolume(best.Volume) + " m³ · P " +
                       FormatPressure(best.Pressure) + " kPa"
            End If
            Return processLabel + " · S−S₁ " + best.Entropy.ToString("0.0000", CultureInfo.InvariantCulture) +
                   " kJ/K · T " + best.Temperature.ToString("0.0", CultureInfo.InvariantCulture) + " K"
        End Function

        Private Shared Sub DrawInvalidState(g As Graphics, rect As Rectangle, message As String)
            Using panelBrush As New SolidBrush(Theme.Ink)
                g.FillRectangle(panelBrush, New Rectangle(18, 58, rect.Width - 36, rect.Height - 76))
            End Using
            Using dashPen As New Pen(Theme.Border, 1.0F)
                dashPen.DashStyle = DashStyle.Dash
                g.DrawRectangle(dashPen, 18, 58, rect.Width - 37, rect.Height - 77)
            End Using
            TextRenderer.DrawText(g, "VALID INPUT REQUIRED", Theme.FontSection,
                                  New Rectangle(36, 78, rect.Width - 72, 22), Theme.Accent,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, message, Theme.FontBody,
                                  New Rectangle(36, 106, Math.Max(60, rect.Width - 72), 56), Theme.TextMuted,
                                  TextFormatFlags.Left Or TextFormatFlags.WordBreak Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Function BuildGeometry(clientRect As Rectangle, result As CarnotResult,
                                              mode As CarnotDiagramMode) As PlotGeometry
            Dim geometry As New PlotGeometry()
            geometry.Mode = mode
            Dim left As Single = 70.0F
            Dim top As Single = 54.0F
            Dim right As Single = 24.0F
            Dim bottom As Single = 120.0F
            geometry.PlotRect = New RectangleF(left, top,
                                               Math.Max(40.0F, clientRect.Width - left - right),
                                               Math.Max(40.0F, clientRect.Height - top - bottom))

            If mode = CarnotDiagramMode.PressureVolume Then
                Dim v3 As Double = result.State(3).VolumeM3
                Dim p1 As Double = result.State(1).PressureKPa
                geometry.XAxis = BuildAxisScale(0.0, Math.Max(v3 * 1.08, v3 + 1.0E-9), 6)
                geometry.YAxis = BuildAxisScale(0.0, Math.Max(p1 * 1.08, p1 + 1.0E-9), 6)
            Else
                Dim ds As Double = Math.Max(1.0E-9, result.EntropyChangeKJPerK)
                geometry.XAxis = BuildAxisScale(0.0, ds * 1.08, 6)
                geometry.YAxis = BuildAxisScale(0.0, result.Input.HotReservoirK * 1.08, 6)
            End If
            Return geometry
        End Function

        Private Shared Function BuildAxisScale(minimum As Double, maximum As Double,
                                               targetTicks As Integer) As AxisScale
            Dim scale As New AxisScale()
            If Double.IsNaN(minimum) OrElse Double.IsNaN(maximum) OrElse
               Double.IsInfinity(minimum) OrElse Double.IsInfinity(maximum) Then
                scale.MinValue = 0.0
                scale.MaxValue = 1.0
                scale.StepValue = 0.2
            Else
                Dim low As Double = Math.Min(minimum, maximum)
                Dim high As Double = Math.Max(minimum, maximum)
                Dim span As Double = high - low
                If span <= 0.0 Then span = 1.0
                Dim rawStep As Double = span / Math.Max(2, targetTicks)
                Dim magnitude As Double = Math.Pow(10.0, Math.Floor(Math.Log10(rawStep)))
                Dim normalized As Double = rawStep / magnitude
                Dim niceNormalized As Double
                If normalized <= 1.0 Then
                    niceNormalized = 1.0
                ElseIf normalized <= 2.0 Then
                    niceNormalized = 2.0
                ElseIf normalized <= 5.0 Then
                    niceNormalized = 5.0
                Else
                    niceNormalized = 10.0
                End If
                scale.StepValue = niceNormalized * magnitude
                scale.MinValue = Math.Floor(low / scale.StepValue) * scale.StepValue
                scale.MaxValue = Math.Ceiling(high / scale.StepValue) * scale.StepValue
                If scale.MaxValue <= scale.MinValue Then scale.MaxValue = scale.MinValue + scale.StepValue
            End If

            Dim count As Integer = 0
            Dim value As Double = scale.MinValue
            While value <= scale.MaxValue + scale.StepValue * 0.25 AndAlso count < 100
                scale.Ticks.Add(value)
                value += scale.StepValue
                count += 1
            End While
            Return scale
        End Function

        Private Shared Sub DrawGrid(g As Graphics, geometry As PlotGeometry)
            Using gridPen As New Pen(Theme.GridLine, 1.0F)
                For Each value As Double In geometry.XAxis.Ticks
                    Dim x As Single = MapX(geometry, value)
                    g.DrawLine(gridPen, x, geometry.PlotRect.Top, x, geometry.PlotRect.Bottom)
                Next
                For Each value As Double In geometry.YAxis.Ticks
                    Dim y As Single = MapY(geometry, value)
                    g.DrawLine(gridPen, geometry.PlotRect.Left, y, geometry.PlotRect.Right, y)
                Next
            End Using
        End Sub

        Private Shared Sub DrawAxes(g As Graphics, geometry As PlotGeometry)
            Dim plot As RectangleF = geometry.PlotRect
            Using axisPen As New Pen(Theme.TextDim, 1.0F)
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom)
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom)
            End Using

            Using tickPen As New Pen(Theme.Border, 1.0F)
                For Each value As Double In geometry.XAxis.Ticks
                    Dim x As Single = MapX(geometry, value)
                    g.DrawLine(tickPen, x, plot.Bottom, x, plot.Bottom + 4)
                    Dim label As String = FormatAxisValue(value, geometry.Mode, True)
                    TextRenderer.DrawText(g, label, Theme.FontTiny,
                                          New Rectangle(CInt(x) - 42, CInt(plot.Bottom) + 7, 84, 16),
                                          Theme.TextMuted, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
                Next
                For Each value As Double In geometry.YAxis.Ticks
                    Dim y As Single = MapY(geometry, value)
                    g.DrawLine(tickPen, plot.Left - 4, y, plot.Left, y)
                    Dim label As String = FormatAxisValue(value, geometry.Mode, False)
                    TextRenderer.DrawText(g, label, Theme.FontTiny,
                                          New Rectangle(6, CInt(y) - 8, CInt(plot.Left) - 14, 16),
                                          Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                Next
            End Using

            Dim xLabel As String
            Dim yLabel As String
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then
                xLabel = "VOLUME  V  [m³]"
                yLabel = "PRESSURE  P  [kPa]"
            Else
                xLabel = "ENTROPY  S − S₁  [kJ/K]"
                yLabel = "TEMPERATURE  T  [K]"
            End If
            TextRenderer.DrawText(g, xLabel, Theme.FontTiny,
                                  New Rectangle(CInt(plot.Left), CInt(plot.Bottom) + 26,
                                                CInt(plot.Width), 16), Theme.TextMuted,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
            Dim state As GraphicsState = g.Save()
            g.TranslateTransform(15.0F, plot.Top + plot.Height / 2.0F)
            g.RotateTransform(-90.0F)
            Using axisBrush As New SolidBrush(Theme.TextMuted)
                Using axisFormat As New StringFormat()
                    axisFormat.Alignment = StringAlignment.Center
                    axisFormat.LineAlignment = StringAlignment.Center
                    g.DrawString(yLabel, Theme.FontTiny, axisBrush,
                                 New RectangleF(-plot.Height / 2.0F, 0.0F, plot.Height, 16.0F), axisFormat)
                End Using
            End Using
            g.Restore(state)
        End Sub

        Private Shared Sub DrawCycle(g As Graphics, geometry As PlotGeometry, result As CarnotResult)
            Dim samples As List(Of CurveSample) = BuildCurveSamples(result, geometry.Mode)
            Using isothermPen As New Pen(IsothermColor, 2.2F)
                isothermPen.LineJoin = LineJoin.Round
                Using isentropePen As New Pen(IsentropeColor, 1.6F)
                    isentropePen.DashStyle = DashStyle.Dash
                    isentropePen.DashPattern = New Single() {5.0F, 3.0F}
                    For i As Integer = 0 To samples.Count - 2
                        Dim a As CurveSample = samples(i)
                        Dim b As CurveSample = samples(i + 1)
                        If a.ProcessIndex <> b.ProcessIndex Then Continue For
                        Dim pen As Pen = If(IsIsothermalProcess(a.ProcessIndex), isothermPen, isentropePen)
                        g.DrawLine(pen, MapX(geometry, a), MapY(geometry, a),
                                   MapX(geometry, b), MapY(geometry, b))
                    Next
                End Using
            End Using

            DrawArrowheads(g, geometry, result, 0, IsothermColor)
            DrawArrowheads(g, geometry, result, 1, IsentropeColor)
            DrawArrowheads(g, geometry, result, 2, IsothermColor)
            DrawArrowheads(g, geometry, result, 3, IsentropeColor)
        End Sub

        Private Shared Function IsIsothermalProcess(processIndex As Integer) As Boolean
            Return processIndex = 0 OrElse processIndex = 2
        End Function

        Private Shared Function ProcessName(processIndex As Integer) As String
            Select Case processIndex
                Case 0
                    Return "1→2 Isothermal expansion"
                Case 1
                    Return "2→3 Isentropic expansion"
                Case 2
                    Return "3→4 Isothermal compression"
                Case 3
                    Return "4→1 Isentropic compression"
                Case Else
                    Return "Cycle process"
            End Select
        End Function

        Private Shared Function ProcessShortName(processIndex As Integer) As String
            Select Case processIndex
                Case 0
                    Return "1→2  Isothermal expansion"
                Case 1
                    Return "2→3  Isentropic expansion"
                Case 2
                    Return "3→4  Isothermal compression"
                Case 3
                    Return "4→1  Isentropic compression"
                Case Else
                    Return "Cycle"
            End Select
        End Function

        Private Shared Sub DrawArrowheads(g As Graphics, geometry As PlotGeometry, result As CarnotResult,
                                         processIndex As Integer, color As Color)
            Dim samples As List(Of CurveSample) = BuildCurveSamples(result, geometry.Mode)
            Dim processSamples As New List(Of CurveSample)()
            For Each sample As CurveSample In samples
                If sample.ProcessIndex = processIndex Then processSamples.Add(sample)
            Next
            If processSamples.Count < 3 Then Return

            Dim fractions As Single() = New Single() {0.46F, 0.82F}
            For Each fraction As Single In fractions
                Dim index As Integer = CInt(Math.Floor(fraction * (processSamples.Count - 1)))
                index = Math.Max(1, Math.Min(processSamples.Count - 2, index))
                Dim previous As CurveSample = processSamples(index - 1)
                Dim current As CurveSample = processSamples(index)
                Dim nextSample As CurveSample = processSamples(index + 1)
                Dim px As Single = MapX(geometry, current)
                Dim py As Single = MapY(geometry, current)
                Dim dx As Single = MapX(geometry, nextSample) - MapX(geometry, previous)
                Dim dy As Single = MapY(geometry, nextSample) - MapY(geometry, previous)
                Dim length As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
                If length < 0.1F Then Continue For
                dx /= length
                dy /= length
                Dim nx As Single = -dy
                Dim ny As Single = dx
                Dim size As Single = 6.0F
                Dim tip As New PointF(px + dx * size, py + dy * size)
                Dim baseCenter As New PointF(px - dx * 2.0F, py - dy * 2.0F)
                Dim left As New PointF(baseCenter.X + nx * size * 0.6F, baseCenter.Y + ny * size * 0.6F)
                Dim right As New PointF(baseCenter.X - nx * size * 0.6F, baseCenter.Y - ny * size * 0.6F)
                Using brush As New SolidBrush(color)
                    g.FillPolygon(brush, New PointF() {tip, left, right})
                End Using
            Next
        End Sub

        Private Shared Sub DrawProcessLabels(g As Graphics, geometry As PlotGeometry, result As CarnotResult)
            Dim plot As RectangleF = geometry.PlotRect
            Dim midProcess0 As PointF = MidpointOnCurve(result, geometry, 0)
            Dim midProcess1 As PointF = MidpointOnCurve(result, geometry, 1)
            Dim midProcess2 As PointF = MidpointOnCurve(result, geometry, 2)
            Dim midProcess3 As PointF = MidpointOnCurve(result, geometry, 3)

            Dim label0 As New PointF(
                Math.Max(plot.Left + 6.0F, Math.Min(plot.Right - 166.0F, midProcess0.X - 50.0F)),
                Math.Max(plot.Top + 8.0F, Math.Min(plot.Bottom - 24.0F, midProcess0.Y - 34.0F)))
            Dim label1 As New PointF(
                Math.Max(plot.Left + 6.0F, Math.Min(plot.Right - 166.0F, midProcess1.X + 18.0F)),
                Math.Max(plot.Top + 8.0F, Math.Min(plot.Bottom - 24.0F, midProcess1.Y - 18.0F)))
            Dim label2 As New PointF(
                Math.Max(plot.Left + 6.0F, Math.Min(plot.Right - 166.0F, midProcess2.X - 70.0F)),
                Math.Max(plot.Top + 8.0F, Math.Min(plot.Bottom - 24.0F, midProcess2.Y + 18.0F)))
            Dim label3 As New PointF(
                Math.Max(plot.Left + 6.0F, Math.Min(plot.Right - 166.0F, midProcess3.X - 168.0F)),
                Math.Max(plot.Top + 8.0F, Math.Min(plot.Bottom - 24.0F, midProcess3.Y + 20.0F)))

            DrawProcessCallout(g, ProcessShortName(0), midProcess0, label0, IsothermColor)
            DrawProcessCallout(g, ProcessShortName(1), midProcess1, label1, IsentropeColor)
            DrawProcessCallout(g, ProcessShortName(2), midProcess2, label2, IsothermColor)
            DrawProcessCallout(g, ProcessShortName(3), midProcess3, label3, IsentropeColor)
        End Sub

        Private Shared Sub DrawProcessCallout(g As Graphics, text As String, anchor As PointF,
                                             labelPosition As PointF, color As Color)
            Dim textSize As Size = TextRenderer.MeasureText(text, Theme.FontTiny)
            Dim rect As New RectangleF(labelPosition.X, labelPosition.Y, textSize.Width + 10.0F, 17.0F)
            Using background As New SolidBrush(Color.FromArgb(224, Theme.Surface))
                g.FillRectangle(background, rect)
            End Using
            Using borderPen As New Pen(Theme.Border, 1.0F)
                g.DrawRectangle(borderPen, rect.X, rect.Y, rect.Width, rect.Height)
            End Using
            Using leaderPen As New Pen(Color.FromArgb(140, color), 1.0F)
                g.DrawLine(leaderPen, anchor, New PointF(rect.X + 3.0F, rect.Y + 3.0F))
            End Using
            TextRenderer.DrawText(g, text, Theme.FontTiny,
                                  New Rectangle(CInt(rect.X + 5.0F), CInt(rect.Y + 1.0F), textSize.Width + 2, 15),
                                  color, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawStatePoints(g As Graphics, geometry As PlotGeometry, result As CarnotResult)
            For index As Integer = 1 To 4
                Dim state As CarnotState = result.State(index)
                If state Is Nothing Then Continue For
                Dim point As New PointF(MapX(geometry, state), MapY(geometry, state))
                Using outer As New SolidBrush(Theme.Ink)
                    g.FillEllipse(outer, point.X - 5.5F, point.Y - 5.5F, 11.0F, 11.0F)
                End Using
                Using ring As New Pen(Theme.Accent, 2.0F)
                    g.DrawEllipse(ring, point.X - 4.5F, point.Y - 4.5F, 9.0F, 9.0F)
                End Using
                Using inner As New SolidBrush(Theme.Accent)
                    g.FillEllipse(inner, point.X - 1.7F, point.Y - 1.7F, 3.4F, 3.4F)
                End Using
                Dim offset As New PointF(8.0F, -18.0F)
                Select Case index
                    Case 1
                        offset = New PointF(-18.0F, -18.0F)
                    Case 2
                        offset = New PointF(8.0F, -18.0F)
                    Case 3
                        offset = New PointF(8.0F, 5.0F)
                    Case 4
                        offset = New PointF(-20.0F, 5.0F)
                End Select
                Using labelBrush As New SolidBrush(Theme.TextPrimary)
                    g.DrawString(index.ToString(CultureInfo.InvariantCulture), Theme.FontBody, labelBrush,
                                 point.X + offset.X, point.Y + offset.Y)
                End Using
            Next
        End Sub

        Private Shared Sub DrawFooter(g As Graphics, clientRect As Rectangle, geometry As PlotGeometry,
                                      result As CarnotResult)
            Dim footerTop As Integer = clientRect.Height - 58
            Using rulePen As New Pen(Theme.Border, 1.0F)
                g.DrawLine(rulePen, 18, footerTop, clientRect.Width - 18, footerTop)
            End Using
            TextRenderer.DrawText(g, "STATE READOUT", Theme.FontTiny,
                                  New Rectangle(18, footerTop + 5, 140, 14), Theme.TextDim,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)

            Dim columnWidth As Integer = Math.Max(110, (clientRect.Width - 36) \ 4)
            For index As Integer = 1 To 4
                Dim state As CarnotState = result.State(index)
                If state Is Nothing Then Continue For
                Dim x As Integer = 18 + (index - 1) * columnWidth
                Dim line1 As String = index.ToString(CultureInfo.InvariantCulture) + "   T " +
                                      state.TemperatureK.ToString("0.0", CultureInfo.InvariantCulture) + " K"
                Dim line2 As String
                If geometry.Mode = CarnotDiagramMode.PressureVolume Then
                    line2 = "P " + FormatPressure(state.PressureKPa) + " kPa   V " + FormatVolume(state.VolumeM3) + " m³"
                Else
                    line2 = "S−S₁ " + state.EntropyKJPerK.ToString("0.0000", CultureInfo.InvariantCulture) + " kJ/K"
                End If
                TextRenderer.DrawText(g, line1, Theme.FontTiny,
                                      New Rectangle(x, footerTop + 20, columnWidth - 4, 14),
                                      Theme.Accent, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
                TextRenderer.DrawText(g, line2, Theme.FontTiny,
                                      New Rectangle(x, footerTop + 34, columnWidth - 4, 14),
                                      Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            Next
        End Sub

        Private Shared Sub DrawCursorReadout(g As Graphics, geometry As PlotGeometry, result As CarnotResult,
                                             cursor As Point)
            Dim samples As List(Of CurveSample) = BuildCurveSamples(result, geometry.Mode)
            Dim bestDistance As Double = Double.MaxValue
            Dim best As CurveSample = Nothing
            For Each sample As CurveSample In samples
                Dim px As Single = MapX(geometry, sample)
                Dim py As Single = MapY(geometry, sample)
                Dim dx As Double = px - cursor.X
                Dim dy As Double = py - cursor.Y
                Dim distance As Double = dx * dx + dy * dy
                If distance < bestDistance Then
                    bestDistance = distance
                    best = sample
                End If
            Next
            If best Is Nothing Then Return

            Using crossPen As New Pen(Color.FromArgb(120, Theme.Accent), 1.0F)
                crossPen.DashStyle = DashStyle.Dot
                g.DrawLine(crossPen, geometry.PlotRect.Left, cursor.Y, geometry.PlotRect.Right, cursor.Y)
                g.DrawLine(crossPen, cursor.X, geometry.PlotRect.Top, cursor.X, geometry.PlotRect.Bottom)
            End Using
            Dim text As String = ProcessName(best.ProcessIndex)
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then
                text += "  ·  V " + FormatVolume(best.Volume) + " m³  ·  P " + FormatPressure(best.Pressure) + " kPa"
            Else
                text += "  ·  S−S₁ " + best.Entropy.ToString("0.0000", CultureInfo.InvariantCulture) +
                        " kJ/K  ·  T " + best.Temperature.ToString("0.0", CultureInfo.InvariantCulture) + " K"
            End If
            Dim size As Size = TextRenderer.MeasureText(text, Theme.FontTiny)
            Dim x As Integer = Math.Min(cursor.X + 14, CInt(geometry.PlotRect.Right) - size.Width - 16)
            x = Math.Max(CInt(geometry.PlotRect.Left) + 8, x)
            Dim y As Integer = Math.Max(CInt(geometry.PlotRect.Top) + 8, cursor.Y - 30)
            Dim box As New Rectangle(x, y, size.Width + 12, 22)
            Using background As New SolidBrush(Color.FromArgb(240, Theme.Ink))
                g.FillRectangle(background, box)
            End Using
            Using borderPen As New Pen(Theme.Accent, 1.0F)
                g.DrawRectangle(borderPen, box)
            End Using
            TextRenderer.DrawText(g, text, Theme.FontTiny,
                                  New Rectangle(box.X + 6, box.Y + 3, box.Width - 10, 16),
                                  Theme.TextPrimary, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Function BuildCurveSamples(result As CarnotResult, mode As CarnotDiagramMode) As List(Of CurveSample)
            Dim samples As New List(Of CurveSample)()
            If result Is Nothing OrElse Not result.IsValid Then Return samples
            Dim state1 As CarnotState = result.State(1)
            Dim state2 As CarnotState = result.State(2)
            Dim state3 As CarnotState = result.State(3)
            Dim state4 As CarnotState = result.State(4)
            If state1 Is Nothing OrElse state2 Is Nothing OrElse state3 Is Nothing OrElse state4 Is Nothing Then Return samples

            Dim mass As Double = result.Input.MassKg
            Dim gasConstant As Double = result.Input.GasConstantKJkgK
            Dim gamma As Double = result.Input.Gamma
            Dim segments As Integer = 72

            If mode = CarnotDiagramMode.PressureVolume Then
                For i As Integer = 0 To segments
                    Dim f As Double = i / CDbl(segments)
                    Dim v As Double = state1.VolumeM3 + (state2.VolumeM3 - state1.VolumeM3) * f
                    Dim p As Double = mass * gasConstant * state1.TemperatureK / v
                    samples.Add(New CurveSample With {.Volume = v, .Pressure = p, .ProcessIndex = 0})
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    Dim v As Double = state2.VolumeM3 + (state3.VolumeM3 - state2.VolumeM3) * f
                    Dim p As Double = state2.PressureKPa * Math.Pow(state2.VolumeM3 / v, gamma)
                    samples.Add(New CurveSample With {.Volume = v, .Pressure = p, .ProcessIndex = 1})
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    Dim v As Double = state3.VolumeM3 + (state4.VolumeM3 - state3.VolumeM3) * f
                    Dim p As Double = mass * gasConstant * state3.TemperatureK / v
                    samples.Add(New CurveSample With {.Volume = v, .Pressure = p, .ProcessIndex = 2})
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    Dim v As Double = state4.VolumeM3 + (state1.VolumeM3 - state4.VolumeM3) * f
                    Dim p As Double = state4.PressureKPa * Math.Pow(state4.VolumeM3 / v, gamma)
                    samples.Add(New CurveSample With {.Volume = v, .Pressure = p, .ProcessIndex = 3})
                Next
            Else
                For i As Integer = 0 To segments
                    Dim f As Double = i / CDbl(segments)
                    samples.Add(New CurveSample With {
                        .Entropy = state1.EntropyKJPerK + (state2.EntropyKJPerK - state1.EntropyKJPerK) * f,
                        .Temperature = state1.TemperatureK,
                        .ProcessIndex = 0
                    })
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    samples.Add(New CurveSample With {
                        .Entropy = state2.EntropyKJPerK,
                        .Temperature = state2.TemperatureK + (state3.TemperatureK - state2.TemperatureK) * f,
                        .ProcessIndex = 1
                    })
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    samples.Add(New CurveSample With {
                        .Entropy = state3.EntropyKJPerK + (state4.EntropyKJPerK - state3.EntropyKJPerK) * f,
                        .Temperature = state3.TemperatureK,
                        .ProcessIndex = 2
                    })
                Next
                For i As Integer = 1 To segments
                    Dim f As Double = i / CDbl(segments)
                    samples.Add(New CurveSample With {
                        .Entropy = state4.EntropyKJPerK,
                        .Temperature = state4.TemperatureK + (state1.TemperatureK - state4.TemperatureK) * f,
                        .ProcessIndex = 3
                    })
                Next
            End If

            Return samples
        End Function

        Private Shared Function MidpointOnCurve(result As CarnotResult, geometry As PlotGeometry,
                                                processIndex As Integer) As PointF
            Dim state1 As CarnotState = result.State(1)
            Dim state2 As CarnotState = result.State(2)
            Dim state3 As CarnotState = result.State(3)
            Dim state4 As CarnotState = result.State(4)

            If geometry.Mode = CarnotDiagramMode.PressureVolume Then
                Dim v As Double
                Dim p As Double
                Select Case processIndex
                    Case 0
                        v = (state1.VolumeM3 + state2.VolumeM3) / 2.0
                        p = result.Input.MassKg * result.Input.GasConstantKJkgK * state1.TemperatureK / v
                    Case 1
                        v = (state2.VolumeM3 + state3.VolumeM3) / 2.0
                        p = state2.PressureKPa * Math.Pow(state2.VolumeM3 / v, result.Input.Gamma)
                    Case 2
                        v = (state3.VolumeM3 + state4.VolumeM3) / 2.0
                        p = result.Input.MassKg * result.Input.GasConstantKJkgK * state3.TemperatureK / v
                    Case Else
                        v = (state4.VolumeM3 + state1.VolumeM3) / 2.0
                        p = state4.PressureKPa * Math.Pow(state4.VolumeM3 / v, result.Input.Gamma)
                End Select
                Return New PointF(MapX(geometry, v), MapY(geometry, p))
            Else
                Dim s As Double
                Dim t As Double
                Select Case processIndex
                    Case 0
                        s = (state1.EntropyKJPerK + state2.EntropyKJPerK) / 2.0
                        t = state1.TemperatureK
                    Case 1
                        s = state2.EntropyKJPerK
                        t = (state2.TemperatureK + state3.TemperatureK) / 2.0
                    Case 2
                        s = (state3.EntropyKJPerK + state4.EntropyKJPerK) / 2.0
                        t = state3.TemperatureK
                    Case Else
                        s = state4.EntropyKJPerK
                        t = (state4.TemperatureK + state1.TemperatureK) / 2.0
                End Select
                Return New PointF(MapX(geometry, s), MapY(geometry, t))
            End If
        End Function

        Private Shared Function MapX(geometry As PlotGeometry, volume As Double) As Single
            Dim span As Double = geometry.XAxis.MaxValue - geometry.XAxis.MinValue
            If Math.Abs(span) < 1.0E-12 Then Return geometry.PlotRect.Left
            Dim normalized As Double = (volume - geometry.XAxis.MinValue) / span
            Return CSng(geometry.PlotRect.Left + normalized * geometry.PlotRect.Width)
        End Function

        Private Shared Function MapY(geometry As PlotGeometry, pressure As Double) As Single
            Dim span As Double = geometry.YAxis.MaxValue - geometry.YAxis.MinValue
            If Math.Abs(span) < 1.0E-12 Then Return geometry.PlotRect.Bottom
            Dim normalized As Double = (pressure - geometry.YAxis.MinValue) / span
            Return CSng(geometry.PlotRect.Bottom - normalized * geometry.PlotRect.Height)
        End Function

        Private Shared Function MapX(geometry As PlotGeometry, sample As CurveSample) As Single
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then Return MapX(geometry, sample.Volume)
            Return MapX(geometry, sample.Entropy)
        End Function

        Private Shared Function MapY(geometry As PlotGeometry, sample As CurveSample) As Single
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then Return MapY(geometry, sample.Pressure)
            Return MapY(geometry, sample.Temperature)
        End Function

        Private Shared Function MapX(geometry As PlotGeometry, state As CarnotState) As Single
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then Return MapX(geometry, state.VolumeM3)
            Return MapX(geometry, state.EntropyKJPerK)
        End Function

        Private Shared Function MapY(geometry As PlotGeometry, state As CarnotState) As Single
            If geometry.Mode = CarnotDiagramMode.PressureVolume Then Return MapY(geometry, state.PressureKPa)
            Return MapY(geometry, state.TemperatureK)
        End Function

        Private Shared Function FormatAxisValue(value As Double, mode As CarnotDiagramMode, xAxis As Boolean) As String
            If Math.Abs(value) < 1.0E-12 Then Return "0"
            If mode = CarnotDiagramMode.PressureVolume Then
                If xAxis Then Return value.ToString("0.####", CultureInfo.InvariantCulture)
                Return value.ToString("0.#", CultureInfo.InvariantCulture)
            End If
            If xAxis Then Return value.ToString("0.0000", CultureInfo.InvariantCulture)
            Return value.ToString("0", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatVolume(value As Double) As String
            Return value.ToString("0.#####", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatPressure(value As Double) As String
            If value >= 100.0 Then Return value.ToString("0.0", CultureInfo.InvariantCulture)
            If value >= 10.0 Then Return value.ToString("0.00", CultureInfo.InvariantCulture)
            Return value.ToString("0.000", CultureInfo.InvariantCulture)
        End Function
    End Class
End Namespace
