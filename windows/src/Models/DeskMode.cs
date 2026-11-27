using System;

namespace BongoCatWin
{
    public enum DeskMode
    {
        Standard = 0,
        Keyboard = 1,
        Bongo = 2
    }

    public static class DeskModeHelper
    {
        public static readonly DeskMode[] All = new DeskMode[]
        {
            DeskMode.Standard,
            DeskMode.Keyboard,
            DeskMode.Bongo
        };

        public static string GetKey(DeskMode mode)
        {
            switch (mode)
            {
                case DeskMode.Keyboard: return "keyboard";
                case DeskMode.Bongo: return "bongo";
                default: return "standard";
            }
        }

        public static DeskMode ParseKey(string key)
        {
            if (string.Equals(key, "keyboard", StringComparison.OrdinalIgnoreCase)) return DeskMode.Keyboard;
            if (string.Equals(key, "bongo", StringComparison.OrdinalIgnoreCase)) return DeskMode.Bongo;
            return DeskMode.Standard;
        }

        public static string GetDisplayName(DeskMode mode)
        {
            switch (mode)
            {
                case DeskMode.Keyboard: return "纯键盘双爪模式";
                case DeskMode.Bongo: return "经典手鼓模式";
                default: return "标准键鼠模式";
            }
        }

        public static string GetShortName(DeskMode mode)
        {
            switch (mode)
            {
                case DeskMode.Keyboard: return "键盘";
                case DeskMode.Bongo: return "手鼓";
                default: return "键鼠";
            }
        }

        public static string GetDescription(DeskMode mode)
        {
            switch (mode)
            {
                case DeskMode.Keyboard: return "全尺寸机械键盘，左右双爪高速交替敲击";
                case DeskMode.Bongo: return "经典双面手鼓，敲击触发音符与声波震动特效";
                default: return "左爪敲机械键盘，右爪实时同步鼠标移动与点击";
            }
        }

        public static DeskMode Next(DeskMode mode)
        {
            return (DeskMode)(((int)mode + 1) % All.Length);
        }
    }
}
