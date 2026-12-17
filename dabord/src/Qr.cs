using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace Dabord
{
    /// <summary>
    /// Un QR code (norme ISO 18004), écrit ici pour n'avoir besoin d'aucune bibliothèque : mode octets,
    /// correction L, versions 2 à 6 (jusqu'à 134 octets), masque 0. Sert au « code de l'élève ».
    /// </summary>
    public static class Qr
    {
        static readonly int[] Total = { 0, 26, 44, 70, 100, 134, 172 };
        static readonly int[] Ec = { 0, 7, 10, 15, 20, 26, 18 };
        static readonly int[] Blocs = { 0, 1, 1, 1, 1, 1, 2 };
        static readonly int[] Alignement = { 0, 0, 18, 22, 26, 30, 34 };

        /// <summary>La matrice du code : true = module noir. Null si le texte est trop long.</summary>
        public static bool[,] Coder(string texte)
        {
            byte[] octets = Encoding.UTF8.GetBytes(texte);
            int v = 2; // la version 1 (21 modules) est mal lue par certains lecteurs : on commence à 2
            while (v <= 6 && 4 + 8 + 8 * octets.Length > 8 * (Total[v] - Ec[v] * Blocs[v])) v++;
            if (v > 6) return null;
            int donnees = Total[v] - Ec[v] * Blocs[v];

            // Les bits : mode octets, longueur, données, fin, remplissage.
            List<bool> bits = new List<bool>();
            Action<int, int> ajouter = (val, n) => { for (int i = n - 1; i >= 0; i--) bits.Add(((val >> i) & 1) != 0); };
            ajouter(4, 4);
            ajouter(octets.Length, 8);
            foreach (byte o in octets) ajouter(o, 8);
            ajouter(0, Math.Min(4, donnees * 8 - bits.Count));
            while (bits.Count % 8 != 0) bits.Add(false);
            List<byte> cw = new List<byte>();
            for (int i = 0; i < bits.Count; i += 8) { int x = 0; for (int j = 0; j < 8; j++) x = (x << 1) | (bits[i + j] ? 1 : 0); cw.Add((byte)x); }
            for (int k = 0; cw.Count < donnees; k++) cw.Add(k % 2 == 0 ? (byte)0xEC : (byte)0x11);

            // Les blocs, leur correction d'erreurs, puis l'entrelacement.
            int nb = Blocs[v], longueur = Total[v] / nb, courts = nb - Total[v] % nb;
            byte[] diviseur = Generateur(Ec[v]);
            List<byte[]> blocs = new List<byte[]>();
            for (int i = 0, k = 0; i < nb; i++)
            {
                int n = longueur - Ec[v] + (i < courts ? 0 : 1);
                byte[] d = cw.Skip(k).Take(n).ToArray();
                k += n;
                byte[] e = Reste(d, diviseur);
                byte[] bloc = new byte[longueur + 1];
                Array.Copy(d, bloc, d.Length);
                Array.Copy(e, 0, bloc, longueur + 1 - Ec[v], e.Length);
                blocs.Add(bloc);
            }
            List<byte> tout = new List<byte>();
            for (int i = 0; i < blocs[0].Length; i++)
                for (int j = 0; j < blocs.Count; j++)
                    if (i != longueur - Ec[v] || j >= courts) tout.Add(blocs[j][i]);

            int t = v * 4 + 17;
            bool[,] m = new bool[t, t], fonction = new bool[t, t];
            Action<int, int, bool> poser = (x, y, noir) => { m[y, x] = noir; fonction[y, x] = true; };
            for (int i = 0; i < t; i++) { poser(6, i, i % 2 == 0); poser(i, 6, i % 2 == 0); }
            foreach (int[] c in new[] { new[] { 3, 3 }, new[] { t - 4, 3 }, new[] { 3, t - 4 } })
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int x = c[0] + dx, y = c[1] + dy, dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        if (x >= 0 && x < t && y >= 0 && y < t) poser(x, y, dist != 2 && dist != 4);
                    }
            if (v >= 2)
            {
                int a = Alignement[v];
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++) poser(a + dx, a + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }
            Format(m, fonction, t, poser);

            // Les données en zigzag, avec le masque 0.
            int bit = 0;
            for (int droite = t - 1; droite >= 1; droite -= 2)
            {
                if (droite == 6) droite = 5;
                for (int vert = 0; vert < t; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = droite - j;
                        bool monte = ((droite + 1) & 2) == 0;
                        int y = monte ? t - 1 - vert : vert;
                        if (fonction[y, x]) continue;
                        bool noir = bit < tout.Count * 8 && ((tout[bit >> 3] >> (7 - (bit & 7))) & 1) != 0;
                        bit++;
                        m[y, x] = noir ^ ((x + y) % 2 == 0);
                    }
            }
            return m;
        }

        static void Format(bool[,] m, bool[,] f, int t, Action<int, int, bool> poser)
        {
            int data = (1 << 3) | 0; // correction L (01), masque 0
            int rem = data;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int b = ((data << 10) | rem) ^ 0x5412;
            Func<int, bool> bitF = i => ((b >> i) & 1) != 0;
            for (int i = 0; i <= 5; i++) poser(8, i, bitF(i));
            poser(8, 7, bitF(6)); poser(8, 8, bitF(7)); poser(7, 8, bitF(8));
            for (int i = 9; i < 15; i++) poser(14 - i, 8, bitF(i));
            for (int i = 0; i < 8; i++) poser(t - 1 - i, 8, bitF(i));
            for (int i = 8; i < 15; i++) poser(8, t - 15 + i, bitF(i));
            poser(8, t - 8, true);
        }

        static int Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
            return z;
        }

        static byte[] Generateur(int degre)
        {
            int[] r = new int[degre];
            r[degre - 1] = 1;
            int racine = 1;
            for (int i = 0; i < degre; i++)
            {
                for (int j = 0; j < r.Length; j++) { r[j] = Mul(r[j], racine); if (j + 1 < r.Length) r[j] ^= r[j + 1]; }
                racine = Mul(racine, 2);
            }
            return r.Select(x => (byte)x).ToArray();
        }

        static byte[] Reste(byte[] data, byte[] div)
        {
            int[] r = new int[div.Length];
            foreach (byte o in data)
            {
                int facteur = o ^ r[0];
                Array.Copy(r, 1, r, 0, r.Length - 1);
                r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++) r[i] ^= Mul(div[i], facteur);
            }
            return r.Select(x => (byte)x).ToArray();
        }

        /// <summary>Le code en image, avec la marge blanche de 4 modules qu'exige la norme.</summary>
        public static ImageSource Image(string texte)
        {
            bool[,] m = Coder(texte);
            if (m == null) return null;
            int t = m.GetLength(0);
            DrawingGroup g = new DrawingGroup();
            using (DrawingContext d = g.Open())
            {
                d.DrawRectangle(Brushes.White, null, new Rect(0, 0, t + 8, t + 8));
                for (int y = 0; y < t; y++)
                    for (int x = 0; x < t; x++)
                        if (m[y, x]) d.DrawRectangle(Brushes.Black, null, new Rect(x + 4, y + 4, 1.02, 1.02));
            }
            g.Freeze();
            DrawingImage i = new DrawingImage(g);
            i.Freeze();
            return i;
        }
    }
}
