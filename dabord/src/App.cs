using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

[assembly: TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle(Dabord.Edition.Titre)]
[assembly: AssemblyCompany("Regal")]
[assembly: AssemblyProduct("Dabord")]
[assembly: AssemblyCopyright("© 2026 Regal. Tous droits réservés.")]
[assembly: AssemblyVersion("0.7.0.0")]

namespace Dabord
{
    /// <summary>
    /// Édition du hackathon : elle vit à côté du vrai Dabord sans jamais le toucher.
    /// Données dans son propre dossier, pas de lancement avec Windows, pas de mise à jour depuis GitHub
    /// (qui remplacerait ce programme par le Dabord publié), et elle ne ferme jamais le vrai Dabord.
    /// </summary>
    static class Edition
    {
        public const string Nom = "Dabord-Relais";

        /// <summary>
        /// Nom affiché de l'application combinée Dabord + Relais (titre de la fenêtre, icône près de l'horloge).
        /// Nom provisoire : le nom définitif n'est pas encore choisi. Le changer ici suffit.
        /// Ne pas changer Nom en même temps : il désigne le dossier des données.
        /// </summary>
        public const string Titre = "Dabord - édition Relais";
    }

    static class Demarrage
    {
        const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Accord = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; // l'interrupteur du Gestionnaire des tâches

