using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BongoCatWin
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings = AppSettings.Shared;
        private readonly AnimationEngine _engine = AnimationEngine.Shared;
        private readonly Action _onResetPosition;

        private PictureBox _headerPortrait;
        private Label _headerSubtitle;
        private BreedCardPanel[] _breedCards;
        private ModeCardPanel[] _modeCards;

        private CheckBox _chkDemo;
        private CheckBox _chkSound;
        private CheckBox _chkAutoSleep;
        private CheckBox _chkHud;
        private Label _lblStats;

        private TrackBar _trkScale;
        private Label _lblScaleVal;
        private TrackBar _trkOpacity;
        private Label _lblOpacityVal;
        private CheckBox _chkAlwaysOnTop;
        private CheckBox _chkClickThrough;
        private CheckBox _chkMirrored;

        private bool _suppressEvents;
        private Timer _statsTimer;

        public SettingsForm(Action onResetPosition)
        {
            _onResetPosition = onResetPosition;

            Text = "桌面打字猫 BongoCat Studio · 猫咪图鉴与设置";
            ClientSize = new Size(640, 560);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 248, 251);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            Icon = CatRenderer.CreateAppIcon(_settings.SelectedBreed);

            BuildLayout();
            SyncFromSettings();

            _settings.Changed += OnSettingsChanged;

            _statsTimer = new Timer();
            _statsTimer.Interval = 500;
            _statsTimer.Tick += delegate { UpdateStatsLabel(); };
            _statsTimer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Keep app running in tray when user closes settings window
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            _settings.Changed -= OnSettingsChanged;
            if (_statsTimer != null)
            {
                _statsTimer.Stop();
                _statsTimer.Dispose();
                _statsTimer = null;
            }
            base.OnFormClosing(e);
        }

        private void BuildLayout()
        {
            // Top Header
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 78;
            header.BackColor = Color.White;
            header.Padding = new Padding(16, 12, 16, 12);

            _headerPortrait = new PictureBox();
            _headerPortrait.Size = new Size(56, 52);
            _headerPortrait.Location = new Point(16, 13);
            _headerPortrait.Paint += OnHeaderPortraitPaint;
            header.Controls.Add(_headerPortrait);

            Label title = new Label();
            title.Text = "桌面打字猫 BongoCat Studio (Windows 原生版)";
            title.Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(30, 32, 42);
            title.AutoSize = true;
            title.Location = new Point(84, 15);
            header.Controls.Add(title);

            _headerSubtitle = new Label();
            _headerSubtitle.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            _headerSubtitle.ForeColor = Color.FromArgb(110, 114, 128);
            _headerSubtitle.AutoSize = true;
            _headerSubtitle.Location = new Point(84, 42);
            header.Controls.Add(_headerSubtitle);

            Button btnPet = new Button();
            btnPet.Text = "摸摸头";
            btnPet.Size = new Size(76, 32);
            btnPet.Location = new Point(458, 22);
            btnPet.FlatStyle = FlatStyle.Flat;
            btnPet.BackColor = Color.FromArgb(255, 238, 244);
            btnPet.ForeColor = Color.FromArgb(219, 62, 114);
            btnPet.FlatAppearance.BorderColor = Color.FromArgb(245, 178, 200);
            btnPet.Cursor = Cursors.Hand;
            btnPet.Click += delegate { _engine.PetCat(); };
            header.Controls.Add(btnPet);

            Button btnSwitch = new Button();
            btnSwitch.Text = "变身切换";
            btnSwitch.Size = new Size(84, 32);
            btnSwitch.Location = new Point(542, 22);
            btnSwitch.FlatStyle = FlatStyle.Flat;
            btnSwitch.BackColor = Color.FromArgb(56, 132, 244);
            btnSwitch.ForeColor = Color.White;
            btnSwitch.FlatAppearance.BorderSize = 0;
            btnSwitch.Cursor = Cursors.Hand;
            btnSwitch.Click += delegate { _engine.CycleNextBreed(); };
            header.Controls.Add(btnSwitch);

            Panel divider = new Panel();
            divider.Dock = DockStyle.Top;
            divider.Height = 1;
            divider.BackColor = Color.FromArgb(228, 230, 236);

            // Tabs
            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Padding = new Point(14, 6);

            TabPage tabGallery = new TabPage("猫咪图鉴与变身");
            tabGallery.BackColor = Color.FromArgb(247, 248, 251);
            BuildGalleryTab(tabGallery);

            TabPage tabModes = new TabPage("外设模式与动画");
            tabModes.BackColor = Color.FromArgb(247, 248, 251);
            BuildModesTab(tabModes);

            TabPage tabWindow = new TabPage("窗口控制与统计");
            tabWindow.BackColor = Color.FromArgb(247, 248, 251);
            BuildWindowTab(tabWindow);

            tabs.TabPages.Add(tabGallery);
            tabs.TabPages.Add(tabModes);
            tabs.TabPages.Add(tabWindow);

            Controls.Add(tabs);
            Controls.Add(divider);
            Controls.Add(header);
        }

        private void BuildGalleryTab(TabPage page)
        {
            Label hint = new Label();
            hint.Text = "点击任意猫咪卡片即可在桌面触发变身动画切换品种；也可以双击桌面猫咪或悬停点击底部圆点快速切换。";
            hint.ForeColor = Color.FromArgb(100, 106, 120);
            hint.AutoSize = false;
            hint.Size = new Size(590, 24);
            hint.Location = new Point(18, 14);
            page.Controls.Add(hint);

            _breedCards = new BreedCardPanel[CatCatalog.All.Length];
            for (int i = 0; i < CatCatalog.All.Length; i++)
            {
                CatBreedInfo info = CatCatalog.All[i];
                int col = i % 2;
                int row = i / 2;
                BreedCardPanel card = new BreedCardPanel(info);
                card.Size = new Size(288, 118);
                card.Location = new Point(18 + col * 302, 46 + row * 128);
                CatBreedId id = info.Id;
                card.Click += delegate { _engine.SwitchBreed(id); };
                _breedCards[i] = card;
                page.Controls.Add(card);
            }
        }

        private void BuildModesTab(TabPage page)
        {
            Label lblModes = new Label();
            lblModes.Text = "外设模式";
            lblModes.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            lblModes.Location = new Point(18, 14);
            lblModes.AutoSize = true;
            page.Controls.Add(lblModes);

            _modeCards = new ModeCardPanel[DeskModeHelper.All.Length];
            for (int i = 0; i < DeskModeHelper.All.Length; i++)
            {
                DeskMode mode = DeskModeHelper.All[i];
                ModeCardPanel card = new ModeCardPanel(mode);
                card.Size = new Size(190, 110);
                card.Location = new Point(18 + i * 200, 42);
                card.Click += delegate { _settings.DeskMode = mode; };
                _modeCards[i] = card;
                page.Controls.Add(card);
            }

            Label lblAnim = new Label();
            lblAnim.Text = "动画与互动特性";
            lblAnim.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            lblAnim.Location = new Point(18, 170);
            lblAnim.AutoSize = true;
            page.Controls.Add(lblAnim);

            Panel box = new Panel();
            box.BackColor = Color.White;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Size = new Size(590, 196);
            box.Location = new Point(18, 198);

            _chkDemo = CreateCheckBox("自动打字演示模式（自动模拟敲击与鼠标移动，便于预览全部动画与特效）", 16, 16);
            _chkDemo.CheckedChanged += delegate { if (!_suppressEvents) _settings.DemoMode = _chkDemo.Checked; };

            _chkSound = CreateCheckBox("开启内置合成音效（手鼓模式播放双音高木鼓声，键盘模式播放轻柔键帽声）", 16, 60);
            _chkSound.CheckedChanged += delegate { if (!_suppressEvents) _settings.EnableSound = _chkSound.Checked; };

            _chkAutoSleep = CreateCheckBox("待机犯困与打盹动画（15 秒打哈欠犯困，32 秒趴桌飘 Zzz，敲键惊醒）", 16, 104);
            _chkAutoSleep.CheckedChanged += delegate { if (!_suppressEvents) _settings.EnableAutoSleep = _chkAutoSleep.Checked; };

            _chkHud = CreateCheckBox("显示桌面敲击计数与实时打字速度 HUD（高速打字自动触发暴走特效）", 16, 148);
            _chkHud.CheckedChanged += delegate { if (!_suppressEvents) _settings.ShowStatsHUD = _chkHud.Checked; };

            box.Controls.Add(_chkDemo);
            box.Controls.Add(_chkSound);
            box.Controls.Add(_chkAutoSleep);
            box.Controls.Add(_chkHud);
            page.Controls.Add(box);

            _lblStats = new Label();
            _lblStats.Location = new Point(18, 412);
            _lblStats.Size = new Size(440, 24);
            _lblStats.ForeColor = Color.FromArgb(95, 100, 114);
            page.Controls.Add(_lblStats);

            Button btnResetCount = new Button();
            btnResetCount.Text = "清零统计计数";
            btnResetCount.Size = new Size(110, 28);
            btnResetCount.Location = new Point(498, 406);
            btnResetCount.Click += delegate { _settings.ResetCounters(); };
            page.Controls.Add(btnResetCount);
        }

        private void BuildWindowTab(TabPage page)
        {
            Panel infoBox = new Panel();
            infoBox.BackColor = Color.FromArgb(236, 249, 241);
            infoBox.BorderStyle = BorderStyle.FixedSingle;
            infoBox.Size = new Size(590, 68);
            infoBox.Location = new Point(18, 16);

            Label infoTitle = new Label();
            infoTitle.Text = "Windows 原生全局键鼠钩子已自动启用（纯本地离线运行，不记录任何输入文本）";
            infoTitle.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            infoTitle.ForeColor = Color.FromArgb(24, 128, 66);
            infoTitle.Location = new Point(14, 12);
            infoTitle.AutoSize = true;

            Label infoSub = new Label();
            infoSub.Text = "提示：若部分以管理员身份运行的游戏或工具无法同步按键，右键以管理员身份运行 BongoCat.exe 即可。";
            infoSub.ForeColor = Color.FromArgb(62, 108, 82);
            infoSub.Location = new Point(14, 38);
            infoSub.AutoSize = true;

            infoBox.Controls.Add(infoTitle);
            infoBox.Controls.Add(infoSub);
            page.Controls.Add(infoBox);

            Panel panel = new Panel();
            panel.BackColor = Color.White;
            panel.BorderStyle = BorderStyle.FixedSingle;
            panel.Size = new Size(590, 326);
            panel.Location = new Point(18, 98);

            Label lblScale = new Label();
            lblScale.Text = "缩放比例";
            lblScale.Location = new Point(18, 18);
            lblScale.AutoSize = true;

            _lblScaleVal = new Label();
            _lblScaleVal.Location = new Point(515, 18);
            _lblScaleVal.Size = new Size(56, 20);
            _lblScaleVal.TextAlign = ContentAlignment.MiddleRight;

            _trkScale = new TrackBar();
            _trkScale.Minimum = 55;
            _trkScale.Maximum = 180;
            _trkScale.TickFrequency = 25;
            _trkScale.Location = new Point(16, 40);
            _trkScale.Size = new Size(554, 42);
            _trkScale.ValueChanged += delegate
            {
                if (!_suppressEvents) _settings.Scale = _trkScale.Value / 100.0;
            };

            Label lblOpacity = new Label();
            lblOpacity.Text = "窗口不透明度";
            lblOpacity.Location = new Point(18, 90);
            lblOpacity.AutoSize = true;

            _lblOpacityVal = new Label();
            _lblOpacityVal.Location = new Point(515, 90);
            _lblOpacityVal.Size = new Size(56, 20);
            _lblOpacityVal.TextAlign = ContentAlignment.MiddleRight;

            _trkOpacity = new TrackBar();
            _trkOpacity.Minimum = 35;
            _trkOpacity.Maximum = 100;
            _trkOpacity.TickFrequency = 10;
            _trkOpacity.Location = new Point(16, 112);
            _trkOpacity.Size = new Size(554, 42);
            _trkOpacity.ValueChanged += delegate
            {
                if (!_suppressEvents) _settings.Opacity = _trkOpacity.Value / 100.0;
            };

            _chkAlwaysOnTop = CreateCheckBox("始终置顶（悬浮覆盖在普通应用窗口之上）", 18, 168);
            _chkAlwaysOnTop.CheckedChanged += delegate { if (!_suppressEvents) _settings.AlwaysOnTop = _chkAlwaysOnTop.Checked; };

            _chkClickThrough = CreateCheckBox("鼠标穿透模式（开启后点击穿透猫咪，可随时在右下角系统托盘关闭）", 18, 202);
            _chkClickThrough.CheckedChanged += delegate { if (!_suppressEvents) _settings.ClickThrough = _chkClickThrough.Checked; };

            _chkMirrored = CreateCheckBox("水平镜像翻转（改变小猫左右朝向）", 18, 236);
            _chkMirrored.CheckedChanged += delegate { if (!_suppressEvents) _settings.Mirrored = _chkMirrored.Checked; };

            Button btnResetPos = new Button();
            btnResetPos.Text = "重置猫咪到屏幕右下角";
            btnResetPos.Size = new Size(165, 30);
            btnResetPos.Location = new Point(18, 278);
            btnResetPos.Click += delegate { if (_onResetPosition != null) _onResetPosition(); };

            Button btnResetVisual = new Button();
            btnResetVisual.Text = "恢复默认大小与透明度";
            btnResetVisual.Size = new Size(165, 30);
            btnResetVisual.Location = new Point(405, 278);
            btnResetVisual.Click += delegate
            {
                _settings.Scale = 1.0;
                _settings.Opacity = 1.0;
            };

            panel.Controls.Add(lblScale);
            panel.Controls.Add(_lblScaleVal);
            panel.Controls.Add(_trkScale);
            panel.Controls.Add(lblOpacity);
            panel.Controls.Add(_lblOpacityVal);
            panel.Controls.Add(_trkOpacity);
            panel.Controls.Add(_chkAlwaysOnTop);
            panel.Controls.Add(_chkClickThrough);
            panel.Controls.Add(_chkMirrored);
            panel.Controls.Add(btnResetPos);
            panel.Controls.Add(btnResetVisual);

            page.Controls.Add(panel);
        }

        private static CheckBox CreateCheckBox(string text, int x, int y)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = new Point(x, y);
            cb.Size = new Size(556, 26);
            cb.AutoSize = false;
            return cb;
        }

        private void OnSettingsChanged()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(SyncFromSettings));
                return;
            }
            SyncFromSettings();
        }

        private void SyncFromSettings()
        {
            _suppressEvents = true;
            try
            {
                CatBreedInfo cur = CatCatalog.Get(_settings.SelectedBreed);
                _headerSubtitle.Text = "当前陪伴：" + cur.DisplayName + " · " + DeskModeHelper.GetDisplayName(_settings.DeskMode);
                _headerPortrait.Invalidate();

                if (_breedCards != null)
                {
                    for (int i = 0; i < _breedCards.Length; i++)
                    {
                        _breedCards[i].IsSelected = (_breedCards[i].Breed.Id == _settings.SelectedBreed);
                    }
                }

                if (_modeCards != null)
                {
                    for (int i = 0; i < _modeCards.Length; i++)
                    {
                        _modeCards[i].IsSelected = (_modeCards[i].Mode == _settings.DeskMode);
                        _modeCards[i].AccentColor = cur.Palette.AccentColor;
                    }
                }

                _chkDemo.Checked = _settings.DemoMode;
                _chkSound.Checked = _settings.EnableSound;
                _chkAutoSleep.Checked = _settings.EnableAutoSleep;
                _chkHud.Checked = _settings.ShowStatsHUD;

                int scalePct = (int)Math.Round(_settings.Scale * 100.0);
                _trkScale.Value = Math.Max(_trkScale.Minimum, Math.Min(_trkScale.Maximum, scalePct));
                _lblScaleVal.Text = scalePct + "%";

                int opPct = (int)Math.Round(_settings.Opacity * 100.0);
                _trkOpacity.Value = Math.Max(_trkOpacity.Minimum, Math.Min(_trkOpacity.Maximum, opPct));
                _lblOpacityVal.Text = opPct + "%";

                _chkAlwaysOnTop.Checked = _settings.AlwaysOnTop;
                _chkClickThrough.Checked = _settings.ClickThrough;
                _chkMirrored.Checked = _settings.Mirrored;

                UpdateStatsLabel();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void UpdateStatsLabel()
        {
            if (_lblStats != null)
            {
                _lblStats.Text = string.Format(
                    "累计统计：敲击键盘 {0} 次 · 鼠标点击 {1} 次 · 当前速度 {2} WPM",
                    _settings.TotalKeystrokes,
                    _settings.TotalMouseClicks,
                    _engine.LiveWPM);
            }
        }

        private void OnHeaderPortraitPaint(object sender, PaintEventArgs e)
        {
            CatBreedInfo cur = CatCatalog.Get(_settings.SelectedBreed);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath bg = CatRenderer.CreateRoundedRect(new RectangleF(0f, 0f, 55f, 51f), 11f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(36, cur.Palette.AccentColor)))
            {
                e.Graphics.FillPath(b, bg);
            }
            CatRenderer.DrawMiniPortrait(e.Graphics, cur, new RectangleF(2f, 2f, 52f, 48f));
        }

        // MARK: - Custom Drawn Breed Gallery Card

        private sealed class BreedCardPanel : Panel
        {
            public readonly CatBreedInfo Breed;
            private bool _isSelected;
            private bool _isHover;

            public bool IsSelected
            {
                get { return _isSelected; }
                set { if (_isSelected != value) { _isSelected = value; Invalidate(); } }
            }

            public BreedCardPanel(CatBreedInfo breed)
            {
                Breed = breed;
                DoubleBuffered = true;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _isHover = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _isHover = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);

                using (GraphicsPath cardPath = CatRenderer.CreateRoundedRect(rect, 12f))
                using (SolidBrush bg = new SolidBrush(_isHover ? Color.FromArgb(255, 250, 252, 255) : Color.White))
                using (Pen border = new Pen(_isSelected ? Breed.Palette.AccentColor : Color.FromArgb(215, 220, 228), _isSelected ? 2.4f : 1.0f))
                {
                    g.FillPath(bg, cardPath);
                    g.DrawPath(border, cardPath);
                }

                // Mini portrait box
                RectangleF avatarRect = new RectangleF(12f, 18f, 76f, 78f);
                using (GraphicsPath ap = CatRenderer.CreateRoundedRect(avatarRect, 10f))
                using (SolidBrush ab = new SolidBrush(Color.FromArgb(30, Breed.Palette.AccentColor)))
                {
                    g.FillPath(ab, ap);
                }
                CatRenderer.DrawMiniPortrait(g, Breed, new RectangleF(14f, 22f, 72f, 70f));

                // Title & badge
                using (Font nameF = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold))
                using (Font engF = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                using (Font tagF = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
                using (SolidBrush darkB = new SolidBrush(Color.FromArgb(30, 32, 42)))
                using (SolidBrush mutedB = new SolidBrush(Color.FromArgb(115, 120, 134)))
                {
                    g.DrawString(Breed.DisplayName, nameF, darkB, 98f, 16f);
                    g.DrawString(Breed.EnglishName, engF, mutedB, 98f, 41f);
                    g.DrawString(Breed.Tagline, tagF, mutedB, new RectangleF(98f, 60f, Width - 108f, 46f));
                }

                if (_isSelected)
                {
                    RectangleF badge = new RectangleF(Width - 58f, 15f, 46f, 20f);
                    using (GraphicsPath bp = CatRenderer.CreateRoundedRect(badge, 10f))
                    using (SolidBrush bb = new SolidBrush(Breed.Palette.AccentColor))
                    using (Font bf = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.FillPath(bb, bp);
                        g.DrawString("使用中", bf, wb, badge, sf);
                    }
                }
            }
        }

        // MARK: - Custom Drawn Desk Mode Card

        private sealed class ModeCardPanel : Panel
        {
            public readonly DeskMode Mode;
            private bool _isSelected;
            private bool _isHover;
            private Color _accent = Color.FromArgb(255, 115, 148);

            public bool IsSelected
            {
                get { return _isSelected; }
                set { if (_isSelected != value) { _isSelected = value; Invalidate(); } }
            }

            public Color AccentColor
            {
                get { return _accent; }
                set { if (_accent != value) { _accent = value; Invalidate(); } }
            }

            public ModeCardPanel(DeskMode mode)
            {
                Mode = mode;
                DoubleBuffered = true;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _isHover = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _isHover = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);

                using (GraphicsPath p = CatRenderer.CreateRoundedRect(rect, 11f))
                using (SolidBrush bg = new SolidBrush(_isHover ? Color.FromArgb(255, 250, 252, 255) : Color.White))
                using (Pen border = new Pen(_isSelected ? _accent : Color.FromArgb(215, 220, 228), _isSelected ? 2.2f : 1.0f))
                {
                    g.FillPath(bg, p);
                    g.DrawPath(border, p);
                }

                string tag = Mode == DeskMode.Standard ? "KEY + MOUSE" : (Mode == DeskMode.Keyboard ? "DUAL PAW" : "BONGO DRUM");
                using (Font tagF = new Font("Segoe UI", 8f, FontStyle.Bold))
                using (Font titleF = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold))
                using (Font descF = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular))
                using (SolidBrush accentB = new SolidBrush(_isSelected ? _accent : Color.FromArgb(130, 136, 150)))
                using (SolidBrush darkB = new SolidBrush(Color.FromArgb(30, 32, 42)))
                using (SolidBrush mutedB = new SolidBrush(Color.FromArgb(115, 120, 134)))
                {
                    g.DrawString(tag, tagF, accentB, 12f, 12f);
                    g.DrawString(DeskModeHelper.GetDisplayName(Mode), titleF, darkB, 12f, 32f);
                    g.DrawString(DeskModeHelper.GetDescription(Mode), descF, mutedB, new RectangleF(12f, 56f, Width - 24f, 48f));
                }
            }
        }
    }
}
