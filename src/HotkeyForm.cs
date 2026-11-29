// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GpuRecorder {
    public class HotkeyForm : Form {
        private const int StartId = 0x4101, StopId = 0x4102, PauseId = 0x4103, WmHotkey = 0x0312;
        private const uint ModShift = 0x0004, ModControl = 0x0002, ModAlt = 0x0001, ModNoRepeat = 0x4000;
        private bool startRegistered, stopRegistered, pauseRegistered;
        private int startChoice, stopChoice, pauseChoice;
        public event EventHandler StartHotkey;
        public event EventHandler StopHotkey;
        public event EventHandler PauseHotkey;
        public bool IsRestoring { get; private set; }
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int command);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
        private const int SwShow = 5, SwRestore = 9;
        private const uint SwpNoSize = 0x0001, SwpNoMove = 0x0002, SwpShowWindow = 0x0040;
        private bool hidingToTray;
        private int visibilityGeneration;
        protected bool ChangingTrayVisibility { get { return hidingToTray || IsRestoring; } }
        protected int VisibilityGeneration { get { return visibilityGeneration; } }
        protected void TrayLog(string message) {
            try {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LillacCam");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "bandeja.log");
                if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + message + Environment.NewLine);
            } catch { /* Logging must not prevent recording or restoring. */ }
        }
        public void BindTrayRestore(ToolStripMenuItem openItem, NotifyIcon icon) {
            openItem.Click += delegate {
                TrayLog("Menu: Abrir gravador");
                var context = icon.ContextMenuStrip;
                if (context != null && context.Visible) context.Close();
                RestoreRecorder();
            };
            icon.MouseDoubleClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) {
                    TrayLog("Duplo clique no icone");
                    RestoreRecorder();
                }
            };
        }
        protected void HideRecorderToTray() {
            if (IsDisposed || Disposing || ChangingTrayVisibility || !Visible) return;
            ++visibilityGeneration;
            hidingToTray = true;
            try {
                TrayLog("Ocultando: Visible=" + Visible + "; State=" + WindowState);
                // Never change WindowState while the form is hidden. Keep the same HWND
                // (and its registered hotkeys); Hide removes the taskbar entry by itself.
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Hide();
                TrayLog("Ocultado: Visible=" + Visible + "; State=" + WindowState);
            } finally { hidingToTray = false; }
        }
        public void RestoreRecorder() {
            if (IsDisposed || Disposing) return;
            // The tray callback is on the WinForms UI thread. Do not rely on a timer
            // or on a deferred minimize callback to finish before restoring.
            RestoreRecorderNow();
        }
        public void RestoreRecorderNow() {
            if (IsDisposed || Disposing || IsRestoring) return;
            ++visibilityGeneration; // Invalidate any queued external-minimize callback.
            IsRestoring = true;
            try {
                TrayLog("Restaurando: Visible=" + Visible + "; State=" + WindowState);
                if (!ShowInTaskbar) ShowInTaskbar = true;
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                IntPtr hwnd = Handle;
                if (IsIconic(hwnd)) ShowWindow(hwnd, SwRestore);
                if (!IsWindowVisible(hwnd)) ShowWindow(hwnd, SwShow);
                // Raise and show without making the window permanently topmost.
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);
                BringToFront();
                Activate();
                bool foreground = SetForegroundWindow(hwnd);
                TrayLog("Restaurado: Visible=" + Visible + "; NativeVisible=" + IsWindowVisible(hwnd) + "; Minimized=" + IsIconic(hwnd) + "; Foreground=" + foreground + "; State=" + WindowState);
            } catch (Exception ex) {
                TrayLog("Falha na restauracao: " + ex);
                throw;
            } finally { IsRestoring = false; }
        }
        [DllImport("user32.dll", SetLastError=true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll", SetLastError=true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        private bool RegisterChoice(int id, int choice) {
            uint mod = (choice <= 5 ? ModControl : ModAlt) | ModShift | ModNoRepeat;
            uint key = (uint)Keys.F7 + (uint)((choice - 1) % 5);
            return RegisterHotKey(Handle, id, mod, key);
        }
        private void Clear() {
            if (IsHandleCreated) {
                if (startRegistered) UnregisterHotKey(Handle, StartId);
                if (stopRegistered) UnregisterHotKey(Handle, StopId);
                if (pauseRegistered) UnregisterHotKey(Handle, PauseId);
            }
            startRegistered = stopRegistered = pauseRegistered = false;
        }
        public string SetHotkeys(int start, int stop, int pause) {
            if (start < 0 || start > 10 || stop < 0 || stop > 10 || pause < 0 || pause > 10) return "Atalhos inválidos. Nenhuma alteração aplicada.";
            Clear(); startChoice = stopChoice = pauseChoice = 0;
            if ((start != 0 && (start == stop || start == pause)) || (stop != 0 && stop == pause)) return "Atalhos desativados: escolha combinações diferentes.";
            if (start != 0) {
                startRegistered = RegisterChoice(StartId, start);
                if (!startRegistered) return "Atalhos desativados: iniciar está indisponível. Escolha outro.";
            }
            if (stop != 0) {
                stopRegistered = RegisterChoice(StopId, stop);
                if (!stopRegistered) { Clear(); return "Atalhos desativados: parar está indisponível. Escolha outro."; }
            }
            if (pause != 0) {
                pauseRegistered = RegisterChoice(PauseId, pause);
                if (!pauseRegistered) { Clear(); return "Atalhos desativados: pausar está indisponível. Escolha outro."; }
            }
            startChoice = start; stopChoice = stop; pauseChoice = pause;
            if (start == 0 && stop == 0 && pause == 0) return "Atalhos desativados.";
            return "Atalhos aplicados. Funcionam mesmo com a janela oculta.";
        }
        protected override void WndProc(ref Message m) {
            if (m.Msg == WmHotkey) {
                EventHandler handler = null;
                if (m.WParam.ToInt32() == StartId && startRegistered) handler = StartHotkey;
                else if (m.WParam.ToInt32() == StopId && stopRegistered) handler = StopHotkey;
                else if (m.WParam.ToInt32() == PauseId && pauseRegistered) handler = PauseHotkey;
                if (handler != null) handler(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }
        protected override void OnHandleDestroyed(EventArgs e) { Clear(); base.OnHandleDestroyed(e); }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            if (startChoice != 0 || stopChoice != 0 || pauseChoice != 0) SetHotkeys(startChoice, stopChoice, pauseChoice);
        }
    }
}
