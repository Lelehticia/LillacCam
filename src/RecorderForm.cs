// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace GpuRecorder {
    public sealed class RecorderForm : HotkeyForm {
        private static readonly Color Lilac = Color.FromArgb(189,145,241);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly ComboBox method, resolution, fps, quality, format, startKey, stopKey, pauseKey;
        private readonly CheckBox systemAudio, microphone, separate, trayMode, keepParts;
        private readonly NumericUpDown systemVolume, micVolume;
        private readonly Button outputButton, inputButton, applyKeys, browse, start, pause, stop;
        private readonly Label outputLabel, inputLabel, keyStatus, status, sizeLabel;
        private readonly TextBox folder;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem trayStart, trayPause, trayStop, trayExit;
        private readonly Timer timer = new Timer { Interval = 500 };
        private readonly Icon appIcon;
        private readonly string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LillacCam", "settings.json");
        private readonly string oldSettings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GPU Recorder Lite", "settings.json");
        private readonly List<string> segments = new List<string>();
        private readonly List<string> warnings = new List<string>();
        private readonly List<AudioPart> audio = new List<AudioPart>();
        private enum Phase { Idle, Capture, Mux, Paused, Join }
        private Phase phase = Phase.Idle;
        private Process proc;
        private string ffmpeg, outdir, stamp, sessionFile, segmentFile, rawVideo, log, concatList;
        private string outputId = "", inputId = "";
        private readonly Stopwatch segmentClock = new Stopwatch();
        private TimeSpan elapsedTotal, segmentElapsed;
        private long videoOrigin;
        private bool stopRequested, pauseRequested;
        private sealed class AudioPart { public AudioCapture Capture; public string Name, Label; public int Gain; }

        public RecorderForm() {
            Text = "LillacCam | 0.5.1";
            ClientSize = new Size(540, 822);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(245,247,250);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScroll = true;
            appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
            Icon = appIcon;
            var title = LabelAt("LillacCam", 20, 15, 500, 37);
            title.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            LabelAt("Captura local | H.264 | código aberto", 23, 58, 500, 24);
            LabelAt("Método de captura",23,100,205,26);
            method = ComboAt(new[] {"DirectX (monitor 0)","Compatibilidade (GDI, área de trabalho)"},235,96,280,0);
            LabelAt("Resolução de saída",23,140,205,26);
            resolution = ComboAt(new[] {"Nativa (sem redimensionar)","1920 x 1080","1280 x 720","960 x 540"},235,136,280,1);
            LabelAt("Quadros por segundo",23,180,205,26);
            fps = ComboAt(new[] {"30","24","60"},235,176,280,0);
            LabelAt("Codificação pela CPU",23,220,205,26);
            quality = ComboAt(new[] {"Alta nitidez (ultrafast, CRF 18)","Muito alta (ultrafast, CRF 15)","Leve (ultrafast, CRF 23)","Equilibrada (superfast, CRF 21)","Detalhada (superfast, CRF 18)"},235,216,280,1);
            quality.DropDownWidth=330;
            LabelAt("Formato",23,260,205,26);
            format = ComboAt(new[] {"MKV (recomendado)","MP4"},235,256,280,0);
            systemAudio=CheckAt("Áudio do computador (WASAPI)",23,296,335,false);
            microphone=CheckAt("Microfone (WASAPI)",23,326,335,false);
            systemVolume=VolumeAt(296); micVolume=VolumeAt(326);
            LabelAt("%",480,299,35,24); LabelAt("%",480,329,35,24);
            separate=CheckAt("Faixas separadas (apenas MKV)",23,356,492,true);
            outputButton=ButtonAt("Saída de áudio...",23,385,155,27);
            outputLabel=LabelAt("Padrão do Windows",185,388,330,23); outputLabel.AutoEllipsis=true;
            inputButton=ButtonAt("Entrada de áudio...",23,415,155,27);
            inputLabel=LabelAt("Padrão do Windows",185,418,330,23); inputLabel.AutoEllipsis=true;
            trayMode=CheckAt("Minimizar para a bandeja do Windows",23,445,492,true);
            keepParts=CheckAt("Manter trechos separados após a união (backup)",23,475,492,false);
            string[] keys={"Desativado","Ctrl + Shift + F7","Ctrl + Shift + F8","Ctrl + Shift + F9","Ctrl + Shift + F10","Ctrl + Shift + F11","Alt + Shift + F7","Alt + Shift + F8","Alt + Shift + F9","Alt + Shift + F10","Alt + Shift + F11"};
            LabelAt("Iniciar (atalho)",23,509,150,24); startKey=ComboAt(keys,175,505,205,3);
            LabelAt("Parar (atalho)",23,539,150,24); stopKey=ComboAt(keys,175,535,205,4);
            LabelAt("Pausar / retomar",23,569,150,24); pauseKey=ComboAt(keys,175,565,205,2);
            applyKeys=ButtonAt("Aplicar",393,505,122,88);
            keyStatus=LabelAt("Atalhos: aguardando registro.",23,597,492,35); keyStatus.Font=new Font("Segoe UI",9);
            folder=new TextBox { Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"LillacCam") }; Put(folder,23,634,392,28);
            browse=ButtonAt("Pasta...",425,632,90,31);
            start=ButtonAt("Iniciar",23,676,155,42); pause=ButtonAt("Pausar",190,676,155,42); stop=ButtonAt("Parar",357,676,158,42);
            start.FlatStyle=FlatStyle.Flat; start.UseVisualStyleBackColor=false; start.BackColor=Lilac; start.ForeColor=Color.FromArgb(56,35,77); start.FlatAppearance.BorderColor=Color.FromArgb(150,105,205);
            status=LabelAt("Pronto | escolha as fontes de áudio, se desejar.",23,729,492,45); status.ForeColor=Color.FromArgb(65,75,90);
            sizeLabel=LabelAt("Tempo: 00:00:00 | Tamanho: —",23,779,492,28);
            menu=new ContextMenuStrip();
            var open=(ToolStripMenuItem)menu.Items.Add("Abrir gravador");
            trayStart=(ToolStripMenuItem)menu.Items.Add("Iniciar gravação");
            trayPause=(ToolStripMenuItem)menu.Items.Add("Pausar gravação");
            trayStop=(ToolStripMenuItem)menu.Items.Add("Parar gravação");
            menu.Items.Add(new ToolStripSeparator()); trayExit=(ToolStripMenuItem)menu.Items.Add("Sair");
            tray=new NotifyIcon { Icon=appIcon, Text="LillacCam", ContextMenuStrip=menu, Visible=true };
            BindTrayRestore(open,tray);
            systemAudio.CheckedChanged += delegate { UpdateControls(); }; microphone.CheckedChanged += delegate { UpdateControls(); };
            outputButton.Click += delegate { SelectEndpoint(true); }; inputButton.Click += delegate { SelectEndpoint(false); };
            applyKeys.Click += delegate { ApplyKeys(); }; browse.Click += delegate { Browse(); };
            start.Click += delegate { StartSegment(); }; pause.Click += delegate { TogglePause(); }; stop.Click += delegate { StopRecording(); };
            trayStart.Click += delegate { StartSegment(); }; trayPause.Click += delegate { TogglePause(); }; trayStop.Click += delegate { StopRecording(); };
            trayExit.Click += delegate { if(phase==Phase.Idle) Close(); };
            StartHotkey += delegate { if(phase==Phase.Idle) StartSegment(); }; PauseHotkey += delegate { TogglePause(); }; StopHotkey += delegate { StopRecording(); };
            timer.Tick += delegate { TickRecorder(); };
            Resize += delegate { HandleExternalMinimize(); };
            Shown += delegate { ApplyKeys(); UpdateControls(); };
            FormClosing += ClosingRecorder;
            LoadSettings(); UpdateControls();
        }
        private void Put(Control c,int x,int y,int w,int h) { c.SetBounds(x,y,w,h); Controls.Add(c); }
        private Label LabelAt(string text,int x,int y,int w,int h) { var c=new Label { Text=text }; Put(c,x,y,w,h); return c; }
        private Button ButtonAt(string text,int x,int y,int w,int h) { var c=new Button { Text=text }; Put(c,x,y,w,h); return c; }
        private CheckBox CheckAt(string text,int x,int y,int w,bool value) { var c=new CheckBox { Text=text, Checked=value }; Put(c,x,y,w,28); return c; }
        private ComboBox ComboAt(string[] items,int x,int y,int w,int index) { var c=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList }; c.Items.AddRange(items); c.SelectedIndex=index; Put(c,x,y,w,28); return c; }
        private NumericUpDown VolumeAt(int y) { var c=new NumericUpDown { Minimum=0,Maximum=100,Value=100,Increment=5 }; Put(c,400,y,76,27); return c; }
        private void MinimizeRecorder() {
            if (trayMode.Checked) HideRecorderToTray();
            else WindowState = FormWindowState.Minimized;
        }
        protected override void WndProc(ref Message m) {
            const int WmSysCommand = 0x0112, ScMinimize = 0xF020;
            if (m.Msg == WmSysCommand && (m.WParam.ToInt64() & 0xFFF0L) == ScMinimize &&
                trayMode != null && trayMode.Checked && !ChangingTrayVisibility) {
                // Intercept the title-bar minimize command before Windows minimizes the HWND.
                HideRecorderToTray();
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }
        private void HandleExternalMinimize() {
            // Fallback for shell/programmatic minimization not sent as SC_MINIMIZE.
            if (trayMode == null || !trayMode.Checked || !Visible || ChangingTrayVisibility ||
                WindowState != FormWindowState.Minimized || !IsHandleCreated) return;
            int generation = VisibilityGeneration;
            BeginInvoke((MethodInvoker)delegate {
                if (!IsDisposed && !Disposing && generation == VisibilityGeneration && !ChangingTrayVisibility &&
                    trayMode.Checked && Visible && WindowState == FormWindowState.Minimized) HideRecorderToTray();
            });
        }
        private void UpdateControls() {
            bool idle=phase==Phase.Idle;
            foreach(Control c in new Control[]{method,resolution,fps,quality,format,folder,browse,start,systemAudio,microphone,outputButton,inputButton,trayMode,keepParts,startKey,stopKey,pauseKey,applyKeys}) c.Enabled=idle;
            separate.Enabled=idle && systemAudio.Checked && microphone.Checked;
            systemVolume.Enabled=idle && systemAudio.Checked; micVolume.Enabled=idle && microphone.Checked;
            pause.Enabled=stop.Enabled=phase==Phase.Paused || (phase==Phase.Capture && !stopRequested);
            pause.Text=phase==Phase.Paused ? "Retomar" : "Pausar";
            trayStart.Enabled=start.Enabled; trayStop.Enabled=stop.Enabled; trayPause.Enabled=pause.Enabled; trayExit.Enabled=idle;
            trayPause.Text=phase==Phase.Paused ? "Retomar gravação" : "Pausar gravação";
            string state=phase==Phase.Capture ? (stopRequested ? "Finalizando" : "Gravando") : phase==Phase.Paused ? "Pausado" : phase==Phase.Mux ? "Finalizando áudio" : phase==Phase.Join ? "Unindo trechos" : "Pronto";
            tray.Text="LillacCam - "+state;
        }
        private void ShowError(string message) { RestoreRecorderNow(); MessageBox.Show(this,message,"LillacCam",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        private void Browse() { using(var dlg=new FolderBrowserDialog()) { if(Directory.Exists(folder.Text)) dlg.SelectedPath=folder.Text; if(dlg.ShowDialog(this)==DialogResult.OK) { folder.Text=dlg.SelectedPath; SaveSettings(); } } }
        private void SelectEndpoint(bool output) {
            try {
                using(var dlg=new Form { Text=output?"Selecionar saída de áudio":"Selecionar entrada de áudio", ClientSize=new Size(480,150), StartPosition=FormStartPosition.CenterParent, FormBorderStyle=FormBorderStyle.FixedDialog, MaximizeBox=false, MinimizeBox=false, Font=Font, Icon=appIcon }) {
                    var info=new Label { Text=output?"Selecione o dispositivo por onde você ouve o jogo.":"Selecione o microfone ou outra entrada de áudio." }; info.SetBounds(15,12,450,25); dlg.Controls.Add(info);
                    var list=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList }; list.SetBounds(15,43,450,28); dlg.Controls.Add(list);
                    list.Items.Add(new AudioEndpoint("","Padrão do Windows")); int selected=0;
                    foreach(var ep in output?AudioCapture.ListOutputs():AudioCapture.ListInputs()) { int idx=list.Items.Add(ep); if(ep.Id==(output?outputId:inputId)) selected=idx; }
                    list.SelectedIndex=selected;
                    var ok=new Button { Text="OK", DialogResult=DialogResult.OK }; ok.SetBounds(280,95,85,30); dlg.Controls.Add(ok); dlg.AcceptButton=ok;
                    var cancel=new Button { Text="Cancelar", DialogResult=DialogResult.Cancel }; cancel.SetBounds(375,95,90,30); dlg.Controls.Add(cancel); dlg.CancelButton=cancel;
                    if(dlg.ShowDialog(this)==DialogResult.OK) { var ep=(AudioEndpoint)list.SelectedItem; if(output){outputId=ep.Id;outputLabel.Text=ep.Name;}else{inputId=ep.Id;inputLabel.Text=ep.Name;} SaveSettings(); }
                }
            } catch(Exception ex) { ShowError("Não foi possível listar os dispositivos: "+ex.Message); }
        }
        private void ApplyKeys() { keyStatus.Text=SetHotkeys(startKey.SelectedIndex,stopKey.SelectedIndex,pauseKey.SelectedIndex); SaveSettings(); }
        private void SaveSettings() {
            try {
                var cfg=new Dictionary<string,object> { {"method",method.SelectedIndex},{"res",resolution.SelectedIndex},{"fps",fps.SelectedIndex},{"quality",quality.SelectedIndex},{"format",format.SelectedIndex},{"folder",folder.Text},{"system",systemAudio.Checked},{"mic",microphone.Checked},{"separate",separate.Checked},{"outputId",outputId},{"outputName",outputLabel.Text},{"inputId",inputId},{"inputName",inputLabel.Text},{"systemVolume",(int)systemVolume.Value},{"micVolume",(int)micVolume.Value},{"tray",trayMode.Checked},{"keepParts",keepParts.Checked},{"startKey",startKey.SelectedIndex},{"stopKey",stopKey.SelectedIndex},{"pauseKey",pauseKey.SelectedIndex} };
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)); File.WriteAllText(settingsPath,new JavaScriptSerializer().Serialize(cfg),Encoding.UTF8);
            } catch { status.Text="Não foi possível salvar as preferências."; }
        }
        private static object Value(Dictionary<string,object> cfg,string key,object fallback) { object v; return cfg.TryGetValue(key,out v) && v!=null ? v : fallback; }
        private static void LoadCombo(Dictionary<string,object> cfg,string key,ComboBox c) { int v=Convert.ToInt32(Value(cfg,key,c.SelectedIndex)); if(v>=0 && v<c.Items.Count)c.SelectedIndex=v; }
        private void LoadSettings() {
            try {
                string path=File.Exists(settingsPath)?settingsPath:oldSettings; if(!File.Exists(path))return;
                var cfg=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(path));
                LoadCombo(cfg,"method",method); LoadCombo(cfg,"res",resolution); LoadCombo(cfg,"fps",fps); LoadCombo(cfg,"quality",quality); LoadCombo(cfg,"format",format); LoadCombo(cfg,"startKey",startKey); LoadCombo(cfg,"stopKey",stopKey); LoadCombo(cfg,"pauseKey",pauseKey);
                folder.Text=Convert.ToString(Value(cfg,"folder",folder.Text)); systemAudio.Checked=Convert.ToBoolean(Value(cfg,"system",false)); microphone.Checked=Convert.ToBoolean(Value(cfg,"mic",false)); separate.Checked=Convert.ToBoolean(Value(cfg,"separate",true)); trayMode.Checked=Convert.ToBoolean(Value(cfg,"tray",true)); keepParts.Checked=Convert.ToBoolean(Value(cfg,"keepParts",false));
                systemVolume.Value=Math.Max(0,Math.Min(100,Convert.ToInt32(Value(cfg,"systemVolume",100)))); micVolume.Value=Math.Max(0,Math.Min(100,Convert.ToInt32(Value(cfg,"micVolume",100))));
                outputId=Convert.ToString(Value(cfg,"outputId","")); inputId=Convert.ToString(Value(cfg,"inputId","")); outputLabel.Text=Convert.ToString(Value(cfg,"outputName","Padrão do Windows")); inputLabel.Text=Convert.ToString(Value(cfg,"inputName","Padrão do Windows"));
            } catch { status.Text="Preferências inválidas; confira as opções."; }
        }
        private static string FindFFmpeg() {
            string local=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe"); if(File.Exists(local))return local;
            foreach(string dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')) { try { if(String.IsNullOrWhiteSpace(dir))continue; string p=Path.Combine(dir.Trim().Trim('"'),"ffmpeg.exe"); if(File.Exists(p))return Path.GetFullPath(p); } catch {} }
            return null;
        }
        private static long Qpc100ns() { return (long)(Stopwatch.GetTimestamp()*(10000000.0/Stopwatch.Frequency)); }
        private static string Q(string s) { return "\""+s+"\""; } // generated file names and fixed FFmpeg filters only
        private static string Name(string path) { return Path.GetFileName(path); }
        private static bool Valid(string path) { try { return File.Exists(path) && new FileInfo(path).Length>1024; } catch { return false; } }
        private static long SizeOf(string path) { try { return new FileInfo(path).Length; } catch { return 0; } }
        private static void TryDelete(string path) { try { File.Delete(path); } catch {} }
        private void StartAudio(string name,bool loopback,string label,int gain) {
            var part=new AudioPart { Name=name, Label=label, Gain=gain, Capture=new AudioCapture(Path.Combine(outdir,name),loopback,loopback?outputId:inputId) };
            audio.Add(part); part.Capture.Start();
        }
        private void StopAudio() {
            foreach(var a in audio) a.Capture.RequestStop();
            foreach(var a in audio) {
                try { a.Capture.Join(); } catch(Exception ex) { warnings.Add(ex.Message); }
                if(!String.IsNullOrEmpty(a.Capture.Error)) warnings.Add(a.Label+": "+a.Capture.Error);
                try { File.AppendAllText(Path.ChangeExtension(log,"wasapi.log"),String.Format(Inv,"{0}: dispositivo={1}; quadros em pacotes sem flag SILENT={2}; ganho={3}%; erro={4}\r\n",a.Label,a.Capture.SelectedDevice,a.Capture.DataFrames,a.Gain,a.Capture.Error),Encoding.UTF8); } catch {}
            }
        }
        private Process Launch(string args,string report,bool input) {
            var psi=new ProcessStartInfo { FileName=ffmpeg,Arguments=args,WorkingDirectory=outdir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=input };
            psi.EnvironmentVariables["FFREPORT"]="file="+report+":level=32";
            var p=Process.Start(psi); if(p==null)throw new IOException("Não foi possível iniciar FFmpeg."); return p;
        }
        private void StartSegment() {
            bool resume=phase==Phase.Paused; if(!resume && phase!=Phase.Idle)return;
            try {
                ffmpeg=FindFFmpeg(); if(ffmpeg==null)throw new FileNotFoundException("FFmpeg não encontrado. Copie ffmpeg.exe para a pasta do LillacCam.");
                if(String.IsNullOrWhiteSpace(folder.Text))throw new IOException("Escolha uma pasta de destino.");
                outdir=Path.GetFullPath(folder.Text); Directory.CreateDirectory(outdir);
                audio.Clear(); warnings.Clear(); string ext=format.SelectedIndex==0?"mkv":"mp4";
                if(!resume) { SaveSettings(); stamp=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff",Inv); sessionFile=Path.Combine(outdir,"gravacao_"+stamp+"."+ext); segments.Clear(); elapsedTotal=TimeSpan.Zero; concatList=null; }
                string partStamp=stamp+"_parte"+(segments.Count+1).ToString("D4",Inv);
                string name="gravacao_"+partStamp+"."+ext; segmentFile=Path.Combine(outdir,name);
                bool withAudio=systemAudio.Checked||microphone.Checked;
                string rawName=withAudio?"gravacao_"+partStamp+".video."+ext:name;
                rawVideo=Path.Combine(outdir,rawName); string logName="diagnostico_"+partStamp+".log"; log=Path.Combine(outdir,logName);
                int rate=Int32.Parse((string)fps.SelectedItem,Inv);
                string scale;
                if(resolution.SelectedIndex==0)scale="pad=ceil(iw/2)*2:ceil(ih/2)*2,setsar=1,format=yuv420p";
                else { string[] dims=((string)resolution.SelectedItem).Split(new[]{" x "},StringSplitOptions.None); string w=dims[0],h=dims[1]; scale="scale="+w+":"+h+":flags=bicubic:force_original_aspect_ratio=decrease:force_divisible_by=2,pad="+w+":"+h+":(ow-iw)/2:(oh-ih)/2,setsar=1,format=yuv420p"; }
                string preset=quality.SelectedIndex>=3?"superfast":"ultrafast"; int crf=new[]{18,15,23,21,18}[quality.SelectedIndex];
                string capture=method.SelectedIndex==0?"-filter_complex "+Q("ddagrab=output_idx=0:framerate="+rate+",hwdownload,format=bgra,"+scale+"[v]")+" -map "+Q("[v]"):"-f gdigrab -framerate "+rate+" -draw_mouse 1 -i desktop -vf "+Q(scale);
                string extra=ext=="mp4"?"-movflags +frag_keyframe+empty_moov+default_base_moof":"";
                string args="-hide_banner -loglevel info -report -n "+capture+" -an -c:v libx264 -preset "+preset+" -crf "+crf+" -threads 2 -g "+(rate*2)+" -pix_fmt yuv420p "+extra+" "+Q(rawName);
                if(systemAudio.Checked)StartAudio("gravacao_"+partStamp+".computador.wav",true,"Computador",(int)systemVolume.Value);
                if(microphone.Checked)StartAudio("gravacao_"+partStamp+".microfone.wav",false,"Microfone",(int)micVolume.Value);
                videoOrigin=Qpc100ns(); proc=Launch(args,logName,true); phase=Phase.Capture; segmentClock.Restart(); stopRequested=false;pauseRequested=false;segmentElapsed=TimeSpan.Zero;
                UpdateControls(); status.Text="Iniciando captura..."; MinimizeRecorder(); timer.Start();
            } catch(Exception ex) { StopAudio(); EndSession(ex.Message,true); }
        }
        private void RequestEnd(bool toPause) {
            if(phase!=Phase.Capture || stopRequested || proc==null || proc.HasExited)return;
            try { pauseRequested=toPause; segmentElapsed=segmentClock.Elapsed; proc.StandardInput.WriteLine("q"); proc.StandardInput.Flush(); stopRequested=true; UpdateControls(); status.Text=toPause?"Preparando pausa...":"Finalizando arquivo..."; }
            catch(Exception ex) { ShowError(ex.Message); }
        }
        private void TogglePause() { if(phase==Phase.Paused)StartSegment(); else RequestEnd(true); }
        private void StopRecording() { if(phase==Phase.Paused)StartJoin(); else RequestEnd(false); }
        private void StartMux() {
            var usable=audio.Where(a=>!a.Capture.IsRunning && SizeOf(Path.Combine(outdir,a.Name))>128).ToList();
            if(usable.Count==0)throw new IOException("Nenhuma faixa de áudio utilizável. O vídeo original foi preservado.");
            if(usable.Count!=audio.Count)warnings.Add("Uma ou mais fontes de áudio não foram recuperadas.");
            string cmd="-hide_banner -loglevel info -report -n -i "+Q(Name(rawVideo));
            var filters=new List<string>(); string maps="-map 0:v:0", metadata=""; int i=0;
            foreach(var a in usable) {
                i++; double pre=Math.Max(0.0,(videoOrigin-a.Capture.Origin)/10000000.0);
                cmd+=" -ss "+pre.ToString("0.000000",Inv)+" -i "+Q(a.Name);
                string gain=a.Gain==100?"":",volume="+(a.Gain/100.0).ToString("0.00",Inv);
                filters.Add("["+i+":a]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo,asetpts=PTS-STARTPTS"+gain+",apad[a"+i+"]");
            }
            if(usable.Count==2) {
                if(separate.Checked) { filters.Add("[a1]asplit=2[m1][s1];[a2]asplit=2[m2][s2];[m1][m2]amix=inputs=2:duration=longest:normalize=1[mix]"); maps+=" -map \"[mix]\" -map \"[s1]\" -map \"[s2]\""; metadata="-metadata:s:a:0 title=\"Mix\" -metadata:s:a:0 handler_name=\"Mix\" -metadata:s:a:1 title=\"Computador\" -metadata:s:a:1 handler_name=\"Computador\" -metadata:s:a:2 title=\"Microfone\" -metadata:s:a:2 handler_name=\"Microfone\" -disposition:a:0 default -disposition:a:1 0 -disposition:a:2 0"; }
                else { filters.Add("[a1][a2]amix=inputs=2:duration=longest:normalize=1[mix]"); maps+=" -map \"[mix]\""; metadata="-metadata:s:a:0 title=\"Mix\" -metadata:s:a:0 handler_name=\"Mix\""; }
            } else { maps+=" -map \"[a1]\""; metadata="-metadata:s:a:0 title="+Q(usable[0].Label)+" -metadata:s:a:0 handler_name="+Q(usable[0].Label); }
            string mov=Path.GetExtension(segmentFile)==".mp4"?"-movflags +faststart":"";
            cmd+=" -filter_complex "+Q(String.Join(";",filters))+" "+maps+" -c:v copy -c:a aac -b:a 160k -shortest "+metadata+" "+mov+" "+Q(Name(segmentFile));
            proc=Launch(cmd,Path.GetFileNameWithoutExtension(log)+"_audio.log",false); phase=Phase.Mux; UpdateControls(); status.Text="Finalizando áudio e vídeo (sem recodificar o vídeo)...";
        }
        private void CompleteSegment() {
            segments.Add(segmentFile); elapsedTotal+=segmentElapsed;
            if(pauseRequested) { phase=Phase.Paused;timer.Stop();UpdateControls();status.Text="Pausado | retome pelo atalho ou menu da bandeja.";sizeLabel.Text="Tempo gravado: "+TimeText(elapsedTotal)+" | Pausado"; }
            else StartJoin();
        }
        private void StartJoin() {
            try {
                if(segments.Count==0)throw new IOException("Nenhum trecho válido.");
                if(segments.Count==1) { File.Move(segments[0],sessionFile); EndSession("Arquivo salvo: "+Name(sessionFile),false); return; }
                concatList=Path.Combine(outdir,"gravacao_"+stamp+".ffconcat");
                var lines=new List<string>{"ffconcat version 1.0"}; lines.AddRange(segments.Select(p=>"file '"+Name(p)+"'")); File.WriteAllLines(concatList,lines,Encoding.ASCII);
                string mov=Path.GetExtension(sessionFile)==".mp4"?"-movflags +faststart":"";
                proc=Launch("-hide_banner -loglevel info -report -n -f concat -safe 1 -i "+Q(Name(concatList))+" -map 0 -c copy "+mov+" "+Q(Name(sessionFile)),"diagnostico_"+stamp+"_uniao.log",false);
                phase=Phase.Join;UpdateControls();status.Text="Unindo trechos sem recodificar...";timer.Start();
            } catch(Exception ex) { EndSession("Falha ao unir trechos: "+ex.Message,true); }
        }
        private void EndSession(string message,bool failed) {
            phase=Phase.Idle;timer.Stop();segmentClock.Stop();stopRequested=false;UpdateControls();status.Text=message;RestoreRecorder();
            if(failed)ShowError(message+"\nOs trechos e arquivos intermediários foram preservados na pasta de saída.");
        }
        private static string TimeText(TimeSpan t) { return String.Format(Inv,"{0:00}:{1:00}:{2:00}",(long)t.TotalHours,t.Minutes,t.Seconds); }
        private void TickRecorder() {
            if(proc==null){timer.Stop();return;}
            if(proc.HasExited) {
                int code=proc.ExitCode;proc.Dispose();proc=null;
                if(phase==Phase.Capture) {
                    if(!stopRequested){segmentElapsed=segmentClock.Elapsed;pauseRequested=false;} segmentClock.Stop();StopAudio();
                    if(code==0 && Valid(rawVideo) && audio.Count>0) { try{StartMux();return;}catch(Exception ex){warnings.Add(ex.Message);code=-1;} }
                    if(code==0 && Valid(rawVideo))CompleteSegment(); else EndSession("Captura/finalização encerrada com erro ("+code+"). Consulte "+log+". "+String.Join("; ",warnings),true);
                } else if(phase==Phase.Mux) {
                    if(code==0 && Valid(segmentFile) && warnings.Count==0) { TryDelete(rawVideo); foreach(var a in audio)TryDelete(Path.Combine(outdir,a.Name)); CompleteSegment(); }
                    else if(code==0 && Valid(segmentFile))EndSession("Trecho salvo com avisos; união cancelada para proteger as faixas. "+String.Join("; ",warnings),true);
                    else EndSession("Falha ao unir áudio ("+code+"). Consulte o log de áudio.",true);
                } else if(phase==Phase.Join) {
                    if(code==0 && Valid(sessionFile)) {
                        string message="Arquivo salvo: "+Name(sessionFile);
                        if(!keepParts.Checked) { bool cleanupFailed=false; foreach(string piece in segments) { try{File.Delete(piece);}catch{cleanupFailed=true;} } if(!cleanupFailed && concatList!=null){try{File.Delete(concatList);}catch{cleanupFailed=true;}} if(cleanupFailed)message+=" | Alguns temporários não puderam ser removidos."; }
                        EndSession(message,false);
                    } else EndSession("Falha ao unir trechos ("+code+"). Consulte o log de união.",true);
                }
                return;
            }
            if(phase==Phase.Capture && !stopRequested) {
                var elapsed=elapsedTotal+segmentClock.Elapsed; double mb=(SizeOf(rawVideo)+segments.Sum(p=>SizeOf(p)))/1000000.0;
                int tracks=audio.Count==2 && separate.Checked?3:audio.Count>0?1:0;
                double perMin=elapsed.TotalSeconds>2?mb*60/elapsed.TotalSeconds+1.2*tracks:0;
                sizeLabel.Text=String.Format("Tempo: {0} | Vídeo: {1:N1} MB | ~{2:N1} MB/min",TimeText(elapsed),mb,perMin);
                status.Text=audio.Any(a=>!String.IsNullOrEmpty(a.Capture.Error))?"Aviso: falha no áudio. O vídeo continua sendo gravado.":"Capturando...";
            }
        }
        private void ClosingRecorder(object sender,FormClosingEventArgs e) {
            if(phase!=Phase.Idle) { e.Cancel=true; if(phase==Phase.Paused || (phase==Phase.Capture && !stopRequested))StopRecording(); RestoreRecorder();return; }
            SaveSettings();
        }
        protected override void Dispose(bool disposing) {
            if(disposing) { timer.Dispose(); if(tray!=null){tray.Visible=false;tray.Dispose();} if(menu!=null)menu.Dispose(); if(appIcon!=null)appIcon.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
