using System;
using System.Windows.Media;

namespace CashflowReborn3D
{
    public static class Loc
    {
        public static bool English;

        public static string T(string ru, string en)
        {
            return English ? en : ru;
        }

        public static string DollarWord
        {
            get { return "$"; }
        }

        public static string DollarsWord
        {
            get { return "$"; }
        }
    }

    public class GenType
    {
        public string NameRu;
        public string NameEn;
        public string DescRu;
        public string DescEn;
        public double Cost;
        public double Income;
        public Color Color;

        public GenType(string ru, string en, string dr, string de, double cost, double income, Color color)
        {
            NameRu = ru;
            NameEn = en;
            DescRu = dr;
            DescEn = de;
            Cost = cost;
            Income = income;
            Color = color;
        }

        public string DisplayName
        {
            get { return Loc.English ? NameEn : NameRu; }
        }

        public string DisplayDesc
        {
            get { return Loc.English ? DescEn : DescRu; }
        }
    }

    public static class GenTypes
    {
        // Economy pattern:
        //   prices: 50, 100, 250, then repeating x2, x2, x2.5
        //           (100M -> 250M -> 500M -> 1B -> 2.5B ...)
        //   note value: 2,3,4,5,7,9,11,13,15,17,20,25,
        //           then 30,35,40,50,60,75,100,150,200,250,325,425 ...
        public static readonly GenType[] Items = new GenType[]
        {
            new GenType("Common Generator", "Common Generator", "обычный куб", "a plain cube", 50, 2, Color.FromRgb(178,225,212)),
            new GenType("Tree Generator", "Tree Generator", "лиственный куб", "a leafy cube", 100, 3, Color.FromRgb(120,235,130)),
            new GenType("Rare Generator", "Rare Generator", "редкий куб", "a rare cube", 250, 4, Color.FromRgb(135,232,255)),
            new GenType("Epic Generator", "Epic Generator", "эпический куб", "an epic cube", 500, 5, Color.FromRgb(208,168,255)),
            new GenType("Legendary Generator", "Legendary Generator", "легендарный куб", "a legendary cube", 1000, 7, Color.FromRgb(255,150,200)),
            new GenType("Mythic Generator", "Mythic Generator", "мифический куб", "a mythic cube", 2500, 9, Color.FromRgb(255,235,135)),
            new GenType("Andromeda Generator", "Andromeda Generator", "галактический куб", "a galactic cube", 5000, 11, Color.FromRgb(175,150,255)),
            new GenType("Singularity Generator", "Singularity Generator", "переливающийся куб", "a shimmering cube", 10000, 13, Color.FromRgb(255,130,130)),
            new GenType("Spectrum Generator", "Spectrum Generator", "спектральный куб", "a spectrum cube", 25000, 15, Color.FromRgb(255,140,190)),
            new GenType("Aurora Generator", "Aurora Generator", "сияющий куб", "an aurora cube", 50000, 17, Color.FromRgb(130,255,190)),
            new GenType("Phase Generator", "Phase Generator", "фазовый куб", "a phase cube", 100000, 20, Color.FromRgb(140,190,255)),
            new GenType("Prism Generator", "Prism Generator", "призматический куб", "a prism cube", 250000, 25, Color.FromRgb(255,210,140)),
            new GenType("Comet Generator", "Comet Generator", "кометный куб", "a comet cube", 500000, 30, Color.FromRgb(190,240,255)),
            new GenType("Nebula Generator", "Nebula Generator", "туманный куб", "a nebula cube", 1000000, 35, Color.FromRgb(200,150,255)),
            new GenType("Void Generator", "Void Generator", "пустотный куб", "a void cube", 2500000, 40, Color.FromRgb(120,130,210)),
            new GenType("Time Generator", "Time Generator", "временной куб", "a time cube", 5000000, 50, Color.FromRgb(255,190,120)),
            new GenType("Dream Generator", "Dream Generator", "куб мечты", "a dream cube", 10000000, 60, Color.FromRgb(255,160,220)),
            new GenType("Infinity Generator", "Infinity Generator", "бесконечный куб", "an infinite cube", 25000000, 75, Color.FromRgb(150,255,230)),
            new GenType("Eternity Generator", "Eternity Generator", "вечный куб", "an eternal cube", 50000000, 100, Color.FromRgb(230,255,150)),
            new GenType("Omega Generator", "Omega Generator", "финальный куб", "the final cube", 100000000, 150, Color.FromRgb(255,255,210)),
            new GenType("Quantum Generator", "Quantum Generator", "квантовый куб", "a quantum cube", 250000000, 200, Color.FromRgb(255,140,255)),
            new GenType("Cosmos Generator", "Cosmos Generator", "космический куб", "a cosmic cube", 500000000, 250, Color.FromRgb(130,255,255)),
            new GenType("Paradox Generator", "Paradox Generator", "парадоксальный куб", "a paradox cube", 1000000000, 325, Color.FromRgb(255,205,130)),
            new GenType("Ultimate Generator", "Ultimate Generator", "предельный куб", "the ultimate cube", 2500000000, 425, Color.FromRgb(255,255,255))
        };

        // Particle theme per generator. Types 0-5 have no effects at all;
        // Andromeda (6) and above use one unique PNG each, indexed from 0.
        public static readonly int[] SpriteByType = new int[]
        {
            0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 4, 5,
            6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17
        };

        // Silhouette used to cut the sprite out of its square texture:
        // 0 circle, 1 leaf, 2 star, 3 diamond, 4 comet flame, 5 cloud,
        // 6 hourglass, 7 hex. No square quads are rendered.
        public static readonly int[] ShapeByType = new int[]
        {
            0, 0, 0, 0, 0, 0, 0, 0, 3, 1, 0, 3,
            4, 5, 0, 6, 2, 0, 1, 7, 0, 0, 3, 2
        };

