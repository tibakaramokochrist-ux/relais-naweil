using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Data.Pdf;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Dabord
{
    /// <summary>Lit les mots d'un PDF ou d'une image avec la reconnaissance de texte de Windows. Rien ne sort du PC.</summary>
    public static class Ocr
    {
        /// <summary>Les pages du document, six au plus.</summary>
        public static async Task<List<Page>> Lire(string chemin)
        {
            OcrEngine moteur = OcrEngine.TryCreateFromLanguage(new Language("fr-FR")) ?? OcrEngine.TryCreateFromUserProfileLanguages();
            if (moteur == null) throw new InvalidOperationException("La lecture de texte n'est pas installée dans Windows. Ajoute le français dans Paramètres > Heure et langue > Langue.");

            List<Page> pages = new List<Page>();
            StorageFile fichier = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(chemin)).EnTache().ConfigureAwait(false);
            if (Path.GetExtension(chemin).ToLowerInvariant() == ".pdf")
            {
                PdfDocument pdf = await PdfDocument.LoadFromFileAsync(fichier).EnTache().ConfigureAwait(false);
                for (uint i = 0; i < Math.Min(pdf.PageCount, 6u); i++)
                    using (PdfPage feuille = pdf.GetPage(i))
                    using (InMemoryRandomAccessStream flux = new InMemoryRandomAccessStream())
                    {
                        double echelle = 2800 / Math.Max(feuille.Size.Width, feuille.Size.Height);
                        PdfPageRenderOptions o = new PdfPageRenderOptions { DestinationWidth = (uint)(feuille.Size.Width * echelle), DestinationHeight = (uint)(feuille.Size.Height * echelle) };
                        await feuille.RenderToStreamAsync(flux, o).EnTache().ConfigureAwait(false);
                        pages.Add(await Image(moteur, flux, 1).ConfigureAwait(false));
                    }
            }
            else
                using (IRandomAccessStream flux = await fichier.OpenAsync(FileAccessMode.Read).EnTache().ConfigureAwait(false))
                    pages.Add(await Image(moteur, flux, 2800).ConfigureAwait(false));
            return pages;
        }

        static async Task<Page> Image(OcrEngine moteur, IRandomAccessStream flux, int grandir)
        {
            BitmapDecoder d = await BitmapDecoder.CreateAsync(flux).EnTache().ConfigureAwait(false);
            double cote = Math.Max(d.PixelWidth, d.PixelHeight), max = Math.Min(OcrEngine.MaxImageDimension, 4000);
            // Les petites images sont agrandies : la lecture est bien meilleure.
            double k = cote > max ? max / cote : cote < grandir ? Math.Min(3, grandir / cote) : 1;
            BitmapTransform t = new BitmapTransform { ScaledWidth = (uint)(d.PixelWidth * k), ScaledHeight = (uint)(d.PixelHeight * k), InterpolationMode = BitmapInterpolationMode.Fant };
            using (SoftwareBitmap b = await d.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, t, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage).EnTache().ConfigureAwait(false))
            {
                OcrResult r = await moteur.RecognizeAsync(b).EnTache().ConfigureAwait(false);
                Page p = new Page { L = b.PixelWidth, H = b.PixelHeight };
                p.Mots = r.Lines.SelectMany(l => l.Words).Select(m => new Mot(m.Text, m.BoundingRect.X, m.BoundingRect.Y, m.BoundingRect.Width, m.BoundingRect.Height)).ToList();
                byte[] px = new byte[4 * p.L * p.H];
                Windows.Storage.Streams.Buffer tampon = new Windows.Storage.Streams.Buffer((uint)px.Length);
                b.CopyToBuffer(tampon);
                using (DataReader lecteur = DataReader.FromBuffer(tampon)) lecteur.ReadBytes(px);
                p.Gris = new byte[p.L * p.H];
                for (int i = 0; i < p.Gris.Length; i++) p.Gris[i] = (byte)((px[4 * i] + 2 * px[4 * i + 1] + px[4 * i + 2]) / 4);
                return p;
            }
        }
    }

    /// <summary>Attend les opérations de Windows sans l'assembly « Windows » que réclame l'AsTask standard.</summary>
    static class Attente
    {
        public static Task<T> EnTache<T>(this IAsyncOperation<T> o)
        {
            TaskCompletionSource<T> t = new TaskCompletionSource<T>();
            o.Completed = (x, e) =>
            {
                if (e == AsyncStatus.Completed) t.TrySetResult(x.GetResults());
                else if (e == AsyncStatus.Error) t.TrySetException(x.ErrorCode);
                else t.TrySetCanceled();
            };
            return t.Task;
        }

        public static Task EnTache(this IAsyncAction o)
        {
            TaskCompletionSource<bool> t = new TaskCompletionSource<bool>();
            o.Completed = (x, e) =>
            {
                if (e == AsyncStatus.Completed) t.TrySetResult(true);
                else if (e == AsyncStatus.Error) t.TrySetException(x.ErrorCode);
                else t.TrySetCanceled();
            };
            return t.Task;
        }
    }
}
