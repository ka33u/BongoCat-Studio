using System;
using System.IO;
using System.Runtime.InteropServices;

namespace BongoCatWin
{
    public sealed class SoundSynth : IDisposable
    {
        public static readonly SoundSynth Shared = new SoundSynth();

        private GCHandle _bongoLowHandle;
        private GCHandle _bongoHighHandle;
        private GCHandle _keyThockHandle;
        private GCHandle _switchChimeHandle;
        private bool _disposed;

        private SoundSynth()
        {
            const int sampleRate = 44100;
            byte[] bongoLow = BuildDrumWav(185.0, 65.0, 0.14, sampleRate);
            byte[] bongoHigh = BuildDrumWav(275.0, 85.0, 0.12, sampleRate);
            byte[] keyThock = BuildKeyClickWav(0.045, sampleRate);
            byte[] switchChime = BuildChimeWav(0.24, sampleRate);

            _bongoLowHandle = GCHandle.Alloc(bongoLow, GCHandleType.Pinned);
            _bongoHighHandle = GCHandle.Alloc(bongoHigh, GCHandleType.Pinned);
            _keyThockHandle = GCHandle.Alloc(keyThock, GCHandleType.Pinned);
            _switchChimeHandle = GCHandle.Alloc(switchChime, GCHandleType.Pinned);
        }

        public void PlayBongo(bool isRight)
        {
            if (!AppSettings.Shared.EnableSound || _disposed) return;
            PlayPinned(isRight ? _bongoHighHandle : _bongoLowHandle);
        }

        public void PlayKeyThock()
        {
            if (!AppSettings.Shared.EnableSound || _disposed) return;
            PlayPinned(_keyThockHandle);
        }

        public void PlaySwitchChime()
        {
            if (!AppSettings.Shared.EnableSound || _disposed) return;
            PlayPinned(_switchChimeHandle);
        }

        private static void PlayPinned(GCHandle handle)
        {
            try
            {
                if (!handle.IsAllocated) return;
                NativeMethods.PlaySound(
                    handle.AddrOfPinnedObject(),
                    IntPtr.Zero,
                    NativeMethods.SND_MEMORY | NativeMethods.SND_ASYNC | NativeMethods.SND_NODEFAULT
                );
            }
            catch
            {
                // Ignore audio device errors
            }
        }

        private static byte[] BuildDrumWav(double baseFreq, double pitchDrop, double duration, int sampleRate)
        {
            int count = (int)(duration * sampleRate);
            short[] samples = new short[count];
            Random rng = new Random(42);
            double phase = 0;

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-t * 24.0);
                double freq = baseFreq + pitchDrop * Math.Exp(-t * 48.0);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double body = Math.Sin(phase) * 0.72 + Math.Sin(phase * 1.52) * 0.18;
                double slap = (t < 0.008) ? ((rng.NextDouble() * 2.0 - 1.0) * 0.22 * (1.0 - t / 0.008)) : 0.0;
                double val = (body + slap) * env * 0.48;
                samples[i] = FloatToPcm16(val);
            }
            return EncodeWav(samples, sampleRate);
        }

        private static byte[] BuildKeyClickWav(double duration, int sampleRate)
        {
            int count = (int)(duration * sampleRate);
            short[] samples = new short[count];
            Random rng = new Random(99);

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-t * 95.0);
                double thock = Math.Sin(2.0 * Math.PI * 420.0 * t) * 0.45 + Math.Sin(2.0 * Math.PI * 1250.0 * t) * 0.25;
                double click = (t < 0.004) ? (rng.NextDouble() * 1.2 - 0.6) : 0.0;
                double val = (thock + click) * env * 0.28;
                samples[i] = FloatToPcm16(val);
            }
            return EncodeWav(samples, sampleRate);
        }

        private static byte[] BuildChimeWav(double duration, int sampleRate)
        {
            int count = (int)(duration * sampleRate);
            short[] samples = new short[count];

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-t * 14.0);
                double f1 = Math.Sin(2.0 * Math.PI * 587.33 * t) * env;
                double f2 = (t > 0.06) ? Math.Sin(2.0 * Math.PI * 880.0 * (t - 0.06)) * Math.Exp(-(t - 0.06) * 14.0) : 0.0;
                double val = (f1 + f2) * 0.30;
                samples[i] = FloatToPcm16(val);
            }
            return EncodeWav(samples, sampleRate);
        }

        private static short FloatToPcm16(double sample)
        {
            if (sample > 1.0) sample = 1.0;
            if (sample < -1.0) sample = -1.0;
            return (short)(sample * 32767.0);
        }

        private static byte[] EncodeWav(short[] samples, int sampleRate)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int byteCount = samples.Length * 2;
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + byteCount);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(byteCount);
                for (int i = 0; i < samples.Length; i++)
                {
                    bw.Write(samples[i]);
                }
                return ms.ToArray();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { NativeMethods.PlaySound(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
            if (_bongoLowHandle.IsAllocated) _bongoLowHandle.Free();
            if (_bongoHighHandle.IsAllocated) _bongoHighHandle.Free();
            if (_keyThockHandle.IsAllocated) _keyThockHandle.Free();
            if (_switchChimeHandle.IsAllocated) _switchChimeHandle.Free();
        }
    }
}
