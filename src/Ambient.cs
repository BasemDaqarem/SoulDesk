using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

/// <summary>What is going on around her on the computer: sound, power, the user's presence.</summary>
sealed class Ambient {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator { }
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }
    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice {
        [PreserveSig] int Activate(ref Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }
    [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid Id; public int Pid; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct PropVariant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public uint Number; }

    /// <summary>The sound output in use: its identifier, and whether Windows calls it headphones or a headset.</summary>
    public static bool DefaultOutput(out string id, out bool headphones) {
        id = null; headphones = false;
        IMMDevice device = null; IPropertyStore store = null;
        try {
            // Asked every two seconds: the list of devices is opened once and kept, and what is taken from it is given back at once.
            if (outputs == null) outputs = (IMMDeviceEnumerator)new DeviceEnumerator();
            if (outputs.GetDefaultAudioEndpoint(0 /* playback */, 1 /* multimedia */, out device) != 0 || device == null) return false;
            if (device.GetId(out id) != 0 || id == null) return false;
            if (device.OpenPropertyStore(0 /* read */, out store) == 0 && store != null) {
                var formFactor = new PropertyKey { Id = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), Pid = 0 };
                PropVariant value;
                if (store.GetValue(ref formFactor, out value) == 0 && value.Type == 19 /* VT_UI4 */) headphones = value.Number == 3 || value.Number == 5;
            }
            return true;
        } catch (COMException) { outputs = null; return false; } catch (InvalidCastException) { outputs = null; return false; }
        finally {
            if (store != null) Marshal.ReleaseComObject(store);
            if (device != null) Marshal.ReleaseComObject(device);
        }
    }
    [ThreadStatic] static IMMDeviceEnumerator outputs;
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }

    IAudioMeterInformation meter;
    long meterAt = long.MinValue / 2;
    int heard, samples;                 // of the last samples, how many had sound
    long activeSince = -1, lastSeen;    // the current stretch of continuous use

    public float Peak { get; private set; }
    /// <summary>Sound has been playing nearly without a pause for about ten seconds.</summary>
    public bool Music { get; private set; }
    public const int Plugged = 1, Unplugged = 2, Charged = 3;
    int powerEvent, wasOnline = -1; bool wasFull;
    /// <summary>The charger was connected, disconnected, or the battery became full since the last call (else 0).</summary>
    public int TakePowerEvent() { int e = powerEvent; powerEvent = 0; return e; }

    // Typing is recognised from its rhythm alone: new input arrives while the pointer stays where it is.
    // No key is ever read.
    public const int TypingAfterMs = 10000;     // steady typing for this long counts
    public const int TypingPauseMs = 2500;      // a pause longer than this ends the spell
    uint inputTick; System.Drawing.Point pointer;
    long keysNow, lastBeat = long.MinValue / 2, spellStart;
    /// <summary>The keyboard has been in steady use for ten seconds and still is.</summary>
    public bool Typing { get { return keysNow - lastBeat <= TypingPauseMs && lastBeat - spellStart >= TypingAfterMs; } }
    /// <summary>Called on every tick of the window.</summary>
    public void Keys(long now) {
        uint tick = Native.LastInputTick();
        System.Drawing.Point at = Cursor.Position;
        // A click with a still pointer is input too, but it is not typing.
        if (GetAsyncKeyState(1) != 0 || GetAsyncKeyState(2) != 0 || GetAsyncKeyState(4) != 0) clickUntil = now + 300;
        if (tick != inputTick && at == pointer && now >= clickUntil) Beat(now);
        inputTick = tick; pointer = at; keysNow = now;
    }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int mouseButton);
    long clickUntil;
    /// <summary>For the trial: typing or silence as told, without looking at the real keyboard.</summary>
    public void Pretend(long now, bool typing) { if (typing) Beat(now); else keysNow = now; }
    /// <summary>One sign of keyboard use at this time.</summary>
    public void Beat(long now) {
        if (now - lastBeat > TypingPauseMs) spellStart = now;
        lastBeat = now; keysNow = now;
    }

    public bool BatteryLow { get; private set; }
    public bool OnBattery { get; private set; }
    const long SongGapMs = 60000;
    long soundAt = long.MinValue / 2, askedAt = -1;       // when music was last heard, and when that was last asked
    /// <summary>Asked at every look, with whether music plays: does it begin? After a minute without any: the breath between two songs, or in somebody's talk, is no beginning.</summary>
    public bool SongBegins(bool playing, long now) {
        if (askedAt >= 0 && now - askedAt > 5000) soundAt += now - askedAt;       // time in which she did not listen (paused, or the computer asleep) was not silence
        askedAt = now;
        bool begins = playing && now - soundAt > SongGapMs;
        if (playing) soundAt = now;
        return begins;
    }

    /// <summary>Minutes the user has been at the computer without a real pause.</summary>
    public int WorkMinutes(long now) { return activeSince < 0 ? 0 : (int)((now - activeSince) / 60000); }
    public void RestTaken(long now) { activeSince = now; }

    /// <summary>Called about twice a second.</summary>
    public void Sample(long now, uint idleMs, bool listen) {
        if (now - lastSeen > 180000) activeSince = -1;             // three minutes away is a pause, also when she did not look meanwhile (paused, or the computer asleep)
        if (idleMs < 5000) { if (activeSince < 0) activeSince = now; lastSeen = now; }
        PowerStatus power = SystemInformation.PowerStatus;
        OnBattery = power.PowerLineStatus == PowerLineStatus.Offline;
        int online = OnBattery ? 0 : 1;
        bool full = !OnBattery && power.BatteryLifePercent >= .995f && (power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
        if (wasOnline >= 0 && online != wasOnline) powerEvent = online == 1 ? Plugged : Unplugged;
        else if (wasOnline >= 0 && full && !wasFull) powerEvent = Charged;
        wasOnline = online; wasFull = full;

        BatteryLow = OnBattery && power.BatteryLifePercent > 0 && power.BatteryLifePercent <= .15f;
        if (!listen) { Music = Video = false; heard = samples = loudRun = 0; return; }
        Peak = pretend ? (pretendSound ? .2f : 0f) : ReadPeak(now);
        bool loud = Peak > .015f;
        samples = Math.Min(samples + 1, 22);
        heard = Math.Max(0, Math.Min(22, heard + (loud ? 1 : -3)));
        loudRun = loud ? Math.Min(loudRun + 1, 1000) : 0;
        Music = samples >= 22 && heard >= 19;
        keptOn = pretend ? pretendKept : ScreenKeptOn();
        Video = Music && keptOn;
        if (Video) videoAt = now;
    }

    int loudRun; bool keptOn; long videoAt = long.MinValue / 2;
    bool pretend, pretendSound, pretendKept;
    /// <summary>A program keeps the display on (read together with the sound).</summary>
    public bool KeptOn { get { return keptOn; } }
    /// <summary>When Video was last true.</summary>
    public long VideoAt { get { return videoAt; } }
    /// <summary>Sound without a single gap for about ten seconds: not a quiet scene.</summary>
    public bool Steady { get { return loudRun >= 22; } }
    /// <summary>For the trial and the checks: sound and "display kept on" as told, without listening to the computer.</summary>
    public void PretendVideo(bool sound, bool kept) { pretend = true; pretendSound = sound; pretendKept = kept; }
    /// <summary>For the trial: as if this sound had been going for ten seconds already.</summary>
    public void Prime() { samples = 22; heard = pretendSound ? 22 : 0; loudRun = pretendSound ? 22 : 0; }

    /// <summary>Sound is playing while a program keeps the screen on, as players and browsers do for a running video.</summary>
    public bool Video { get; private set; }
    /// <summary>True while any program asks Windows to keep the display on.</summary>
    public static bool ScreenKeptOn() {
        uint state;
        try { return CallNtPowerInformation(16 /* SystemExecutionState */, IntPtr.Zero, 0, out state, 4) == 0 && (state & 2 /* ES_DISPLAY_REQUIRED */) != 0; }
        catch (Exception) { return false; }
    }
    [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level, IntPtr input, int inputSize, out uint output, int outputSize);

    float ReadPeak(long now) {
        try {
            if (meter == null) {
                if (now - meterAt < 15000) return 0;       // no output device: look again later
                meterAt = now;
                var enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
                IMMDevice device; object instance;
                Guid id = typeof(IAudioMeterInformation).GUID;
                if (enumerator.GetDefaultAudioEndpoint(0 /* playback */, 1 /* multimedia */, out device) != 0 || device == null) return 0;
                if (device.Activate(ref id, 23 /* CLSCTX_ALL */, IntPtr.Zero, out instance) != 0) return 0;
                meter = (IAudioMeterInformation)instance;
            } else if (now - meterAt > 60000) { meter = null; return Peak; }   // follow a change of output device
            float peak;
            if (meter.GetPeakValue(out peak) != 0) { meter = null; return 0; }
            return peak;
        } catch (COMException) { meter = null; return 0; } catch (InvalidCastException) { meter = null; return 0; }
    }
}