        public static readonly Color[] GlowByType = new Color[]
        {
            Color.FromRgb(178,225,212), Color.FromRgb(120,235,130),
            Color.FromRgb(135,232,255), Color.FromRgb(208,168,255),
            Color.FromRgb(255,150,200), Color.FromRgb(255,235,135),
            Color.FromRgb(175,150,255), Color.FromRgb(255,130,130),
            Color.FromRgb(255,140,190), Color.FromRgb(130,255,190),
            Color.FromRgb(140,190,255), Color.FromRgb(255,210,140),
            Color.FromRgb(190,240,255), Color.FromRgb(200,150,255),
            Color.FromRgb(120,130,210), Color.FromRgb(255,190,120),
            Color.FromRgb(255,160,220), Color.FromRgb(150,255,230),
            Color.FromRgb(230,255,150), Color.FromRgb(255,255,210),
            Color.FromRgb(255,140,255), Color.FromRgb(130,255,255),
            Color.FromRgb(255,205,130), Color.FromRgb(255,255,255)
        };

        // 0 breathe, 1 sharp pulse, 2 light wave, 3 strobe, 4 white wash,
        // 5 channel drift, 6 full spectrum. Entries for types 0-5 are unused:
        // those generators stay completely static.
        public static readonly int[] ShimmerStyleByType = new int[]
        {
            0, 1, 2, 3, 4, 5, 0, 1, 6, 2, 3, 4,
            0, 1, 5, 2, 3, 4, 0, 1, 5, 2, 3, 4
        };

        // Every animated generator gets its own two-colour shimmer palette.
        // Types 0-5 are kept only to keep the arrays aligned; they stay static.
        public static readonly Color[] ShimmerPaletteA = new Color[]
        {
            Color.FromRgb(178,225,212), Color.FromRgb(120,235,130),
            Color.FromRgb(135,232,255), Color.FromRgb(208,168,255),
            Color.FromRgb(255,150,200), Color.FromRgb(255,235,135),
            Color.FromRgb(120,100,255), Color.FromRgb(255,90,90),
            Color.FromRgb(255,80,160), Color.FromRgb(80,255,170),
            Color.FromRgb(90,150,255), Color.FromRgb(255,200,100),
            Color.FromRgb(150,230,255), Color.FromRgb(180,110,255),
            Color.FromRgb(60,70,150), Color.FromRgb(255,170,70),
            Color.FromRgb(255,120,200), Color.FromRgb(80,255,210),
            Color.FromRgb(200,255,110), Color.FromRgb(255,245,180),
            Color.FromRgb(255,100,255), Color.FromRgb(80,240,255),
            Color.FromRgb(255,190,90), Color.FromRgb(255,255,255)
        };

        public static readonly Color[] ShimmerPaletteB = new Color[]
        {
            Color.FromRgb(178,225,212), Color.FromRgb(120,235,130),
            Color.FromRgb(135,232,255), Color.FromRgb(208,168,255),
            Color.FromRgb(255,150,200), Color.FromRgb(255,235,135),
            Color.FromRgb(210,170,255), Color.FromRgb(255,220,120),
            Color.FromRgb(80,220,255), Color.FromRgb(120,180,255),
            Color.FromRgb(180,230,255), Color.FromRgb(255,120,200),
            Color.FromRgb(255,255,255), Color.FromRgb(255,140,220),
            Color.FromRgb(130,120,220), Color.FromRgb(255,230,120),
            Color.FromRgb(160,140,255), Color.FromRgb(120,200,255),
            Color.FromRgb(110,255,170), Color.FromRgb(255,200,120),
            Color.FromRgb(120,220,255), Color.FromRgb(120,130,255),
            Color.FromRgb(200,120,255), Color.FromRgb(255,240,180)
        };

        // Particle personality: size, spin speed and drift multiplier are
        // different for every type starting with Andromeda (index 6).
        public static readonly double[] ParticleScaleByType = new double[]
        {
            1.00, 1.00, 1.00, 1.00, 1.00, 1.00,
            0.95, 1.15, 1.05, 0.90, 1.10, 1.20,
            0.85, 1.05, 0.80, 1.15, 1.00, 1.25,
            0.95, 1.10, 1.30, 0.90, 1.05, 1.35
        };

        public static readonly double[] ParticleSpinByType = new double[]
        {
            9, 9, 9, 9, 9, 9,
            9, 14, 11, 7, 16, 12,
            18, 8, 5, 15, 10, 20,
            6, 13, 22, 7, 17, 25
        };

        public static readonly double[] ParticleDriftByType = new double[]
        {
            1.00, 1.00, 1.00, 1.00, 1.00, 1.00,
            1.00, 1.20, 0.90, 0.80, 1.30, 1.10,
            1.40, 0.95, 0.70, 1.25, 1.00, 1.50,
            0.85, 1.15, 1.60, 0.75, 1.35, 1.70
        };

        // Smooth RGB shimmer for the spectrum generator.
        public static Color Gradient(int type, double phase)
        {
            double p = phase + type * 0.55;
            double r = 128 + 110 * Math.Sin(p);
            double g = 128 + 110 * Math.Sin(p + 2.094);
            double b = 128 + 110 * Math.Sin(p + 4.188);
            return Color.FromRgb((byte)Clamp255(r), (byte)Clamp255(g), (byte)Clamp255(b));
        }

        private static int Clamp255(double v)
        {
            if (v < 40) return 40;
            if (v > 255) return 255;
            return (int)v;
        }
    }

    public class Gen3D
    {
        public int Type;
        public int X;
        public int Y;
        public int Z;
        public double Notes;
    }
}
