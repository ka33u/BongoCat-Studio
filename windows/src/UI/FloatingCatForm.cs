using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace BongoCatWin
{
    public sealed class FloatingCatForm : Form
    {
        private readonly AnimationEngine _engine = AnimationEngine.Shared;
        private readonly AppSettings _settings = AppSettings.Shared;
        private readonly HudHitLayout _hitLayout = new HudHitLayout();
        private readonly Action _onOpenSettings;
        private readonly Action _onRequestExit;

        private readonly Timer _frameTimer;
        private readonly Timer _singleClickTimer;
        private readonly ContextMenuStrip _contextMenu;

        private Bitmap _surfaceBitmap;
        private int _surfaceWidth;
        private int _surfaceHeight;

        private bool _isHovering;
        private int _hoveredBreedDot = -1;
        private bool _isDragging;
        private bool _didDragMove;
        private Point _dragStartScreen;
        private Point _dragStartWindow;

        public FloatingCatForm(Action onOpenSettings, Action onRequestExit)
        {
            _onOpenSettings = onOpenSettings;
            _onRequestExit = onRequestExit;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = _settings.AlwaysOnTop;

            Size initialSize = ComputeWindowSize(_settings.Scale);
            Size = initialSize;
            Location = ResolveInitialLocation(initialSize);

            _contextMenu = new ContextMenuStrip();
            _contextMenu.Opening += OnContextMenuOpening;

            _singleClickTimer = new Timer();
            _singleClickTimer.Interval = 220;
            _singleClickTimer.Tick += OnSingleClickTimerTick;

            _frameTimer = new Timer();
            _frameTimer.Interval = 16; // ~60fps
            _frameTimer.Tick += OnFrameTick;

            _settings.Changed += OnSettingsChanged;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                if (_settings.AlwaysOnTop) cp.ExStyle |= NativeMethods.WS_EX_TOPMOST;
                if (_settings.ClickThrough) cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyWindowFlags();
            RenderFrame();
            _frameTimer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _frameTimer.Stop();
            _frameTimer.Dispose();
            _singleClickTimer.Stop();
            _singleClickTimer.Dispose();
            _settings.Changed -= OnSettingsChanged;
            if (_surfaceBitmap != null)
            {
                _surfaceBitmap.Dispose();
                _surfaceBitmap = null;
            }
            base.OnFormClosed(e);
        }

        public void ResetPositionToBottomRight()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int x = area.Right - Width - 28;
            int y = area.Bottom - Height - 20;
            Location = new Point(x, y);
            _settings.SaveWindowPosition(x, y);
            RenderFrame();
        }

        private void OnSettingsChanged()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnSettingsChanged));
                return;
            }

            TopMost = _settings.AlwaysOnTop;
            ApplyWindowFlags();

            Size desired = ComputeWindowSize(_settings.Scale);
            if (desired.Width != Width || desired.Height != Height)
            {
                int oldBottom = Top + Height;
                int oldMidX = Left + Width / 2;
                int newX = oldMidX - desired.Width / 2;
                int newY = oldBottom - desired.Height;
                Bounds = new Rectangle(newX, newY, desired.Width, desired.Height);
            }

            RenderFrame();
        }

        private void ApplyWindowFlags()
        {
            if (!IsHandleCreated) return;
            int ex = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
            ex |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            if (_settings.ClickThrough)
            {
                ex |= NativeMethods.WS_EX_TRANSPARENT;
                _isHovering = false;
                _hoveredBreedDot = -1;
            }
            else
            {
                ex &= ~NativeMethods.WS_EX_TRANSPARENT;
            }
            NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, ex);
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            _engine.Tick();
            if (Visible && IsHandleCreated)
            {
                RenderFrame();
            }
        }

        private void RenderFrame()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0) return;

            if (_surfaceBitmap == null || _surfaceWidth != Width || _surfaceHeight != Height)
            {
                if (_surfaceBitmap != null) _surfaceBitmap.Dispose();
                _surfaceWidth = Width;
                _surfaceHeight = Height;
                _surfaceBitmap = new Bitmap(_surfaceWidth, _surfaceHeight, PixelFormat.Format32bppPArgb);
            }

            float scale = (float)_settings.Scale;
            using (Graphics g = Graphics.FromImage(_surfaceBitmap))
            {
                CatRenderer.RenderScene(g, scale, _engine, _settings, _isHovering, _hoveredBreedDot, _hitLayout);
            }

            PushLayeredBitmap(_surfaceBitmap, (byte)Math.Max(80, Math.Min(255, (int)Math.Round(_settings.Opacity * 255.0))));
        }

        private void PushLayeredBitmap(Bitmap bmp, byte masterAlpha)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.SIZE size = new NativeMethods.SIZE(bmp.Width, bmp.Height);
                NativeMethods.POINT ptSrc = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT ptDst = new NativeMethods.POINT(Left, Top);

                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = masterAlpha;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref ptDst,
                    ref size,
                    memDc,
                    ref ptSrc,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA
                );
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(memDc, oldBitmap);
                    NativeMethods.DeleteObject(hBitmap);
                }
                NativeMethods.DeleteDC(memDc);
            }
        }

        // MARK: - Mouse Interaction (Hover Dock, Drag, Single-Click Pet, Double-Click Switch, Right-Click Menu)

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!_settings.ClickThrough)
            {
                _isHovering = true;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovering = false;
            _hoveredBreedDot = -1;
            Cursor = Cursors.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_settings.ClickThrough) return;

            if (_isDragging)
            {
                Point curScreen = Cursor.Position;
                int dx = curScreen.X - _dragStartScreen.X;
                int dy = curScreen.Y - _dragStartScreen.Y;
                if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3)
                {
                    _didDragMove = true;
                    _singleClickTimer.Stop();
                    Location = new Point(_dragStartWindow.X + dx, _dragStartWindow.Y + dy);
                }
                return;
            }

            PointF logical = ToLogical(e.Location);
            _hoveredBreedDot = -1;
            bool overInteractive = false;

            if (_isHovering && !_hitLayout.DockBounds.IsEmpty && _hitLayout.DockBounds.Contains(logical))
            {
                for (int i = 0; i < _hitLayout.BreedDotRects.Length; i++)
                {
                    if (_hitLayout.BreedDotRects[i].Contains(logical))
                    {
                        _hoveredBreedDot = i;
                        overInteractive = true;
                        break;
                    }
                }
                if (_hitLayout.ModeButtonRect.Contains(logical) || _hitLayout.SettingsButtonRect.Contains(logical))
                {
                    overInteractive = true;
                }
            }

            Cursor = overInteractive ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_settings.ClickThrough) return;

            if (e.Button == MouseButtons.Right)
            {
                _contextMenu.Show(Cursor.Position);
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            PointF logical = ToLogical(e.Location);

            // Check hover quick-switch dock hits first
            if (_isHovering && !_hitLayout.DockBounds.IsEmpty && _hitLayout.DockBounds.Contains(logical))
            {
                for (int i = 0; i < _hitLayout.BreedDotRects.Length; i++)
                {
                    if (_hitLayout.BreedDotRects[i].Contains(logical))
                    {
                        _engine.SwitchBreed((CatBreedId)i);
                        return;
                    }
                }
                if (_hitLayout.ModeButtonRect.Contains(logical))
                {
                    _settings.DeskMode = DeskModeHelper.Next(_settings.DeskMode);
                    return;
                }
                if (_hitLayout.SettingsButtonRect.Contains(logical))
                {
                    if (_onOpenSettings != null) _onOpenSettings();
                    return;
                }
            }

            if (e.Clicks >= 2)
            {
                _singleClickTimer.Stop();
                _isDragging = false;
                _didDragMove = false;
                _engine.CycleNextBreed();
                return;
            }

            _isDragging = true;
            _didDragMove = false;
            _dragStartScreen = Cursor.Position;
            _dragStartWindow = Location;
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_isDragging) return;

            _isDragging = false;
            Capture = false;

            if (_didDragMove)
            {
                _settings.SaveWindowPosition(Left, Top);
                return;
            }

            _singleClickTimer.Stop();
            _singleClickTimer.Start();
        }

        private void OnSingleClickTimerTick(object sender, EventArgs e)
        {
            _singleClickTimer.Stop();
            _engine.PetCat();
        }

        private PointF ToLogical(Point clientPt)
        {
            float s = (float)_settings.Scale;
            if (s <= 0.01f) s = 1f;
            return new PointF(clientPt.X / s, clientPt.Y / s);
        }

        // MARK: - Right-Click Context Menu

        private void OnContextMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _contextMenu.Items.Clear();

            ToolStripMenuItem breedRoot = new ToolStripMenuItem("切换猫咪品种");
            for (int i = 0; i < CatCatalog.All.Length; i++)
            {
                CatBreedInfo info = CatCatalog.All[i];
                CatBreedId id = info.Id;
                ToolStripMenuItem item = new ToolStripMenuItem(info.DisplayName + " (" + info.EnglishName + ")");
                item.Checked = (_settings.SelectedBreed == id);
                item.Click += delegate { _engine.SwitchBreed(id); };
                breedRoot.DropDownItems.Add(item);
            }
            _contextMenu.Items.Add(breedRoot);

            ToolStripMenuItem nextBreed = new ToolStripMenuItem("变身下一只猫咪");
            nextBreed.Click += delegate { _engine.CycleNextBreed(); };
            _contextMenu.Items.Add(nextBreed);

            _contextMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem modeRoot = new ToolStripMenuItem("外设模式 (" + DeskModeHelper.GetShortName(_settings.DeskMode) + ")");
            for (int i = 0; i < DeskModeHelper.All.Length; i++)
            {
                DeskMode mode = DeskModeHelper.All[i];
                ToolStripMenuItem item = new ToolStripMenuItem(DeskModeHelper.GetDisplayName(mode));
                item.Checked = (_settings.DeskMode == mode);
                item.Click += delegate { _settings.DeskMode = mode; };
                modeRoot.DropDownItems.Add(item);
            }
            _contextMenu.Items.Add(modeRoot);

            ToolStripMenuItem petItem = new ToolStripMenuItem("摸摸头");
            petItem.Click += delegate { _engine.PetCat(); };
            _contextMenu.Items.Add(petItem);

            ToolStripMenuItem demoItem = new ToolStripMenuItem("自动打字演示模式");
            demoItem.Checked = _settings.DemoMode;
            demoItem.Click += delegate { _settings.DemoMode = !_settings.DemoMode; };
            _contextMenu.Items.Add(demoItem);

            ToolStripMenuItem soundItem = new ToolStripMenuItem("按键 / 手鼓音效");
            soundItem.Checked = _settings.EnableSound;
            soundItem.Click += delegate { _settings.EnableSound = !_settings.EnableSound; };
            _contextMenu.Items.Add(soundItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mirrorItem = new ToolStripMenuItem("水平镜像翻转");
            mirrorItem.Checked = _settings.Mirrored;
            mirrorItem.Click += delegate { _settings.Mirrored = !_settings.Mirrored; };
            _contextMenu.Items.Add(mirrorItem);

            ToolStripMenuItem hudItem = new ToolStripMenuItem("显示敲击与速度 HUD");
            hudItem.Checked = _settings.ShowStatsHUD;
            hudItem.Click += delegate { _settings.ShowStatsHUD = !_settings.ShowStatsHUD; };
            _contextMenu.Items.Add(hudItem);

            ToolStripMenuItem passItem = new ToolStripMenuItem("开启鼠标穿透（可在右下角托盘图标取消）");
            passItem.Click += delegate { _settings.ClickThrough = true; };
            _contextMenu.Items.Add(passItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("打开设置与猫咪图鉴...");
            settingsItem.Click += delegate { if (_onOpenSettings != null) _onOpenSettings(); };
            _contextMenu.Items.Add(settingsItem);

            ToolStripMenuItem quitItem = new ToolStripMenuItem("退出桌面打字猫");
            quitItem.Click += delegate { if (_onRequestExit != null) _onRequestExit(); };
            _contextMenu.Items.Add(quitItem);
        }

        private static Size ComputeWindowSize(double scale)
        {
            return new Size(
                (int)Math.Round(CatRenderer.BaseWidth * scale),
                (int)Math.Round(CatRenderer.BaseHeight * scale)
            );
        }

        private Point ResolveInitialLocation(Size size)
        {
            if (_settings.HasSavedPosition)
            {
                Rectangle candidate = new Rectangle(_settings.WindowX, _settings.WindowY, size.Width, size.Height);
                Screen[] screens = Screen.AllScreens;
                for (int i = 0; i < screens.Length; i++)
                {
                    if (screens[i].WorkingArea.IntersectsWith(candidate))
                    {
                        return new Point(_settings.WindowX, _settings.WindowY);
                    }
                }
            }

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            return new Point(area.Right - size.Width - 28, area.Bottom - size.Height - 20);
        }
    }
}
