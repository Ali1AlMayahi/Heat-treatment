Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Globalization
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    ''' <summary>
    ''' Draws either the simplified Fe-Fe3C phase diagram or a qualitative
    ''' temperature-time heat-treatment cycle for the current steel inputs.
    ''' </summary>
    Public NotInheritable Class SteelDiagramRenderer
        Private Sub New()
        End Sub

        Private Shared ReadOnly PlotBackground As Color = Theme.Ink
        Private Shared ReadOnly PhaseLine As Color = Color.FromArgb(174, 181, 168)
        Private Shared ReadOnly MutedCurve As Color = Color.FromArgb(90, 96, 85)
        Private Shared ReadOnly RapidCurve As Color = Color.FromArgb(120, 127, 113)

        Public Shared Sub Draw(g As Graphics, clientRect As Rectangle, result As SteelResult,
                               mode As SteelDiagramMode)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
            g.Clear(Theme.Surface)

            If clientRect.Width < 260 OrElse clientRect.Height < 240 Then Return

            Using borderPen As New Pen(Theme.Border, 1.0F)
                g.DrawRectangle(borderPen, 0, 0, clientRect.Width - 1, clientRect.Height - 1)
            End Using

            Dim title As String = If(mode = SteelDiagramMode.PhaseDiagram,
                                     "Fe–Fe₃C PHASE DIAGRAM", "TEMPERATURE–TIME CYCLE")
            Using titleFont As New Font(Theme.FontFamilyName, 10.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, title, titleFont, New Rectangle(18, 13, 300, 20),
                                      Theme.TextPrimary, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            End Using
            TextRenderer.DrawText(g, "PLAIN CARBON STEEL · SIMPLIFIED EQUILIBRIUM REFERENCE", Theme.FontTiny,
                                  New Rectangle(18, 31, 380, 16), Theme.TextDim,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)

            If result Is Nothing OrElse Not result.IsValid Then
                DrawInvalidState(g, clientRect, If(result Is Nothing, "No metallurgical calculation available.", result.ValidationMessage))
                Return
            End If

            Dim header As String = result.Input.CarbonWtPct.ToString("0.###", CultureInfo.InvariantCulture) +
                                   " wt% C  ·  " + result.AlloyCategory +
                                   "  ·  A1 723 °C  ·  " + result.UpperCriticalLabel + " " +
                                   If(result.UpperCriticalC.HasValue,
                                      result.UpperCriticalC.Value.ToString("0", CultureInfo.InvariantCulture) + " °C",
                                      "n/a")
            TextRenderer.DrawText(g, header, Theme.FontTiny,
                                  New Rectangle(310, 16, Math.Max(60, clientRect.Width - 328), 18),
                                  Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)

            If mode = SteelDiagramMode.PhaseDiagram Then
                DrawPhaseDiagram(g, clientRect, result)
            Else
                DrawTimeTemperatureCycle(g, clientRect, result)
            End If
        End Sub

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

        ' ---------------------------------------------------------------------
        ' Fe-Fe3C phase diagram
        ' ---------------------------------------------------------------------
        Private Shared Sub DrawPhaseDiagram(g As Graphics, clientRect As Rectangle, result As SteelResult)
            Dim plot As New RectangleF(62.0F, 56.0F, clientRect.Width - 86.0F, clientRect.Height - 172.0F)
            If plot.Width < 100.0F OrElse plot.Height < 100.0F Then Return

            Dim plotState As GraphicsState = g.Save()
            g.SetClip(plot)
            Using background As New SolidBrush(PlotBackground)
                g.FillRectangle(background, plot)
            End Using
            DrawPhaseGrid(g, plot)
            DrawHeatTreatmentEnvelopes(g, plot)
            DrawPhaseBoundaries(g, plot)
            g.Restore(plotState)

            DrawPhaseAxes(g, plot)
            DrawPhaseRegionLabels(g, plot)
            DrawCriticalLabels(g, plot)
            DrawTreatmentLabels(g, plot)
            DrawPhaseMarker(g, plot, result)
            DrawPhaseFooter(g, clientRect, result)
        End Sub

        Private Shared Sub DrawPhaseGrid(g As Graphics, plot As RectangleF)
            Using gridPen As New Pen(Theme.GridLine, 1.0F)
                For c As Integer = 0 To 6
                    Dim x As Single = MapCarbon(plot, c)
                    g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom)
                Next
                For t As Integer = 0 To 1600 Step 200
                    Dim y As Single = MapTemperature(plot, t)
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y)
                Next
            End Using
        End Sub

        Private Shared Sub DrawPhaseAxes(g As Graphics, plot As RectangleF)
            Using axisPen As New Pen(Theme.TextDim, 1.0F)
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom)
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom)
            End Using

            Using tickPen As New Pen(Theme.Border, 1.0F)
                For c As Integer = 0 To 6
                    Dim x As Single = MapCarbon(plot, c)
                    g.DrawLine(tickPen, x, plot.Bottom, x, plot.Bottom + 4)
                    TextRenderer.DrawText(g, c.ToString(CultureInfo.InvariantCulture), Theme.FontTiny,
                                          New Rectangle(CInt(x) - 18, CInt(plot.Bottom) + 7, 36, 15),
                                          Theme.TextMuted, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
                Next
                Dim x667 As Single = MapCarbon(plot, 6.67)
                g.DrawLine(tickPen, x667, plot.Bottom, x667, plot.Bottom + 4)
                TextRenderer.DrawText(g, "6.67", Theme.FontTiny,
                                      New Rectangle(CInt(x667) - 22, CInt(plot.Bottom) + 7, 44, 15),
                                      Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                For t As Integer = 0 To 1600 Step 200
                    Dim y As Single = MapTemperature(plot, t)
                    g.DrawLine(tickPen, plot.Left - 4, y, plot.Left, y)
                    TextRenderer.DrawText(g, t.ToString(CultureInfo.InvariantCulture), Theme.FontTiny,
                                          New Rectangle(4, CInt(y) - 8, CInt(plot.Left) - 12, 16),
                                          Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                Next
            End Using

            TextRenderer.DrawText(g, "CARBON CONTENT  [wt% C]", Theme.FontTiny,
                                  New Rectangle(CInt(plot.Left), CInt(plot.Bottom) + 27, CInt(plot.Width), 16),
                                  Theme.TextMuted, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
            Dim state As GraphicsState = g.Save()
            g.TranslateTransform(15.0F, plot.Top + plot.Height / 2.0F)
            g.RotateTransform(-90.0F)
            Using axisBrush As New SolidBrush(Theme.TextMuted)
                Using axisFormat As New StringFormat()
                    axisFormat.Alignment = StringAlignment.Center
                    axisFormat.LineAlignment = StringAlignment.Center
                    g.DrawString("TEMPERATURE  [°C]", Theme.FontTiny, axisBrush,
                                 New RectangleF(-plot.Height / 2.0F, 0.0F, plot.Height, 16.0F), axisFormat)
                End Using
            End Using
            g.Restore(state)
        End Sub

        Private Shared Sub DrawHeatTreatmentEnvelopes(g As Graphics, plot As RectangleF)
            ' The upper envelope is the normalising/hardening region above A3 or Acm.
            Dim upperPolygon As New List(Of PointF)()
            Dim lowerPolygon As New List(Of PointF)()
            For pointIndex As Integer = 0 To 100
                Dim carbon As Double = 2.0 * pointIndex / 100.0
                Dim upper As Double? = SteelMetallurgy.UpperCriticalTemperature(carbon)
                If Not upper.HasValue Then Continue For
                lowerPolygon.Add(New PointF(MapCarbon(plot, carbon), MapTemperature(plot, upper.Value + 30.0)))
                upperPolygon.Add(New PointF(MapCarbon(plot, carbon), MapTemperature(plot, upper.Value + 55.0)))
            Next
            If lowerPolygon.Count > 1 Then
                Dim polygon As New List(Of PointF)()
                polygon.AddRange(upperPolygon)
                For i As Integer = lowerPolygon.Count - 1 To 0 Step -1
                    polygon.Add(lowerPolygon(i))
                Next
                Using fillBrush As New SolidBrush(Color.FromArgb(20, Theme.Accent))
                    g.FillPolygon(fillBrush, polygon.ToArray())
                End Using
                Using boundaryPen As New Pen(Color.FromArgb(92, Theme.Accent), 1.0F)
                    boundaryPen.DashStyle = DashStyle.Dash
                    For i As Integer = 0 To lowerPolygon.Count - 2
                        g.DrawLine(boundaryPen, lowerPolygon(i), lowerPolygon(i + 1))
                        g.DrawLine(boundaryPen, upperPolygon(i), upperPolygon(i + 1))
                    Next
                End Using
            End If

            ' Spheroidising sits just below A1, mainly for high-carbon steel.
            Dim spheroidRect As New RectangleF(MapCarbon(plot, 0.6F),
                                               MapTemperature(plot, 713.0F),
                                               MapCarbon(plot, 2.0F) - MapCarbon(plot, 0.6F),
                                               MapTemperature(plot, 693.0F) - MapTemperature(plot, 713.0F))
            Using fillBrush As New SolidBrush(Color.FromArgb(26, Theme.Accent))
                g.FillRectangle(fillBrush, spheroidRect)
            End Using
        End Sub

        Private Shared Sub DrawPhaseBoundaries(g As Graphics, plot As RectangleF)
            Using phasePen As New Pen(PhaseLine, 1.4F)
                ' A1 eutectoid line.
                g.DrawLine(phasePen, MapCarbon(plot, 0), MapTemperature(plot, 723),
                           MapCarbon(plot, 6.67), MapTemperature(plot, 723))
                ' A3 and Acm.
                g.DrawLine(phasePen, MapCarbon(plot, 0), MapTemperature(plot, 911),
                           MapCarbon(plot, 0.8), MapTemperature(plot, 723))
                g.DrawLine(phasePen, MapCarbon(plot, 0.8), MapTemperature(plot, 723),
                           MapCarbon(plot, 2.0), MapTemperature(plot, 1147))
                ' Eutectic line and steel/cast-iron boundary.
                g.DrawLine(phasePen, MapCarbon(plot, 2.0), MapTemperature(plot, 1147),
                           MapCarbon(plot, 6.67), MapTemperature(plot, 1147))
                ' Simplified liquidus branches.
                g.DrawLine(phasePen, MapCarbon(plot, 0), MapTemperature(plot, 1538),
                           MapCarbon(plot, 4.3), MapTemperature(plot, 1147))
                g.DrawLine(phasePen, MapCarbon(plot, 4.3), MapTemperature(plot, 1147),
                           MapCarbon(plot, 6.67), MapTemperature(plot, 1250))
                ' Solvus / eutectoid composition references.
                g.DrawLine(phasePen, MapCarbon(plot, 0.8), MapTemperature(plot, 723),
                           MapCarbon(plot, 0.8), MapTemperature(plot, 0))
            End Using

            Using boundaryPen As New Pen(Theme.Border, 1.0F)
                boundaryPen.DashStyle = DashStyle.Dot
                g.DrawLine(boundaryPen, MapCarbon(plot, 2.0), MapTemperature(plot, 0),
                           MapCarbon(plot, 2.0), MapTemperature(plot, 1538))
                g.DrawLine(boundaryPen, MapCarbon(plot, 0.8), MapTemperature(plot, 723),
                           MapCarbon(plot, 0.8), MapTemperature(plot, 1147))
            End Using

            Using a2Pen As New Pen(Color.FromArgb(92, Theme.TextMuted), 1.0F)
                a2Pen.DashStyle = DashStyle.Dash
                ' A2 meets the A3 boundary near 0.6 wt% C on this simplified diagram.
                g.DrawLine(a2Pen, MapCarbon(plot, 0), MapTemperature(plot, 769),
                           MapCarbon(plot, 0.6), MapTemperature(plot, 769))
            End Using
        End Sub

        Private Shared Sub DrawPhaseRegionLabels(g As Graphics, plot As RectangleF)
            DrawRegionLabel(g, plot, 0.35, 430, "α + Fe3C")
            DrawRegionLabel(g, plot, 1.45, 390, "α + Fe3C")
            DrawRegionLabel(g, plot, 3.6, 380, "Pearlite + Fe3C  /  white cast iron")
            DrawRegionLabel(g, plot, 0.35, 805, "α + γ")
            DrawRegionLabel(g, plot, 1.4, 900, "γ + Fe3C")
            DrawRegionLabel(g, plot, 3.1, 900, "γ + Fe3C  (ledeburite)")
            DrawRegionLabel(g, plot, 0.95, 1150, "Austenite  γ")
            DrawRegionLabel(g, plot, 0.35, 1450, "Liquid + γ")
            DrawRegionLabel(g, plot, 3.2, 1200, "Liquid + γ")
            DrawRegionLabel(g, plot, 5.5, 1170, "Liquid + Fe3C")
            DrawRegionLabel(g, plot, 2.5, 1480, "Liquid")
            DrawRegionLabel(g, plot, 5.3, 520, "Fe3C + pearlite")
        End Sub

        Private Shared Sub DrawRegionLabel(g As Graphics, plot As RectangleF, carbon As Double,
                                           temperature As Double, text As String)
            Dim x As Single = MapCarbon(plot, carbon)
            Dim y As Single = MapTemperature(plot, temperature)
            TextRenderer.DrawText(g, text, Theme.FontTiny,
                                  New Rectangle(CInt(x), CInt(y), 190, 16),
                                  Color.FromArgb(145, Theme.TextMuted),
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawCriticalLabels(g As Graphics, plot As RectangleF)
            TextRenderer.DrawText(g, "A1 723 °C", Theme.FontTiny,
                                  New Rectangle(CInt(plot.Right) - 104, CInt(MapTemperature(plot, 723)) - 15, 100, 15),
                                  Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "A2 769 °C", Theme.FontTiny,
                                  New Rectangle(CInt(MapCarbon(plot, 0.6)) + 6,
                                                CInt(MapTemperature(plot, 769)) - 15, 100, 15),
                                  Theme.TextDim, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "1147 °C eutectic", Theme.FontTiny,
                                  New Rectangle(CInt(plot.Right) - 142, CInt(MapTemperature(plot, 1147)) - 15, 136, 15),
                                  Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)

            ' Key composition markers.
            DrawPointMarker(g, plot, 0.8, 723, "S  0.8 / 723")
            DrawPointMarker(g, plot, 4.3, 1147, "4.3 / 1147")
            DrawPointMarker(g, plot, 2.0, 1147, "E  2.0")
        End Sub

        Private Shared Sub DrawPointMarker(g As Graphics, plot As RectangleF, carbon As Double,
                                           temperature As Double, label As String)
            Dim x As Single = MapCarbon(plot, carbon)
            Dim y As Single = MapTemperature(plot, temperature)
            Using brush As New SolidBrush(Theme.Accent)
                g.FillEllipse(brush, x - 2.5F, y - 2.5F, 5.0F, 5.0F)
            End Using
            TextRenderer.DrawText(g, label, Theme.FontTiny,
                                  New Rectangle(CInt(x) + 6, CInt(y) - 17, 90, 15),
                                  Theme.Accent, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawTreatmentLabels(g As Graphics, plot As RectangleF)
            Dim envelopePoint As New PointF(MapCarbon(plot, 1.55), MapTemperature(plot, 1030))
            Dim labelX As Integer = Math.Max(CInt(plot.Left) + 6, CInt(envelopePoint.X) - 104)
            TextRenderer.DrawText(g, "HARDEN / NORMALISE / ANNEAL ENVELOPE", Theme.FontTiny,
                                  New Rectangle(labelX, CInt(envelopePoint.Y), 240, 15),
                                  Color.FromArgb(170, Theme.Accent),
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "A3/Acm +30…55 °C", Theme.FontTiny,
                                  New Rectangle(labelX, CInt(envelopePoint.Y) + 14, 180, 15),
                                  Color.FromArgb(145, Theme.Accent),
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "SPHEROIDISE  A1 −30 °C", Theme.FontTiny,
                                  New Rectangle(CInt(MapCarbon(plot, 0.86)), CInt(MapTemperature(plot, 690)) - 15, 210, 15),
                                  Color.FromArgb(170, Theme.Accent),
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawPhaseMarker(g As Graphics, plot As RectangleF, result As SteelResult)
            Dim carbon As Double = result.Input.CarbonWtPct
            Dim temperature As Double = result.ProcessTemperatureC
            Dim x As Single = MapCarbon(plot, carbon)
            Dim y As Single = MapTemperature(plot, temperature)
            Using crossPen As New Pen(Color.FromArgb(130, Theme.Accent), 1.0F)
                crossPen.DashStyle = DashStyle.Dash
                g.DrawLine(crossPen, plot.Left, y, plot.Right, y)
                g.DrawLine(crossPen, x, plot.Top, x, plot.Bottom)
            End Using
            Using outer As New SolidBrush(Theme.Ink)
                g.FillEllipse(outer, x - 8.0F, y - 8.0F, 16.0F, 16.0F)
            End Using
            Using ring As New Pen(Theme.Accent, 2.4F)
                g.DrawEllipse(ring, x - 6.5F, y - 6.5F, 13.0F, 13.0F)
            End Using
            Using inner As New SolidBrush(Theme.Accent)
                g.FillEllipse(inner, x - 2.0F, y - 2.0F, 4.0F, 4.0F)
            End Using

            Dim label As String = "MARKER  " + carbon.ToString("0.###", CultureInfo.InvariantCulture) + " wt% C  /  " +
                                  temperature.ToString("0", CultureInfo.InvariantCulture) + " °C"
            Dim size As Size = TextRenderer.MeasureText(label, Theme.FontTiny)
            Dim labelX As Integer = Math.Min(CInt(x) + 12, CInt(plot.Right) - size.Width - 14)
            labelX = Math.Max(CInt(plot.Left) + 8, labelX)
            Dim labelY As Integer = Math.Max(CInt(plot.Top) + 8, CInt(y) - 32)
            Dim box As New Rectangle(labelX, labelY, size.Width + 12, 22)
            Using background As New SolidBrush(Color.FromArgb(240, Theme.Ink))
                g.FillRectangle(background, box)
            End Using
            Using borderPen As New Pen(Theme.Accent, 1.0F)
                g.DrawRectangle(borderPen, box)
            End Using
            TextRenderer.DrawText(g, label, Theme.FontTiny,
                                  New Rectangle(box.X + 6, box.Y + 3, box.Width - 10, 16),
                                  Theme.TextPrimary, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawPhaseFooter(g As Graphics, clientRect As Rectangle, result As SteelResult)
            Dim footerTop As Integer = clientRect.Height - 58
            Using rulePen As New Pen(Theme.Border, 1.0F)
                g.DrawLine(rulePen, 18, footerTop, clientRect.Width - 18, footerTop)
            End Using
            TextRenderer.DrawText(g, "PHASES AT MARKER", Theme.FontTiny,
                                  New Rectangle(18, footerTop + 5, 150, 14), Theme.TextDim,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, result.EquilibriumPhases, Theme.FontTiny,
                                  New Rectangle(18, footerTop + 19, clientRect.Width - 36, 14),
                                  Theme.Accent, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
            Dim line2 As String = "PROCESS  " + result.ProcessTitle.ToUpperInvariant() +
                                  "  ·  RANGE  " + result.RecommendedRange +
                                  "  ·  " + result.AlloyCategory.ToUpperInvariant()
            TextRenderer.DrawText(g, line2, Theme.FontTiny,
                                  New Rectangle(18, footerTop + 34, clientRect.Width - 36, 14),
                                  Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
            TextRenderer.DrawText(g, "ENVELOPE: HARDEN +30–40 / NORMALISE +30–55 / ANNEAL +30 / SPHEROIDISE A1−30 °C",
                                  Theme.FontTiny,
                                  New Rectangle(18, footerTop + 47, clientRect.Width - 36, 14),
                                  Theme.TextDim, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
        End Sub

        ' ---------------------------------------------------------------------
        ' Temperature-time heat-treatment curve
        ' ---------------------------------------------------------------------
        Private Shared Sub DrawTimeTemperatureCycle(g As Graphics, clientRect As Rectangle, result As SteelResult)
            Dim plot As New RectangleF(62.0F, 56.0F, clientRect.Width - 86.0F, clientRect.Height - 172.0F)
            If plot.Width < 100.0F OrElse plot.Height < 100.0F Then Return

            Dim target As Double = Math.Max(20.0, Math.Min(1600.0, result.ProcessTemperatureC))
            Dim upper As Double? = SteelMetallurgy.UpperCriticalTemperature(result.Input.CarbonWtPct)
            Dim maxReference As Double = 769.0
            If upper.HasValue Then maxReference = Math.Max(maxReference, upper.Value)
            If result.Input.CarbonWtPct > 2.0 Then maxReference = Math.Max(maxReference, 1147.0)
            Dim maxTemperature As Double = Math.Min(1600.0, Math.Max(600.0, Math.Max(target, maxReference) * 1.15))
            Dim holdMinutes As Double = Math.Max(1.0, result.Input.HoldingMinutes)
            Dim heatingMinutes As Double = Math.Max(5.0, holdMinutes * 0.45)
            Dim coolingMinutes As Double = Math.Max(30.0, holdMinutes * 1.1)
            Dim totalMinutes As Double = heatingMinutes + holdMinutes + coolingMinutes

            Dim plotState As GraphicsState = g.Save()
            g.SetClip(plot)
            Using background As New SolidBrush(PlotBackground)
                g.FillRectangle(background, plot)
            End Using
            DrawCycleGrid(g, plot, totalMinutes, maxTemperature)
            DrawCycleReferenceBands(g, plot, result, maxTemperature)
            g.Restore(plotState)

            DrawCycleAxes(g, plot, totalMinutes, maxTemperature)
            DrawCriticalTemperatureLines(g, plot, result, maxTemperature)
            DrawCycleComparison(g, plot, target, maxTemperature, heatingMinutes, holdMinutes, coolingMinutes, result)
            DrawCycleStageLabels(g, plot, target, maxTemperature, heatingMinutes, holdMinutes, coolingMinutes)
            DrawCycleReadout(g, clientRect, result, target, holdMinutes)
        End Sub

        Private Shared Sub DrawCycleGrid(g As Graphics, plot As RectangleF, totalMinutes As Double,
                                         maxTemperature As Double)
            Using gridPen As New Pen(Theme.GridLine, 1.0F)
                For i As Integer = 0 To 5
                    Dim x As Single = CSng(plot.Left + plot.Width * i / 5.0)
                    g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom)
                Next
                For i As Integer = 0 To 5
                    Dim y As Single = CSng(plot.Top + plot.Height * i / 5.0)
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y)
                Next
            End Using
        End Sub

        Private Shared Sub DrawCycleReferenceBands(g As Graphics, plot As RectangleF, result As SteelResult,
                                                   maxTemperature As Double)
            If result.RecommendedRangeMinC.HasValue AndAlso result.RecommendedRangeMaxC.HasValue Then
                Dim low As Double = result.RecommendedRangeMinC.Value
                Dim high As Double = result.RecommendedRangeMaxC.Value
                If high <= maxTemperature AndAlso low >= 0.0 Then
                    Dim rect As New RectangleF(plot.Left, MapCycleTemperature(plot, high, maxTemperature),
                                               plot.Width,
                                               MapCycleTemperature(plot, low, maxTemperature) -
                                               MapCycleTemperature(plot, high, maxTemperature))
                    Using fillBrush As New SolidBrush(Color.FromArgb(20, Theme.Accent))
                        g.FillRectangle(fillBrush, rect)
                    End Using
                    Using bandPen As New Pen(Color.FromArgb(80, Theme.Accent), 1.0F)
                        bandPen.DashStyle = DashStyle.Dash
                        g.DrawLine(bandPen, plot.Left, rect.Top, plot.Right, rect.Top)
                        g.DrawLine(bandPen, plot.Left, rect.Bottom, plot.Right, rect.Bottom)
                    End Using
                    TextRenderer.DrawText(g, "RECOMMENDED " + result.RecommendedRange, Theme.FontTiny,
                                          New Rectangle(CInt(plot.Right) - 190, CInt(rect.Top) - 15, 186, 15),
                                          Color.FromArgb(170, Theme.Accent),
                                          TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                End If
            End If
        End Sub

        Private Shared Sub DrawCycleAxes(g As Graphics, plot As RectangleF, totalMinutes As Double,
                                         maxTemperature As Double)
            Using axisPen As New Pen(Theme.TextDim, 1.0F)
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom)
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom)
            End Using
            Using tickPen As New Pen(Theme.Border, 1.0F)
                For i As Integer = 0 To 5
                    Dim x As Single = CSng(plot.Left + plot.Width * i / 5.0)
                    g.DrawLine(tickPen, x, plot.Bottom, x, plot.Bottom + 4)
                    Dim minutes As Double = totalMinutes * i / 5.0
                    TextRenderer.DrawText(g, minutes.ToString("0", CultureInfo.InvariantCulture), Theme.FontTiny,
                                          New Rectangle(CInt(x) - 24, CInt(plot.Bottom) + 7, 48, 15),
                                          Theme.TextMuted, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
                    Dim y As Single = CSng(plot.Bottom - plot.Height * i / 5.0)
                    g.DrawLine(tickPen, plot.Left - 4, y, plot.Left, y)
                    Dim temperature As Double = maxTemperature * i / 5.0
                    TextRenderer.DrawText(g, temperature.ToString("0", CultureInfo.InvariantCulture), Theme.FontTiny,
                                          New Rectangle(4, CInt(y) - 8, CInt(plot.Left) - 12, 16),
                                          Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                Next
            End Using
            TextRenderer.DrawText(g, "ELAPSED TIME  [min]", Theme.FontTiny,
                                  New Rectangle(CInt(plot.Left), CInt(plot.Bottom) + 27, CInt(plot.Width), 16),
                                  Theme.TextMuted, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
            Dim state As GraphicsState = g.Save()
            g.TranslateTransform(15.0F, plot.Top + plot.Height / 2.0F)
            g.RotateTransform(-90.0F)
            Using axisBrush As New SolidBrush(Theme.TextMuted)
                Using axisFormat As New StringFormat()
                    axisFormat.Alignment = StringAlignment.Center
                    axisFormat.LineAlignment = StringAlignment.Center
                    g.DrawString("TEMPERATURE  [°C]", Theme.FontTiny, axisBrush,
                                 New RectangleF(-plot.Height / 2.0F, 0.0F, plot.Height, 16.0F), axisFormat)
                End Using
            End Using
            g.Restore(state)
        End Sub

        Private Shared Sub DrawCriticalTemperatureLines(g As Graphics, plot As RectangleF,
                                                        result As SteelResult, maxTemperature As Double)
            Using a1Pen As New Pen(Color.FromArgb(150, Theme.TextMuted), 1.0F)
                a1Pen.DashStyle = DashStyle.Dash
                Dim y As Single = MapCycleTemperature(plot, 723.0, maxTemperature)
                g.DrawLine(a1Pen, plot.Left, y, plot.Right, y)
                TextRenderer.DrawText(g, "A1 723 °C", Theme.FontTiny,
                                      New Rectangle(CInt(plot.Right) - 90, CInt(y) - 15, 86, 15),
                                      Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
            End Using
            Dim upper As Double? = SteelMetallurgy.UpperCriticalTemperature(result.Input.CarbonWtPct)
            If upper.HasValue AndAlso upper.Value <= maxTemperature Then
                Using upperPen As New Pen(Color.FromArgb(110, Theme.Accent), 1.0F)
                    upperPen.DashStyle = DashStyle.Dot
                    Dim y As Single = MapCycleTemperature(plot, upper.Value, maxTemperature)
                    g.DrawLine(upperPen, plot.Left, y, plot.Right, y)
                    TextRenderer.DrawText(g, result.UpperCriticalLabel + " " +
                                          upper.Value.ToString("0", CultureInfo.InvariantCulture) + " °C",
                                          Theme.FontTiny,
                                          New Rectangle(CInt(plot.Right) - 110, CInt(y) - 15, 106, 15),
                                          Theme.Accent, TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                End Using
            End If
        End Sub

        Private Shared Sub DrawCycleComparison(g As Graphics, plot As RectangleF, target As Double,
                                               maxTemperature As Double, heatingMinutes As Double,
                                               holdMinutes As Double, coolingMinutes As Double,
                                               result As SteelResult)
            Dim selectedMedium As CoolingMedium = result.Input.Medium
            Dim referenceCurves As New List(Of CoolingMedium)() From {
                CoolingMedium.Furnace, CoolingMedium.StillAir, CoolingMedium.Water
            }
            For Each medium As CoolingMedium In referenceCurves
                If medium = selectedMedium Then Continue For
                Dim color As Color = If(medium = CoolingMedium.Water, Color.FromArgb(125, Theme.Accent), MutedCurve)
                Using pen As New Pen(color, 1.0F)
                    pen.DashStyle = If(medium = CoolingMedium.Water, DashStyle.Dot, DashStyle.Dash)
                    DrawCoolingSegment(g, plot, pen, medium, target, maxTemperature,
                                       heatingMinutes, holdMinutes, coolingMinutes)
                End Using
            Next

            Using selectedPen As New Pen(Theme.Accent, 2.2F)
                selectedPen.LineJoin = LineJoin.Round
                Dim points As New List(Of PointF)()
                points.Add(New PointF(plot.Left, MapCycleTemperature(plot, 20.0, maxTemperature)))
                Dim heatX As Single = CSng(plot.Left + plot.Width * heatingMinutes / (heatingMinutes + holdMinutes + coolingMinutes))
                points.Add(New PointF(heatX, MapCycleTemperature(plot, target, maxTemperature)))
                Dim holdX As Single = CSng(plot.Left + plot.Width * (heatingMinutes + holdMinutes) /
                                           (heatingMinutes + holdMinutes + coolingMinutes))
                points.Add(New PointF(holdX, MapCycleTemperature(plot, target, maxTemperature)))
                Dim coolingPoints As List(Of PointF) = BuildCoolingPoints(plot, selectedMedium, target, maxTemperature,
                                                                          heatingMinutes, holdMinutes, coolingMinutes)
                points.AddRange(coolingPoints)
                If points.Count > 1 Then g.DrawLines(selectedPen, points.ToArray())
            End Using

            ' Mark the end of the soak with a vertical hairline.
            Dim holdEndX As Single = CSng(plot.Left + plot.Width * (heatingMinutes + holdMinutes) /
                                          (heatingMinutes + holdMinutes + coolingMinutes))
            Using holdPen As New Pen(Color.FromArgb(80, Theme.Border), 1.0F)
                holdPen.DashStyle = DashStyle.Dot
                g.DrawLine(holdPen, holdEndX, plot.Top, holdEndX, plot.Bottom)
            End Using
        End Sub

        Private Shared Sub DrawCoolingSegment(g As Graphics, plot As RectangleF, pen As Pen,
                                              medium As CoolingMedium, target As Double,
                                              maxTemperature As Double, heatingMinutes As Double,
                                              holdMinutes As Double, coolingMinutes As Double)
            Dim points As List(Of PointF) = BuildCoolingPoints(plot, medium, target, maxTemperature,
                                                               heatingMinutes, holdMinutes, coolingMinutes)
            If points.Count > 1 Then g.DrawLines(pen, points.ToArray())
        End Sub

        Private Shared Function BuildCoolingPoints(plot As RectangleF, medium As CoolingMedium, target As Double,
                                                   maxTemperature As Double, heatingMinutes As Double,
                                                   holdMinutes As Double, coolingMinutes As Double) As List(Of PointF)
            Dim points As New List(Of PointF)()
            Dim holdEndX As Single = CSng(plot.Left + plot.Width * (heatingMinutes + holdMinutes) /
                                          (heatingMinutes + holdMinutes + coolingMinutes))
            points.Add(New PointF(holdEndX, MapCycleTemperature(plot, target, maxTemperature)))
            Dim tau As Double
            Select Case medium
                Case CoolingMedium.Furnace
                    tau = 1.05
                Case CoolingMedium.StillAir
                    tau = 0.55
                Case CoolingMedium.Oil
                    tau = 0.3
                Case CoolingMedium.Water
                    tau = 0.17
                Case CoolingMedium.Brine
                    tau = 0.12
                Case CoolingMedium.MoltenSalt
                    tau = 0.34
                Case CoolingMedium.AmmoniaGas
                    tau = 0.95
                Case Else
                    tau = 0.55
            End Select
            For i As Integer = 1 To 60
                Dim f As Double = i / 60.0
                Dim x As Single = CSng(holdEndX + (plot.Right - holdEndX) * f)
                Dim temp As Double = 20.0 + (target - 20.0) * Math.Exp(-4.2 * f / tau)
                points.Add(New PointF(x, MapCycleTemperature(plot, temp, maxTemperature)))
            Next
            Return points
        End Function

        Private Shared Sub DrawCycleStageLabels(g As Graphics, plot As RectangleF, target As Double,
                                                maxTemperature As Double, heatingMinutes As Double,
                                                holdMinutes As Double, coolingMinutes As Double)
            Dim total As Double = heatingMinutes + holdMinutes + coolingMinutes
            Dim heatX As Single = CSng(plot.Left + plot.Width * heatingMinutes / total)
            Dim holdX As Single = CSng(plot.Left + plot.Width * (heatingMinutes + holdMinutes) / total)
            Dim stageY As Integer = CInt(plot.Top) + 10
            TextRenderer.DrawText(g, "HEAT", Theme.FontTiny,
                                  New Rectangle(CInt(plot.Left) + 6, stageY, CInt(heatX - plot.Left) - 8, 15),
                                  Theme.TextDim, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "SOAK", Theme.FontTiny,
                                  New Rectangle(CInt(heatX) + 6, stageY, CInt(holdX - heatX) - 8, 15),
                                  Theme.Accent, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "COOL", Theme.FontTiny,
                                  New Rectangle(CInt(holdX) + 6, stageY, CInt(plot.Right - holdX) - 8, 15),
                                  Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "TARGET " + target.ToString("0", CultureInfo.InvariantCulture) + " °C",
                                  Theme.FontTiny,
                                  New Rectangle(CInt(plot.Left) + 6, CInt(plot.Top) + 28, 170, 15),
                                  Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding)
        End Sub

        Private Shared Sub DrawCycleReadout(g As Graphics, clientRect As Rectangle, result As SteelResult,
                                            target As Double, holdMinutes As Double)
            Dim footerTop As Integer = clientRect.Height - 58
            Using rulePen As New Pen(Theme.Border, 1.0F)
                g.DrawLine(rulePen, 18, footerTop, clientRect.Width - 18, footerTop)
            End Using
            TextRenderer.DrawText(g, "SELECTED CYCLE", Theme.FontTiny,
                                  New Rectangle(18, footerTop + 5, 150, 14), Theme.TextDim,
                                  TextFormatFlags.Left Or TextFormatFlags.NoPadding)
            Dim line1 As String = result.ProcessTitle.ToUpperInvariant() + "  ·  " +
                                  MediumName(result.Input.Medium).ToUpperInvariant() + "  ·  TARGET " +
                                  target.ToString("0", CultureInfo.InvariantCulture) + " °C  ·  HOLD " +
                                  holdMinutes.ToString("0.#", CultureInfo.InvariantCulture) + " min"
            TextRenderer.DrawText(g, line1, Theme.FontTiny,
                                  New Rectangle(18, footerTop + 19, clientRect.Width - 36, 14),
                                  Theme.Accent, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
            TextRenderer.DrawText(g, "COOLING COMPARISON: FURNACE (SLOW) · STILL AIR · WATER/BRINE (FAST) — SCHEMATIC, NOT A HEAT-TRANSFER PREDICTION",
                                  Theme.FontTiny,
                                  New Rectangle(18, footerTop + 34, clientRect.Width - 36, 14),
                                  Theme.TextMuted, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
            TextRenderer.DrawText(g, "A1 = 723 °C  ·  A2 = 769 °C  ·  " + result.CriticalTemperatures,
                                  Theme.FontTiny,
                                  New Rectangle(18, footerTop + 47, clientRect.Width - 36, 14),
                                  Theme.TextDim, TextFormatFlags.Left Or TextFormatFlags.NoPadding Or
                                  TextFormatFlags.EndEllipsis)
        End Sub

        ' ---------------------------------------------------------------------
        ' Shared helpers
        ' ---------------------------------------------------------------------
        Private Shared Function MapCarbon(plot As RectangleF, carbon As Double) As Single
            Return CSng(plot.Left + (Math.Max(0.0, Math.Min(6.67, carbon)) / 6.67) * plot.Width)
        End Function

        Private Shared Function MapTemperature(plot As RectangleF, temperature As Double) As Single
            Return CSng(plot.Bottom - (Math.Max(0.0, Math.Min(1600.0, temperature)) / 1600.0) * plot.Height)
        End Function

        Private Shared Function MapCycleTemperature(plot As RectangleF, temperature As Double,
                                                    maxTemperature As Double) As Single
            Dim bounded As Double = Math.Max(0.0, Math.Min(maxTemperature, temperature))
            Return CSng(plot.Bottom - (bounded / maxTemperature) * plot.Height)
        End Function

        Private Shared Function MediumName(medium As CoolingMedium) As String
            Select Case medium
                Case CoolingMedium.Furnace
                    Return "Furnace cooling"
                Case CoolingMedium.StillAir
                    Return "Still air"
                Case CoolingMedium.Oil
                    Return "Oil quench"
                Case CoolingMedium.Water
                    Return "Water quench"
                Case CoolingMedium.Brine
                    Return "Brine quench"
                Case CoolingMedium.MoltenSalt
                    Return "Molten salt"
                Case CoolingMedium.AmmoniaGas
                    Return "Ammonia gas"
                Case Else
                    Return medium.ToString()
            End Select
        End Function
    End Class
End Namespace
