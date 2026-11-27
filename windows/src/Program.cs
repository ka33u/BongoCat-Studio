using System;
using System.Threading;
using System.Windows.Forms;

namespace BongoCatWin
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            NativeMethods.EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "BongoCatStudioWindowsSingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "桌面打字猫 BongoCat 已经在运行中，请在屏幕右下角系统托盘图标中查看。",
                        "桌面打字猫 BongoCat",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                    return;
                }

                using (BongoCatAppContext ctx = new BongoCatAppContext())
                {
                    Application.Run(ctx);
                }
            }
        }
    }

    internal sealed class BongoCatAppContext : ApplicationContext
    {
        private readonly GlobalInputHook _inputHook;
        private readonly FloatingCatForm _catForm;
        private readonly TrayController _trayController;
        private SettingsForm _settingsForm;

        public BongoCatAppContext()
        {
            _inputHook = new GlobalInputHook();
            _catForm = new FloatingCatForm(OpenSettings, ExitApplication);
            _trayController = new TrayController(
                OpenSettings,
                ResetPosition,
                ToggleWindowVisibility,
                IsWindowVisible,
                ExitApplication
            );

            _inputHook.Start();
            _catForm.Show();
        }

        private void OpenSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(ResetPosition);
            }
            if (!_settingsForm.Visible)
            {
                _settingsForm.Show();
            }
            _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
        }

        private void ResetPosition()
        {
            _catForm.ResetPositionToBottomRight();
        }

        private void ToggleWindowVisibility()
        {
            if (_catForm.Visible) _catForm.Hide();
            else _catForm.Show();
        }

        private bool IsWindowVisible()
        {
            return _catForm != null && !_catForm.IsDisposed && _catForm.Visible;
        }

        private void ExitApplication()
        {
            AppSettings.Shared.SaveImmediate();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_trayController != null) _trayController.Dispose();
                if (_inputHook != null) _inputHook.Dispose();
                if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.Dispose();
                if (_catForm != null && !_catForm.IsDisposed) _catForm.Dispose();
                SoundSynth.Shared.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
