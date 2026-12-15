using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Media;

namespace Dabord
{
    /// <summary>
    /// Une palette : trois couleurs choisies par l'étudiant. Tout le reste (fonds, textes, cadres) en est tiré,
    /// et chaque couleur est corrigée si elle devient difficile à lire.
    /// </summary>
    static class Palette
    {
        public class Modele { public string Id, Nom, Principale, Vive, Douce; }

        public static readonly List<Modele> Toutes = new List<Modele>
        {
            new Modele { Id = "dabord", Nom = "Dabord", Principale = "#3560FF", Vive = "#FFEE32", Douce = "#7ADBFF" },
            new Modele { Id = "regal", Nom = "Regal", Principale = "#C8102E", Vive = "#FF6B78", Douce = "#FFC2C8" },
            new Modele { Id = "ocean", Nom = "Océan", Principale = "#0B7A8C", Vive = "#5EF2D6", Douce = "#A8E6FF" },
            new Modele { Id = "violet", Nom = "Violet", Principale = "#6D3BE8", Vive = "#F5A8FF", Douce = "#FFD66B" },
            new Modele { Id = "soleil", Nom = "Coucher de soleil", Principale = "#C2410C", Vive = "#FFD23F", Douce = "#FFA8C5" },
            new Modele { Id = "foret", Nom = "Forêt", Principale = "#1F7A3D", Vive = "#C6F432", Douce = "#9FE3B4" },
            new Modele { Id = "rose", Nom = "Rose", Principale = "#D0216B", Vive = "#FFC2DC", Douce = "#9FE7FF" },
            new Modele { Id = "graphite", Nom = "Graphite", Principale = "#3D4656", Vive = "#F2F2F2", Douce = "#C9D2E0" },
        };

        /// <summary>Les couleurs proposées pour une palette à soi ou pour une matière.</summary>
        public static readonly string[] Nuancier =
        {
            "#3560FF", "#1A8CFF", "#0B7A8C", "#0B8A66", "#1F7A3D", "#4C6A1E", "#C4540A", "#C2410C",
            "#C8102E", "#D0216B", "#C2307F", "#A82FC0", "#7C4DF0", "#6D3BE8", "#3D4656", "#5A4636",
            "#FFEE32", "#FFD23F", "#FFB020", "#FF6B78", "#FFC2DC", "#F5A8FF", "#C6F432", "#5EF2D6",
            "#7ADBFF", "#A8E6FF", "#9FE3B4", "#FFD66B", "#FFA8C5", "#F2F2F2", "#C9D2E0", "#FFFFFF",
        };

        public static Modele Trouver(string id) { return Toutes.Find(p => p.Id == id) ?? Toutes[0]; }

        // ---------- Calculs de couleur

        public static Color Lire(string hex, Color sinon)
        {
            hex = (hex ?? "").Trim().TrimStart('#');
            uint v;
            if (hex.Length != 6 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return sinon;
            return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        }

        public static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        static double Lin(byte v) { double c = v / 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
        public static double Luminance(Color c) { return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B); }
        public static double Contraste(Color a, Color b) { double x = Luminance(a), y = Luminance(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }

        public static Color Melanger(Color a, Color b, double part)
        {
            Func<byte, byte, byte> m = (x, y) => (byte)Math.Round(x + (y - x) * part);
            return Color.FromRgb(m(a.R, b.R), m(a.G, b.G), m(a.B, b.B));
        }

        /// <summary>Rapproche la couleur du blanc ou du noir jusqu'à ce qu'elle se lise bien sur le fond donné.</summary>
        public static Color Lisible(Color c, Color fond, double voulu)
        {
            Color vers = Luminance(fond) > 0.4 ? Colors.Black : Colors.White;
            for (int i = 0; i <= 20 && Contraste(c, fond) < voulu; i++) c = Melanger(c, vers, 0.08);
            return c;
        }

        public static void Teinte(Color c, out double h, out double s)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min, l = (max + min) / 2;
            s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1));
            h = d == 0 ? 0 : max == r ? 60 * (((g - b) / d) % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        public static Color Hsl(double h, double s, double l)
        {
            s = Math.Max(0, Math.Min(1, s)); l = Math.Max(0, Math.Min(1, l));
            double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r, g, b;
            if (h < 60) { r = c; g = x; b = 0; } else if (h < 120) { r = x; g = c; b = 0; } else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; } else if (h < 300) { r = x; g = 0; b = c; } else { r = c; g = 0; b = x; }
            Func<double, byte> o = v => (byte)Math.Round(Math.Max(0, Math.Min(1, v + m)) * 255);
            return Color.FromRgb(o(r), o(g), o(b));
        }
    }
}