        public static bool Actif
        {
            get
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Cle)) if (k == null || k.GetValue("Dabord") == null) return false;
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Accord)) { byte[] b = k == null ? null : k.GetValue("Dabord") as byte[]; return b == null || b.Length == 0 || b[0] % 2 == 0; }
            }
            set
            {
                if (value) using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Accord, true)) if (k != null) k.DeleteValue("Dabord", false);
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Cle))
                    if (value) k.SetValue("Dabord", "\"" + Assembly.GetExecutingAssembly().Location + "\" --discret"); else k.DeleteValue("Dabord", false);
            }
        }

        /// <summary>Au tout premier lancement, Dabord se met au démarrage et le dit. Ensuite, il respecte le choix de l'étudiant.</summary>
        public static void Preparer(Moteur m)
        {
            // Ouvert depuis un fichier zip ou un dossier temporaire : ce chemin n'existera plus demain.
            if (Assembly.GetExecutingAssembly().Location.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) return;
            bool actif = Actif;
            if (actif) Actif = true; // le programme a pu être déplacé : on remet le bon chemin
            if (m.D.Reglages.DemarrageVu) return;
            m.D.Reglages.DemarrageVu = true;
            m.Enregistrer();
            if (actif) return;
            Actif = true;
            Rappel.Montrer("Dabord se lancera avec Windows.", "Sans fenêtre, juste son icône près de l'horloge, pour compter ton temps d'écran. Ça se change dans Réglages.", "Non merci", () => Actif = false);
        }
    }

    /// <summary>Le raccourci du menu Démarrer : sans lui, la recherche de Windows ne trouve pas Dabord.</summary>
    static class Raccourci
    {
        public static void Poser(string dossier)
        {
            string exe = Assembly.GetExecutingAssembly().Location, lien = Path.Combine(dossier, "Dabord.lnk");
            if (exe.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) return;
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return;
            dynamic shell = Activator.CreateInstance(type);
            try
            {
                dynamic r = shell.CreateShortcut(lien);
                try
                {
                    // Déjà là et juste : on n'y touche pas. Le programme a été déplacé : on corrige.
                    if (File.Exists(lien) && string.Equals((string)r.TargetPath, exe, StringComparison.OrdinalIgnoreCase)) return;
                    Directory.CreateDirectory(dossier);
                    r.TargetPath = exe;
                    r.WorkingDirectory = Path.GetDirectoryName(exe);
                    r.IconLocation = exe + ",0";
                    r.Description = "D'abord tes tâches, ensuite les réseaux";
                    r.Save();
                }
                finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(r); }
            }
            catch (Exception e) { if (!(e is System.Runtime.InteropServices.COMException || e is UnauthorizedAccessException || e is IOException)) throw; }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
    }

    static class App
    {
        [STAThread]
        static void Main(string[] args)
        {
            // DABORD_DOSSIER permet d'essayer l'application sans toucher aux vraies données.
            string dossier = Environment.GetEnvironmentVariable("DABORD_DOSSIER");
            bool essai = !string.IsNullOrEmpty(dossier);
            if (!essai) dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Edition.Nom);

            bool premier;
            string marque = Edition.Nom + "-" + (essai ? "essai" : "app");
            using (Mutex seul = new Mutex(true, marque, out premier))
            using (EventWaitHandle appel = new EventWaitHandle(false, EventResetMode.AutoReset, marque + "-ouvrir"))
            {
                if (!premier && !Remplacer(seul)) { appel.Set(); return; }
                Lancer(dossier, Array.IndexOf(args, "--discret") >= 0, Array.IndexOf(args, "--maj") >= 0, essai, appel);
                GC.KeepAlive(seul);
            }
        }

        /// <summary>
        /// Si le Dabord déjà ouvert date d'avant ce programme, c'est une ancienne version : on l'arrête et on prend sa place.
        /// Ses données sont déjà sur le disque, elles sont enregistrées à chaque changement.
        /// </summary>
        static bool Remplacer(Mutex seul)
        {
            Process moi = Process.GetCurrentProcess();
            DateTime version = File.GetLastWriteTime(Assembly.GetExecutingAssembly().Location);
            bool arrete = false;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == moi.Id || Famille(p.ProcessName) != Famille(moi.ProcessName) || p.SessionId != moi.SessionId || p.StartTime >= version) continue;
                    p.Kill();
                    arrete |= p.WaitForExit(5000);
                }
                catch (Exception) { } // déjà fermé, ou pas à nous
            }
            if (!arrete) return false;
            try { return seul.WaitOne(5000); }
            catch (AbandonedMutexException) { return true; }
        }

        /// <summary>« Dabord (1) », téléchargé une deuxième fois, est toujours Dabord.</summary>
        static string Famille(string nom) { return System.Text.RegularExpressions.Regex.Replace(nom, @"( \(\d+\)| - .*)$", "").ToLowerInvariant(); }

        static void Lancer(string dossier, bool discret, bool apresMaj, bool essai, EventWaitHandle appel)
        {
            Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Stock stock = new Stock(dossier);
            Ui.Choisir(stock.D.Reglages);
            Moteur m = new Moteur(stock);
            Fenetre f = new Fenetre(m);
            Icon icone = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            f.Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icone.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

            Action ouvrir = () => { f.Show(); if (f.WindowState == WindowState.Minimized) f.WindowState = WindowState.Normal; f.Activate(); };
            m.Ouvrir = () => { f.Aller(0); ouvrir(); };
            m.Reduire = () => { if (f.IsVisible) f.WindowState = WindowState.Minimized; };

            Forms.NotifyIcon tray = new Forms.NotifyIcon { Icon = icone, Text = Edition.Titre, Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
            bool quitte = false;
            tray.ContextMenuStrip.Items.Add("Ouvrir Dabord", null, (s, e) => ouvrir());
            tray.ContextMenuStrip.Items.Add("Quitter", null, (s, e) =>
            {
                int reste = m.D.AFaire(DateTime.Now).Count;
                if (reste > 0 && Question.Poser(null, "Quitter Dabord ?", "Il te reste " + reste + (reste > 1 ? " tâches" : " tâche") + " pour aujourd'hui. Sans Dabord, plus rien n'est bloqué.", "Rester", "Quitter") != 1) return;
                quitte = true;
                app.Shutdown();
            });
            m.Maj.Icone = oui => tray.Visible = oui;
            m.Maj.Visible = () => f.IsVisible;
            tray.MouseClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) ouvrir(); };

            f.Closing += (s, e) =>
            {
                if (quitte) return;
                e.Cancel = true;
                f.Hide();
                if (m.D.Reglages.Accueilli) return;
                m.D.Reglages.Accueilli = true;
                m.Enregistrer();
                Rappel.Montrer("Dabord reste là.", "Il continue à veiller près de l'horloge. Clic droit sur son icône pour le quitter.", null, null);
            };
            app.SessionEnding += (s, e) => { quitte = true; m.Enregistrer(); };
            app.Exit += (s, e) => { m.Quitter(); tray.Visible = false; tray.Dispose(); };

            RegisteredWaitHandle attente = ThreadPool.RegisterWaitForSingleObject(appel, (s, t) => f.Dispatcher.BeginInvoke(ouvrir), null, Timeout.Infinite, false);
            m.Demarrer();
            if (!discret) f.Show();
            // Édition du hackathon : ni lancement avec Windows, ni raccourci, ni mise à jour (voir Edition).
            app.Run();
            attente.Unregister(null);
            // Tout est enregistré. Après la lecture d'un PDF, le composant PDF de Windows bloque une fermeture normale.
            Process.GetCurrentProcess().Kill();
        }
    }
}
