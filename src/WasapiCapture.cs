// SPDX-License-Identifier: MIT
// Native Windows Core Audio capture; no third-party DLLs required.
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GpuRecorder {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey { public Guid format; public uint id; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, IntPtr value);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice {
        [PreserveSig] int Activate(ref Guid iid, int context, IntPtr activation, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore store);
        [PreserveSig] int GetId(out IntPtr id);
        [PreserveSig] int GetState(out uint state);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioClient {
        [PreserveSig] int Initialize(int share, uint flags, long duration, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int share, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long normal, out long minimum);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }
    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioCaptureClient {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong position, out ulong qpc);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
    public sealed class AudioEndpoint {
        public string Id { get; private set; }
        public string Name { get; private set; }
        public AudioEndpoint(string id, string name) { Id = id; Name = name; }
        public override string ToString() { return Name; }
    }
    public sealed class AudioCapture {
        [DllImport("ole32.dll")] private static extern int PropVariantClear(IntPtr value);
        private static string DeviceId(IMMDevice dev) {
            IntPtr ptr = IntPtr.Zero;
            try { Check(dev.GetId(out ptr)); return Marshal.PtrToStringUni(ptr); }
            finally { if (ptr != IntPtr.Zero) Marshal.FreeCoTaskMem(ptr); }
        }
        private static string DeviceName(IMMDevice dev) {
            IPropertyStore store = null;
            IntPtr pv = Marshal.AllocCoTaskMem(24);
            for (int i = 0; i < 24; i++) Marshal.WriteByte(pv, i, 0);
            try {
                Check(dev.OpenPropertyStore(0, out store));
                PropertyKey key = new PropertyKey { format = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), id = 14 };
                Check(store.GetValue(ref key, pv));
                if (Marshal.ReadInt16(pv) == 31) return Marshal.PtrToStringUni(Marshal.ReadIntPtr(pv, 8));
                return DeviceId(dev);
            } catch { return DeviceId(dev); }
            finally { PropVariantClear(pv); Marshal.FreeCoTaskMem(pv); Free(store); }
        }
        public static AudioEndpoint[] ListOutputs() { return ListEndpoints(0); }
        public static AudioEndpoint[] ListInputs() { return ListEndpoints(1); }
        private static AudioEndpoint[] ListEndpoints(int flow) {
            IMMDeviceEnumerator en = null; IMMDeviceCollection collection = null;
            List<AudioEndpoint> result = new List<AudioEndpoint>();
            try {
                en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                Check(en.EnumAudioEndpoints(flow, 1, out collection));
                uint count; Check(collection.GetCount(out count));
                for (uint i = 0; i < count; i++) {
                    IMMDevice dev = null;
                    try { Check(collection.Item(i, out dev)); result.Add(new AudioEndpoint(DeviceId(dev), DeviceName(dev))); }
                    finally { Free(dev); }
                }
                return result.ToArray();
            } finally { Free(collection); Free(en); }
        }
        private readonly string path;
        private readonly bool loopback;
        private readonly string endpointId;
        public string SelectedDevice { get; private set; }
        public long DataFrames { get; private set; }
        private Thread worker;
        private readonly ManualResetEvent ready = new ManualResetEvent(false);
        private volatile bool stopping;
        private volatile string error;
        private long origin;
        public string Error { get { return error; } }
        public long Origin { get { return Interlocked.Read(ref origin); } }
        public bool IsRunning { get { return worker != null && worker.IsAlive; } }
        public AudioCapture(string path, bool loopback) : this(path, loopback, "") { }
        public AudioCapture(string path, bool loopback, string endpointId) { this.path = path; this.loopback = loopback; this.endpointId = endpointId; }
        public void Start() {
            worker = new Thread(Run); worker.IsBackground = true; worker.SetApartmentState(ApartmentState.MTA); worker.Start();
            if (!ready.WaitOne(5000)) { stopping = true; throw new TimeoutException("WASAPI: tempo limite de inicializacao."); }
            if (error != null) throw new InvalidOperationException(error);
        }
        public void RequestStop() { stopping = true; }
        public void Join() { if (worker != null && !worker.Join(5000)) throw new TimeoutException("WASAPI: tempo limite ao finalizar."); }
        private static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
        private static void Free(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        private static long Now100ns() { return (long)(Stopwatch.GetTimestamp() * (10000000.0 / Stopwatch.Frequency)); }
        private static void Silence(BinaryWriter writer, long frames, int block, byte[] zeros) {
            long bytes = frames * block;
            while (bytes > 0) { int n = (int)Math.Min(bytes, zeros.Length); writer.Write(zeros, 0, n); bytes -= n; }
        }
        private void Run() {
            IMMDeviceEnumerator en = null; IMMDevice dev = null; IAudioClient ac = null; IAudioCaptureClient cap = null;
            IntPtr fmt = IntPtr.Zero; BinaryWriter bw = null; long dataStart = 0, dataSizePos = 0, factPos = 0, written = 0; int block = 0, rate = 0;
            bool running = false; byte[] zeros = new byte[65536];
            try {
                en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                if (!String.IsNullOrEmpty(endpointId)) Check(en.GetDevice(endpointId, out dev));
                else Check(en.GetDefaultAudioEndpoint(loopback ? 0 : 1, 0, out dev)); // eConsole
                uint state; Check(dev.GetState(out state));
                if (state != 1) throw new InvalidOperationException("Dispositivo de audio inativo. Selecione uma entrada ou saida ativa.");
                SelectedDevice = DeviceName(dev);
                Guid iid = typeof(IAudioClient).GUID; object obj;
                Check(dev.Activate(ref iid, 23, IntPtr.Zero, out obj)); ac = (IAudioClient)obj;
                Check(ac.GetMixFormat(out fmt));
                int tag = (ushort)Marshal.ReadInt16(fmt, 0);
                rate = Marshal.ReadInt32(fmt, 4); block = (ushort)Marshal.ReadInt16(fmt, 12);
                int bits = (ushort)Marshal.ReadInt16(fmt, 14); int extra = (ushort)Marshal.ReadInt16(fmt, 16);
                if (rate <= 0 || block <= 0 || extra > 1024) throw new InvalidDataException("Formato de audio invalido.");
                if (tag == 1 && bits == 8) for (int i = 0; i < zeros.Length; i++) zeros[i] = 128;
                int fmtSize = 18 + extra; byte[] format = new byte[fmtSize]; Marshal.Copy(fmt, format, 0, fmtSize);
                Check(ac.Initialize(0, loopback ? 0x00020000u : 0u, 1000000, 0, fmt, IntPtr.Zero));
                iid = typeof(IAudioCaptureClient).GUID; Check(ac.GetService(ref iid, out obj)); cap = (IAudioCaptureClient)obj;
                bw = new BinaryWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 65536));
                bw.Write(new byte[]{82,73,70,70}); bw.Write(0u); bw.Write(new byte[]{87,65,86,69,102,109,116,32}); bw.Write(fmtSize); bw.Write(format); if ((fmtSize & 1) != 0) bw.Write((byte)0);
                if (tag != 1) { bw.Write(new byte[]{102,97,99,116}); bw.Write(4); factPos = bw.BaseStream.Position; bw.Write(0u); }
                bw.Write(new byte[]{100,97,116,97}); dataSizePos = bw.BaseStream.Position; bw.Write(0u); dataStart = bw.BaseStream.Position;
                Check(ac.Start()); running = true; Interlocked.Exchange(ref origin, Now100ns()); ready.Set();
                while (!stopping) {
                    uint next; Check(cap.GetNextPacketSize(out next));
                    while (next != 0) {
                        IntPtr ptr; uint frames, flags; ulong position, qpc;
                        Check(cap.GetBuffer(out ptr, out frames, out flags, out position, out qpc));
                        try {
                            // QPC timestamp is in 100-ns units. Pad gaps (including idle loopback).
                            long at = (flags & 4u) == 0 && qpc != 0 ? (long)qpc : Now100ns() - (long)(frames * 10000000.0 / rate);
                            long target = Math.Max(0, (long)Math.Round((at - Origin) * (rate / 10000000.0)));
                            long now = Now100ns();
                            if (at > now + 1000000L || at < Origin - 50000000L) target = Math.Max(0, (long)((now - Origin) * (rate / 10000000.0)) - frames);
                            long gap = target - written;
                            if ((Math.Max(written, target) + frames) * block > 0xE0000000L) throw new IOException("Limite de arquivo WAV temporario atingido.");
                            // Do not insert tiny timestamp jitter between contiguous packets.
                            if (gap > rate / 100) { Silence(bw, gap, block, zeros); written += gap; }
                            int bytes = checked((int)frames * block);
                            if ((flags & 2u) != 0 || ptr == IntPtr.Zero) Silence(bw, frames, block, zeros);
                            else { byte[] buf = new byte[bytes]; Marshal.Copy(ptr, buf, 0, bytes); bw.Write(buf); DataFrames += frames; }
                            written += frames;
                            if (written * block > 0xE0000000L) throw new IOException("Limite de arquivo WAV temporario atingido.");
                        } finally { Check(cap.ReleaseBuffer(frames)); }
                        Check(cap.GetNextPacketSize(out next));
                    }
                    Thread.Sleep(8);
                }
                long end = (long)((Now100ns() - Origin) * (rate / 10000000.0));
                if (end > written) {
                    long safeEnd = Math.Min(end, 0xE0000000L / block);
                    if (safeEnd > written) { Silence(bw, safeEnd - written, block, zeros); written = safeEnd; }
                    if (safeEnd < end) throw new IOException("Limite de arquivo WAV temporario atingido.");
                }
            } catch (Exception e) { error = e.Message; }
            finally {
                ready.Set();
                if (running) { try { ac.Stop(); } catch {} }
                if (bw != null) {
                    try {
                        long size = bw.BaseStream.Position - dataStart;
                        if (dataStart > 0 && size >= 0 && size < UInt32.MaxValue - dataStart - 2) {
                            if ((size & 1) != 0) bw.Write((byte)0);
                            long total = bw.BaseStream.Position;
                            bw.BaseStream.Position = 4; bw.Write((uint)(total - 8));
                            bw.BaseStream.Position = dataSizePos; bw.Write((uint)size);
                            if (factPos != 0) { bw.BaseStream.Position = factPos; bw.Write((uint)written); }
                        }
                        bw.Dispose();
                    } catch (Exception e) { error = e.Message; }
                }
                if (fmt != IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
                Free(cap); Free(ac); Free(dev); Free(en);
            }
        }
    }
}
