using System;
using System.Drawing;

namespace BongoCatWin
{
    public enum CatPattern
    {
        SolidWhite,
        OrangeTabby,
        Calico,
        MidnightBlack,
        Ragdoll,
        TuxedoCow
    }

    public enum CatAccessory
    {
        None,
        FishCharm,
        GoldBellCollar,
        PastelRibbon,
        Scarf
    }

    public enum CatBreedId
    {
        ClassicWhite = 0,
        OrangeTabby = 1,
        Calico = 2,
        MidnightBlack = 3,
        Ragdoll = 4,
        TuxedoCow = 5
    }

    public sealed class CatPalette
    {
        public Color BaseFur;
        public Color SecondaryFur;
        public Color MarkingColor;
        public Color SecondaryMarking;
        public Color InnerEar;
        public Color Outline;
        public Color EyeColor;
        public Color BlushColor;
        public Color NoseColor;
        public Color PawPadColor;
        public Color AccentColor;
        public Color CollarColor;
        public Color SwatchColor;
    }

    public sealed class CatBreedInfo
    {
        public CatBreedId Id;
        public string Key;
        public string DisplayName;
        public string EnglishName;
        public string Tagline;
        public string BadgeIcon;
        public CatPattern Pattern;
        public CatAccessory Accessory;
        public float Chubbiness;
        public bool HasCheekFluff;
        public CatPalette Palette;
    }

