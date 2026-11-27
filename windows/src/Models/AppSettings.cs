using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace BongoCatWin
{
    public sealed class AppSettings
    {
        public static readonly AppSettings Shared = new AppSettings();

        public event Action Changed;

        private readonly string _configPath;

        private CatBreedId _selectedBreed = CatBreedId.ClassicWhite;
        private DeskMode _deskMode = DeskMode.Standard;
        private double _scale = 1.0;
        private double _opacity = 1.0;
        private bool _alwaysOnTop = true;
        private bool _clickThrough = false;
        private bool _mirrored = false;
        private bool _showStatsHUD = true;
        private bool _enableSound = false;
        private bool _enableAutoSleep = true;
        private bool _demoMode = false;
        private int _totalKeystrokes = 0;
        private int _totalMouseClicks = 0;
        private bool _hasSavedPosition = false;
        private int _windowX = 0;
        private int _windowY = 0;

        private DateTime _lastSaveTime = DateTime.MinValue;

        public CatBreedId SelectedBreed
        {
            get { return _selectedBreed; }
            set { if (_selectedBreed != value) { _selectedBreed = value; NotifyAndSave(); } }
        }

        public DeskMode DeskMode
        {
            get { return _deskMode; }
            set { if (_deskMode != value) { _deskMode = value; NotifyAndSave(); } }
        }

        public double Scale
        {
            get { return _scale; }
            set
            {
                double clamped = Math.Max(0.55, Math.Min(1.80, value));
                if (Math.Abs(_scale - clamped) > 0.001) { _scale = clamped; NotifyAndSave(); }
            }
        }

        public double Opacity
        {
            get { return _opacity; }
            set
            {
                double clamped = Math.Max(0.35, Math.Min(1.00, value));
                if (Math.Abs(_opacity - clamped) > 0.001) { _opacity = clamped; NotifyAndSave(); }
            }
        }

        public bool AlwaysOnTop
        {
            get { return _alwaysOnTop; }
            set { if (_alwaysOnTop != value) { _alwaysOnTop = value; NotifyAndSave(); } }
        }

        public bool ClickThrough
        {
            get { return _clickThrough; }
            set { if (_clickThrough != value) { _clickThrough = value; NotifyAndSave(); } }
        }

        public bool Mirrored
        {
            get { return _mirrored; }
            set { if (_mirrored != value) { _mirrored = value; NotifyAndSave(); } }
        }

        public bool ShowStatsHUD
        {
            get { return _showStatsHUD; }
            set { if (_showStatsHUD != value) { _showStatsHUD = value; NotifyAndSave(); } }
        }

        public bool EnableSound
        {
            get { return _enableSound; }
            set { if (_enableSound != value) { _enableSound = value; NotifyAndSave(); } }
        }

        public bool EnableAutoSleep
        {
            get { return _enableAutoSleep; }
            set { if (_enableAutoSleep != value) { _enableAutoSleep = value; NotifyAndSave(); } }
        }

        public bool DemoMode
        {
            get { return _demoMode; }
            set { if (_demoMode != value) { _demoMode = value; RaiseChanged(); } }
        }

        public int TotalKeystrokes
        {
            get { return _totalKeystrokes; }
            set { _totalKeystrokes = value; SaveThrottled(); }
        }

        public int TotalMouseClicks
        {
            get { return _totalMouseClicks; }
            set { _totalMouseClicks = value; SaveThrottled(); }
        }

        public bool HasSavedPosition { get { return _hasSavedPosition; } }
        public int WindowX { get { return _windowX; } }
        public int WindowY { get { return _windowY; } }

        private AppSettings()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "BongoCatStudio");
            _configPath = Path.Combine(dir, "settings.ini");
            Load();
        }

        public void SaveWindowPosition(int x, int y)
        {
            _hasSavedPosition = true;
            _windowX = x;
            _windowY = y;
            SaveImmediate();
        }

        public void ResetCounters()
        {
            _totalKeystrokes = 0;
            _totalMouseClicks = 0;
            NotifyAndSave();
        }

        private void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }

        private void NotifyAndSave()
        {
            SaveImmediate();
            RaiseChanged();
        }

        private void SaveThrottled()
        {
            DateTime now = DateTime.UtcNow;
            if ((now - _lastSaveTime).TotalSeconds >= 5.0)
            {
                SaveImmediate();
            }
        }

        public void SaveImmediate()
        {
            _lastSaveTime = DateTime.UtcNow;
            try
            {
                string dir = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("breed=" + CatCatalog.Get(_selectedBreed).Key);
                sb.AppendLine("mode=" + DeskModeHelper.GetKey(_deskMode));
                sb.AppendLine("scale=" + _scale.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("opacity=" + _opacity.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("alwaysOnTop=" + (_alwaysOnTop ? "1" : "0"));
                sb.AppendLine("clickThrough=" + (_clickThrough ? "1" : "0"));
                sb.AppendLine("mirrored=" + (_mirrored ? "1" : "0"));
                sb.AppendLine("showStatsHUD=" + (_showStatsHUD ? "1" : "0"));
                sb.AppendLine("enableSound=" + (_enableSound ? "1" : "0"));
                sb.AppendLine("enableAutoSleep=" + (_enableAutoSleep ? "1" : "0"));
                sb.AppendLine("totalKeystrokes=" + _totalKeystrokes.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("totalMouseClicks=" + _totalMouseClicks.ToString(CultureInfo.InvariantCulture));
                if (_hasSavedPosition)
                {
                    sb.AppendLine("windowX=" + _windowX.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("windowY=" + _windowY.ToString(CultureInfo.InvariantCulture));
                }

                File.WriteAllText(_configPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Ignore disk write issues gracefully
            }
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_configPath)) return;
                string[] lines = File.ReadAllLines(_configPath, Encoding.UTF8);
                Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                    {
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        map[k] = v;
                    }
                }

                string val;
                double d;
                int iv;

                if (map.TryGetValue("breed", out val)) _selectedBreed = CatCatalog.ParseKey(val);
                if (map.TryGetValue("mode", out val)) _deskMode = DeskModeHelper.ParseKey(val);
                if (map.TryGetValue("scale", out val) && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    _scale = Math.Max(0.55, Math.Min(1.80, d));
                if (map.TryGetValue("opacity", out val) && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    _opacity = Math.Max(0.35, Math.Min(1.00, d));
                if (map.TryGetValue("alwaysOnTop", out val)) _alwaysOnTop = (val == "1");
                if (map.TryGetValue("clickThrough", out val)) _clickThrough = (val == "1");
                if (map.TryGetValue("mirrored", out val)) _mirrored = (val == "1");
                if (map.TryGetValue("showStatsHUD", out val)) _showStatsHUD = (val == "1");
                if (map.TryGetValue("enableSound", out val)) _enableSound = (val == "1");
                if (map.TryGetValue("enableAutoSleep", out val)) _enableAutoSleep = (val == "1");
                if (map.TryGetValue("totalKeystrokes", out val) && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out iv))
                    _totalKeystrokes = Math.Max(0, iv);
                if (map.TryGetValue("totalMouseClicks", out val) && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out iv))
                    _totalMouseClicks = Math.Max(0, iv);

                string sx, sy;
                int wx, wy;
                if (map.TryGetValue("windowX", out sx) && map.TryGetValue("windowY", out sy) &&
                    int.TryParse(sx, NumberStyles.Integer, CultureInfo.InvariantCulture, out wx) &&
                    int.TryParse(sy, NumberStyles.Integer, CultureInfo.InvariantCulture, out wy))
                {
                    _hasSavedPosition = true;
                    _windowX = wx;
                    _windowY = wy;
                }
            }
            catch
            {
                // Keep defaults on parse error
            }
        }
    }
}
