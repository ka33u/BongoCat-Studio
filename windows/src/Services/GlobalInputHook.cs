using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BongoCatWin
{
    public sealed class GlobalInputHook : IDisposable
    {
        private struct KeyZone
        {
            public bool IsRight;
            public float Column;
            public int VisualIndex;

            public KeyZone(bool isRight, float column, int visualIndex)
            {
                IsRight = isRight;
                Column = column;
                VisualIndex = visualIndex;
            }
        }

        private readonly AnimationEngine _engine = AnimationEngine.Shared;
        private readonly AppSettings _settings = AppSettings.Shared;
        private readonly HashSet<uint> _pressedVkCodes = new HashSet<uint>();

        private IntPtr _keyboardHookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private NativeMethods.LowLevelHookProc _keyboardProc;
        private NativeMethods.LowLevelHookProc _mouseProc;
        private Timer _demoTimer;
        private bool _disposed;

        private static readonly Dictionary<uint, KeyZone> VkMapping = BuildVkMapping();

        public GlobalInputHook()
        {
            _keyboardProc = KeyboardHookCallback;
            _mouseProc = MouseHookCallback;
            _settings.Changed += OnSettingsChanged;
        }

        public void Start()
        {
            IntPtr hMod = IntPtr.Zero;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                if (curModule != null)
                {
                    hMod = NativeMethods.GetModuleHandle(curModule.ModuleName);
                }
            }

            _keyboardHookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
            _mouseHookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _mouseProc, hMod, 0);

            _demoTimer = new Timer();
            _demoTimer.Interval = 160;
            _demoTimer.Tick += OnDemoTick;
            UpdateDemoState();
        }

        private void OnSettingsChanged()
        {
            UpdateDemoState();
        }

        private void UpdateDemoState()
        {
            if (_demoTimer == null) return;
            if (_settings.DemoMode)
            {
                if (!_demoTimer.Enabled) _demoTimer.Start();
            }
            else
            {
                if (_demoTimer.Enabled) _demoTimer.Stop();
            }
        }

        private void OnDemoTick(object sender, EventArgs e)
        {
            _engine.TriggerDemoBeat();
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                uint vk = info.vkCode;

                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    // Avoid spamming repeats while key is continuously held
                    if (_pressedVkCodes.Add(vk))
                    {
                        HandleKeyDown(vk);
                    }
                }
                else if (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP)
                {
                    _pressedVkCodes.Remove(vk);
                    HandleKeyUp(vk);
                }
            }

            return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                if (msg == NativeMethods.WM_MOUSEMOVE)
                {
                    UpdateNormalizedMouse(info.pt.x, info.pt.y);
                }
                else if (msg == NativeMethods.WM_LBUTTONDOWN)
                {
                    UpdateNormalizedMouse(info.pt.x, info.pt.y);
                    _engine.TriggerMouseClick(false, true);
                }
                else if (msg == NativeMethods.WM_LBUTTONUP)
                {
                    _engine.TriggerMouseClick(false, false);
                }
                else if (msg == NativeMethods.WM_RBUTTONDOWN)
                {
                    UpdateNormalizedMouse(info.pt.x, info.pt.y);
                    _engine.TriggerMouseClick(true, true);
                }
                else if (msg == NativeMethods.WM_RBUTTONUP)
                {
                    _engine.TriggerMouseClick(true, false);
                }
            }

            return NativeMethods.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private void HandleKeyDown(uint vk)
        {
            const uint VK_SPACE = 0x20;
            KeyZone zone;
            if (VkMapping.TryGetValue(vk, out zone))
            {
                _engine.TriggerKeyPress(zone.IsRight, false, zone.Column, zone.VisualIndex);
            }
            else if (vk == VK_SPACE)
            {
                _engine.TriggerKeyPress(false, true, 0.50f, 14);
            }
            else
            {
                bool right = (vk % 2 == 1);
                _engine.TriggerKeyPress(right, false, null, null);
            }
        }

        private void HandleKeyUp(uint vk)
        {
            const uint VK_SPACE = 0x20;
            KeyZone zone;
            if (VkMapping.TryGetValue(vk, out zone))
            {
                _engine.TriggerKeyRelease(zone.IsRight);
            }
            else if (vk == VK_SPACE)
            {
                _engine.TriggerKeyRelease(false);
                _engine.TriggerKeyRelease(true);
            }
            else
            {
                _engine.TriggerKeyRelease(vk % 2 == 1);
            }
        }

        private void UpdateNormalizedMouse(int x, int y)
        {
            Screen screen = Screen.FromPoint(new Point(x, y));
            Rectangle b = screen.Bounds;
            if (b.Width <= 0 || b.Height <= 0) return;
            float nx = (float)(x - b.Left) / b.Width;
            float ny = (float)(y - b.Top) / b.Height;
            _engine.UpdateMousePosition(nx, ny);
        }

        private static Dictionary<uint, KeyZone> BuildVkMapping()
        {
            Dictionary<uint, KeyZone> m = new Dictionary<uint, KeyZone>();

            // Left hand QWERTY + numbers + modifiers
            m[(uint)Keys.Q] = new KeyZone(false, 0.08f, 0);
            m[(uint)Keys.W] = new KeyZone(false, 0.16f, 1);
            m[(uint)Keys.E] = new KeyZone(false, 0.24f, 2);
            m[(uint)Keys.R] = new KeyZone(false, 0.32f, 3);
            m[(uint)Keys.T] = new KeyZone(false, 0.40f, 4);
            m[(uint)Keys.A] = new KeyZone(false, 0.10f, 6);
            m[(uint)Keys.S] = new KeyZone(false, 0.18f, 7);
            m[(uint)Keys.D] = new KeyZone(false, 0.26f, 8);
            m[(uint)Keys.F] = new KeyZone(false, 0.34f, 9);
            m[(uint)Keys.G] = new KeyZone(false, 0.42f, 10);
            m[(uint)Keys.Z] = new KeyZone(false, 0.14f, 12);
            m[(uint)Keys.X] = new KeyZone(false, 0.22f, 13);
            m[(uint)Keys.C] = new KeyZone(false, 0.30f, 14);
            m[(uint)Keys.V] = new KeyZone(false, 0.38f, 15);
            m[(uint)Keys.B] = new KeyZone(false, 0.46f, 16);
            m[(uint)Keys.D1] = new KeyZone(false, 0.08f, 0);
            m[(uint)Keys.D2] = new KeyZone(false, 0.16f, 1);
            m[(uint)Keys.D3] = new KeyZone(false, 0.24f, 2);
            m[(uint)Keys.D4] = new KeyZone(false, 0.32f, 3);
            m[(uint)Keys.D5] = new KeyZone(false, 0.40f, 4);
            m[(uint)Keys.Tab] = new KeyZone(false, 0.06f, 0);
            m[(uint)Keys.Escape] = new KeyZone(false, 0.06f, 0);
            m[(uint)Keys.LShiftKey] = new KeyZone(false, 0.08f, 12);
            m[(uint)Keys.LControlKey] = new KeyZone(false, 0.08f, 12);

            // Right hand QWERTY + numbers + arrows + return
            m[(uint)Keys.Y] = new KeyZone(true, 0.56f, 5);
            m[(uint)Keys.U] = new KeyZone(true, 0.64f, 18);
            m[(uint)Keys.I] = new KeyZone(true, 0.72f, 19);
            m[(uint)Keys.O] = new KeyZone(true, 0.80f, 20);
            m[(uint)Keys.P] = new KeyZone(true, 0.88f, 21);
            m[(uint)Keys.H] = new KeyZone(true, 0.56f, 11);
            m[(uint)Keys.J] = new KeyZone(true, 0.64f, 18);
            m[(uint)Keys.K] = new KeyZone(true, 0.72f, 19);
            m[(uint)Keys.L] = new KeyZone(true, 0.80f, 20);
            m[(uint)Keys.OemSemicolon] = new KeyZone(true, 0.88f, 21);
            m[(uint)Keys.N] = new KeyZone(true, 0.58f, 17);
            m[(uint)Keys.M] = new KeyZone(true, 0.66f, 22);
            m[(uint)Keys.Oemcomma] = new KeyZone(true, 0.74f, 22);
            m[(uint)Keys.OemPeriod] = new KeyZone(true, 0.82f, 23);
            m[(uint)Keys.OemQuestion] = new KeyZone(true, 0.90f, 23);
            m[(uint)Keys.D6] = new KeyZone(true, 0.56f, 5);
            m[(uint)Keys.D7] = new KeyZone(true, 0.64f, 18);
            m[(uint)Keys.D8] = new KeyZone(true, 0.72f, 19);
            m[(uint)Keys.D9] = new KeyZone(true, 0.80f, 20);
            m[(uint)Keys.D0] = new KeyZone(true, 0.88f, 21);
            m[(uint)Keys.Back] = new KeyZone(true, 0.92f, 21);
            m[(uint)Keys.Return] = new KeyZone(true, 0.88f, 23);
            m[(uint)Keys.Left] = new KeyZone(true, 0.78f, 22);
            m[(uint)Keys.Right] = new KeyZone(true, 0.92f, 23);
            m[(uint)Keys.Down] = new KeyZone(true, 0.85f, 22);
            m[(uint)Keys.Up] = new KeyZone(true, 0.85f, 21);
            m[(uint)Keys.RShiftKey] = new KeyZone(true, 0.90f, 23);
            m[(uint)Keys.RControlKey] = new KeyZone(true, 0.90f, 23);

            return m;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _settings.Changed -= OnSettingsChanged;

            if (_demoTimer != null)
            {
                _demoTimer.Stop();
                _demoTimer.Dispose();
                _demoTimer = null;
            }
            if (_keyboardHookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
            if (_mouseHookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_mouseHookId);
                _mouseHookId = IntPtr.Zero;
            }
        }
    }
}