    public static class CatCatalog
    {
        public static readonly CatBreedInfo[] All = new CatBreedInfo[]
        {
            new CatBreedInfo
            {
                Id = CatBreedId.ClassicWhite,
                Key = "classicWhite",
                DisplayName = "经典白猫",
                EnglishName = "Classic Bongo",
                Tagline = "原版经典造型，软萌百搭",
                BadgeIcon = "白",
                Pattern = CatPattern.SolidWhite,
                Accessory = CatAccessory.None,
                Chubbiness = 1.00f,
                HasCheekFluff = false,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 252, 252, 253),
                    SecondaryFur = Color.FromArgb(255, 242, 242, 247),
                    MarkingColor = Color.FromArgb(255, 224, 224, 235),
                    SecondaryMarking = Color.FromArgb(255, 210, 210, 220),
                    InnerEar = Color.FromArgb(255, 255, 196, 209),
                    Outline = Color.FromArgb(255, 41, 41, 51),
                    EyeColor = Color.FromArgb(255, 36, 36, 46),
                    BlushColor = Color.FromArgb(255, 255, 173, 194),
                    NoseColor = Color.FromArgb(255, 255, 158, 178),
                    PawPadColor = Color.FromArgb(255, 255, 186, 201),
                    AccentColor = Color.FromArgb(255, 255, 115, 148),
                    CollarColor = Color.FromArgb(255, 255, 107, 133),
                    SwatchColor = Color.FromArgb(255, 255, 255, 255)
                }
            },
            new CatBreedInfo
            {
                Id = CatBreedId.OrangeTabby,
                Key = "orangeTabby",
                DisplayName = "大橘猫",
                EnglishName = "Ginger Tabby",
                Tagline = "额头虎斑 M 字，圆润贪吃",
                BadgeIcon = "橘",
                Pattern = CatPattern.OrangeTabby,
                Accessory = CatAccessory.FishCharm,
                Chubbiness = 1.07f,
                HasCheekFluff = true,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 250, 186, 105),
                    SecondaryFur = Color.FromArgb(255, 255, 240, 214),
                    MarkingColor = Color.FromArgb(255, 212, 115, 41),
                    SecondaryMarking = Color.FromArgb(255, 232, 143, 61),
                    InnerEar = Color.FromArgb(255, 252, 199, 194),
                    Outline = Color.FromArgb(255, 71, 43, 26),
                    EyeColor = Color.FromArgb(255, 56, 36, 20),
                    BlushColor = Color.FromArgb(255, 252, 140, 120),
                    NoseColor = Color.FromArgb(255, 235, 122, 112),
                    PawPadColor = Color.FromArgb(255, 250, 171, 163),
                    AccentColor = Color.FromArgb(255, 245, 140, 46),
                    CollarColor = Color.FromArgb(255, 56, 171, 148),
                    SwatchColor = Color.FromArgb(255, 250, 173, 76)
                }
            },
            new CatBreedInfo
            {
                Id = CatBreedId.Calico,
                Key = "calico",
                DisplayName = "三花猫",
                EnglishName = "Calico",
                Tagline = "橘黑奶油拼接，活泼元气",
                BadgeIcon = "花",
                Pattern = CatPattern.Calico,
                Accessory = CatAccessory.Scarf,
                Chubbiness = 1.00f,
                HasCheekFluff = false,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 252, 247, 237),
                    SecondaryFur = Color.FromArgb(255, 250, 242, 230),
                    MarkingColor = Color.FromArgb(255, 237, 143, 64),
                    SecondaryMarking = Color.FromArgb(255, 61, 56, 64),
                    InnerEar = Color.FromArgb(255, 255, 196, 204),
                    Outline = Color.FromArgb(255, 46, 41, 51),
                    EyeColor = Color.FromArgb(255, 51, 92, 56),
                    BlushColor = Color.FromArgb(255, 255, 168, 178),
                    NoseColor = Color.FromArgb(255, 245, 148, 158),
                    PawPadColor = Color.FromArgb(255, 250, 184, 191),
                    AccentColor = Color.FromArgb(255, 240, 138, 71),
                    CollarColor = Color.FromArgb(255, 235, 84, 92),
                    SwatchColor = Color.FromArgb(255, 252, 242, 222)
                }
            },
            new CatBreedInfo
            {
                Id = CatBreedId.MidnightBlack,
                Key = "midnightBlack",
                DisplayName = "午夜黑猫",
                EnglishName = "Midnight Black",
                Tagline = "曜石黑毛金铃铛，酷炫护眼",
                BadgeIcon = "黑",
                Pattern = CatPattern.MidnightBlack,
                Accessory = CatAccessory.GoldBellCollar,
                Chubbiness = 1.00f,
                HasCheekFluff = false,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 43, 46, 56),
                    SecondaryFur = Color.FromArgb(255, 61, 64, 79),
                    MarkingColor = Color.FromArgb(255, 69, 71, 89),
                    SecondaryMarking = Color.FromArgb(255, 31, 31, 41),
                    InnerEar = Color.FromArgb(255, 107, 84, 105),
                    Outline = Color.FromArgb(255, 18, 18, 26),
                    EyeColor = Color.FromArgb(255, 252, 204, 56),
                    BlushColor = Color.FromArgb(255, 242, 115, 148),
                    NoseColor = Color.FromArgb(255, 122, 107, 128),
                    PawPadColor = Color.FromArgb(255, 107, 92, 112),
                    AccentColor = Color.FromArgb(255, 252, 199, 64),
                    CollarColor = Color.FromArgb(255, 219, 51, 71),
                    SwatchColor = Color.FromArgb(255, 41, 43, 56)
                }
            },
            new CatBreedInfo
            {
                Id = CatBreedId.Ragdoll,
                Key = "ragdoll",
                DisplayName = "仙女布偶",
                EnglishName = "Ragdoll",
                Tagline = "湛蓝大眼绒毛腮，温柔优雅",
                BadgeIcon = "布",
                Pattern = CatPattern.Ragdoll,
                Accessory = CatAccessory.PastelRibbon,
                Chubbiness = 1.04f,
                HasCheekFluff = true,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 250, 245, 235),
                    SecondaryFur = Color.FromArgb(255, 242, 232, 219),
                    MarkingColor = Color.FromArgb(255, 120, 99, 87),
                    SecondaryMarking = Color.FromArgb(255, 158, 138, 122),
                    InnerEar = Color.FromArgb(255, 230, 194, 199),
                    Outline = Color.FromArgb(255, 66, 54, 48),
                    EyeColor = Color.FromArgb(255, 61, 148, 240),
                    BlushColor = Color.FromArgb(255, 255, 184, 204),
                    NoseColor = Color.FromArgb(255, 117, 89, 84),
                    PawPadColor = Color.FromArgb(255, 224, 178, 189),
                    AccentColor = Color.FromArgb(255, 97, 171, 250),
                    CollarColor = Color.FromArgb(255, 166, 196, 252),
                    SwatchColor = Color.FromArgb(255, 184, 212, 250)
                }
            },
            new CatBreedInfo
            {
                Id = CatBreedId.TuxedoCow,
                Key = "tuxedoCow",
                DisplayName = "警长奶牛",
                EnglishName = "Tuxedo Cow",
                Tagline = "黑白奶牛花纹，拆家小能手",
                BadgeIcon = "牛",
                Pattern = CatPattern.TuxedoCow,
                Accessory = CatAccessory.None,
                Chubbiness = 1.00f,
                HasCheekFluff = false,
                Palette = new CatPalette
                {
                    BaseFur = Color.FromArgb(255, 250, 250, 252),
                    SecondaryFur = Color.FromArgb(255, 240, 240, 245),
                    MarkingColor = Color.FromArgb(255, 41, 43, 54),
                    SecondaryMarking = Color.FromArgb(255, 61, 64, 76),
                    InnerEar = Color.FromArgb(255, 250, 194, 204),
                    Outline = Color.FromArgb(255, 36, 36, 46),
                    EyeColor = Color.FromArgb(255, 61, 163, 92),
                    BlushColor = Color.FromArgb(255, 255, 166, 186),
                    NoseColor = Color.FromArgb(255, 250, 161, 178),
                    PawPadColor = Color.FromArgb(255, 76, 71, 82),
                    AccentColor = Color.FromArgb(255, 64, 184, 115),
                    CollarColor = Color.FromArgb(255, 56, 143, 235),
                    SwatchColor = Color.FromArgb(255, 245, 245, 250)
                }
            }
        };

        public static CatBreedInfo Get(CatBreedId id)
        {
            int idx = (int)id;
            if (idx >= 0 && idx < All.Length) return All[idx];
            return All[0];
        }

        public static CatBreedId ParseKey(string key)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return All[i].Id;
            }
            return CatBreedId.ClassicWhite;
        }

        public static CatBreedId Next(CatBreedId current)
        {
            return (CatBreedId)(((int)current + 1) % All.Length);
        }

        public static CatBreedId Previous(CatBreedId current)
        {
            return (CatBreedId)(((int)current - 1 + All.Length) % All.Length);
        }
    }
}
