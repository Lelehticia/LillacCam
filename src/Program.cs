// SPDX-License-Identifier: MIT
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyTitle("LillacCam")]
[assembly: AssemblyProduct("LillacCam")]
[assembly: AssemblyDescription("Gravador de tela leve e de código aberto")]
[assembly: AssemblyVersion("0.5.1.0")]
[assembly: AssemblyFileVersion("0.5.1.0")]
[assembly: AssemblyCopyright("Copyright (c) 2026 GPU Recorder Lite / LillacCam contributors")]
namespace GpuRecorder {
    internal static class Program {
        [STAThread]
        private static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e) {
                MessageBox.Show(e.Exception.Message, "LillacCam", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            using (var form = new RecorderForm()) Application.Run(form);
        }
    }
}
