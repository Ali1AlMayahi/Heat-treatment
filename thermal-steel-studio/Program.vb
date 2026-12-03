Imports System
Imports System.Windows.Forms

Namespace ThermalSteelStudio
    Public Module Program
        <STAThread>
        Public Sub Main()
            ' The app uses only the Windows Forms and System.Drawing APIs shipped with .NET.
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
            Application.Run(New Form1())
        End Sub
    End Module
End Namespace
