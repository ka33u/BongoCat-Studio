using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace BongoCatWin
{
    public sealed class TrayController : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly AppSettings _settings = AppSettings.Shared;
        private readonly AnimationEngine _engine = AnimationEngine.Shared;

        private readonly Action _onOpenSettings;
        private readonly Action _onResetPosition;
        private readonly Action _onToggleVisibility;
        private readonly Func<bool> _isWindowVisible;
        private readonly Action _onExit;

        private Icon _currentIcon;
        private CatBreedId _iconBreed;
        private bool _disposed;

        public TrayController(
            Action onOpenSettings,
            Action onResetPosition,
            Action onToggleVisibility,
            Func<bool> isWindowVisible,
            Action onExit)
        {
            _onOpenSettings = onOpenSettings;
            _onResetPosition = onResetPosition;
            _onToggleVisibility = onToggleVisibility;
            _isWindowVisible = isWindowVisible;
            _onExit = onExit;

            _menu = new ContextMenuStrip();
            _menu.Opening += OnMenuOpening;

            _notifyIcon = new NotifyIcon();
            _iconBreed = _settings.SelectedBreed;
            _currentIcon = CatRenderer.CreateAppIcon(_iconBreed);
            _notifyIcon.Icon = _currentIcon;
            _notifyIcon.Text = "桌面打字猫 BongoCat Studio";
            _notifyIcon.ContextMenuStrip = _menu;
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate
            {
                if (_onOpenSettings != null) _onOpenSettings();
            };

            _settings.Changed += OnSettingsChanged;
        }

        private void OnSettingsChanged()
        {
            if (_disposed) return;
            if (_iconBreed != _settings.SelectedBreed)
            {
                _iconBreed = _settings.SelectedBreed;
                Icon nextIcon = CatRenderer.CreateAppIcon(_iconBreed);
                _notifyIcon.Icon = nextIcon;
                if (_currentIcon != null) _currentIcon.Dispose();
                _currentIcon = nextIcon;
            }
        }

        private void OnMenuOpening(object sender, CancelEventArgs e)
        {
            _menu.Items.Clear();

            CatBreedInfo cur = CatCatalog.Get(_settings.SelectedBreed);
            ToolStripMenuItem header = new ToolStripMenuItem(
                string.Format("{0} · 敲击 {1} 次", cur.DisplayName, _settings.TotalKeystrokes));
            header.Enabled = false;
            _menu.Items.Add(header);

            _menu.Items.Add(new ToolStripSeparator());

            // Cat Breeds submenu
            ToolStripMenuItem breedRoot = new ToolStripMenuItem("切换猫咪品种");
            for (int i = 0; i < CatCatalog.All.Length; i++)
            {
                CatBreedInfo info = CatCatalog.All[i];
                CatBreedId id = info.Id;
                ToolStripMenuItem item = new ToolStripMenuItem(info.DisplayName + " — " + info.EnglishName);
                item.Checked = (_settings.SelectedBreed == id);
                item.Click += delegate { _engine.SwitchBreed(id); };
                breedRoot.DropDownItems.Add(item);
            }
            _menu.Items.Add(breedRoot);

            ToolStripMenuItem nextBreed = new ToolStripMenuItem("变身下一只猫咪");
            nextBreed.Click += delegate { _engine.CycleNextBreed(); };
            _menu.Items.Add(nextBreed);

            // Desk Modes submenu
            ToolStripMenuItem modeRoot = new ToolStripMenuItem("外设模式（" + DeskModeHelper.GetShortName(_settings.DeskMode) + "）");
            for (int i = 0; i < DeskModeHelper.All.Length; i++)
            {
                DeskMode mode = DeskModeHelper.All[i];
                ToolStripMenuItem item = new ToolStripMenuItem(DeskModeHelper.GetDisplayName(mode));
                item.Checked = (_settings.DeskMode == mode);
                item.Click += delegate { _settings.DeskMode = mode; };
                modeRoot.DropDownItems.Add(item);
            }
            _menu.Items.Add(modeRoot);

            _menu.Items.Add(new ToolStripSeparator());

            // Interactions
            ToolStripMenuItem petItem = new ToolStripMenuItem("摸摸头");
            petItem.Click += delegate { _engine.PetCat(); };
            _menu.Items.Add(petItem);

            ToolStripMenuItem demoItem = new ToolStripMenuItem("自动打字演示模式");
            demoItem.Checked = _settings.DemoMode;
            demoItem.Click += delegate { _settings.DemoMode = !_settings.DemoMode; };
            _menu.Items.Add(demoItem);

            ToolStripMenuItem soundItem = new ToolStripMenuItem("按键 / 手鼓音效");
            soundItem.Checked = _settings.EnableSound;
            soundItem.Click += delegate { _settings.EnableSound = !_settings.EnableSound; };
            _menu.Items.Add(soundItem);

            _menu.Items.Add(new ToolStripSeparator());

            // Window controls
            bool vis = (_isWindowVisible != null) && _isWindowVisible();
            ToolStripMenuItem visItem = new ToolStripMenuItem(vis ? "隐藏桌面猫咪" : "显示桌面猫咪");
            visItem.Click += delegate { if (_onToggleVisibility != null) _onToggleVisibility(); };
            _menu.Items.Add(visItem);

            ToolStripMenuItem topItem = new ToolStripMenuItem("始终置顶");
            topItem.Checked = _settings.AlwaysOnTop;
            topItem.Click += delegate { _settings.AlwaysOnTop = !_settings.AlwaysOnTop; };
            _menu.Items.Add(topItem);

            ToolStripMenuItem clickThroughItem = new ToolStripMenuItem(
                _settings.ClickThrough ? "关闭鼠标穿透（恢复拖动）" : "鼠标穿透模式");
            clickThroughItem.Checked = _settings.ClickThrough;
            clickThroughItem.Click += delegate { _settings.ClickThrough = !_settings.ClickThrough; };
            _menu.Items.Add(clickThroughItem);

            ToolStripMenuItem mirrorItem = new ToolStripMenuItem("水平镜像翻转");
            mirrorItem.Checked = _settings.Mirrored;
            mirrorItem.Click += delegate { _settings.Mirrored = !_settings.Mirrored; };
            _menu.Items.Add(mirrorItem);

            ToolStripMenuItem hudItem = new ToolStripMenuItem("显示敲击与速度 HUD");
            hudItem.Checked = _settings.ShowStatsHUD;
            hudItem.Click += delegate { _settings.ShowStatsHUD = !_settings.ShowStatsHUD; };
            _menu.Items.Add(hudItem);

            // Scale presets
            ToolStripMenuItem sizeRoot = new ToolStripMenuItem(string.Format("窗口大小（{0}%）", (int)Math.Round(_settings.Scale * 100.0)));
            double[] presets = new double[] { 0.75, 1.00, 1.25, 1.50 };
            string[] labels = new string[] { "迷你 (75%)", "标准 (100%)", "大号 (125%)", "超大 (150%)" };
            for (int i = 0; i < presets.Length; i++)
            {
                double val = presets[i];
                ToolStripMenuItem item = new ToolStripMenuItem(labels[i]);
                item.Checked = Math.Abs(_settings.Scale - val) < 0.05;
                item.Click += delegate { _settings.Scale = val; };
                sizeRoot.DropDownItems.Add(item);
            }
            _menu.Items.Add(sizeRoot);

            ToolStripMenuItem resetItem = new ToolStripMenuItem("重置位置到右下角");
            resetItem.Click += delegate { if (_onResetPosition != null) _onResetPosition(); };
            _menu.Items.Add(resetItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("打开设置与猫咪图鉴...");
            settingsItem.Click += delegate { if (_onOpenSettings != null) _onOpenSettings(); };
            _menu.Items.Add(settingsItem);

            ToolStripMenuItem quitItem = new ToolStripMenuItem("退出 BongoCat");
            quitItem.Click += delegate { if (_onExit != null) _onExit(); };
            _menu.Items.Add(quitItem);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _settings.Changed -= OnSettingsChanged;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            if (_currentIcon != null)
            {
                _currentIcon.Dispose();
                _currentIcon = null;
            }
        }
    }
}
