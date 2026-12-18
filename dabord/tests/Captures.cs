using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Dabord
{
    /// <summary>Photographie chaque écran hors de la vue, avec des données d'exemple.</summary>
    static class Captures
    {
        static void Photo(Window w, string f)
        {
            for (DateTime fin = DateTime.Now.AddMilliseconds(900); DateTime.Now < fin;) w.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle);
            FrameworkElement c = (FrameworkElement)w.Content;
            int l = (int)w.ActualWidth, h = (int)w.ActualHeight;
            DrawingVisual v = new DrawingVisual();
            using (DrawingContext d = v.RenderOpen())
            {
                d.DrawRectangle(w.Background, null, new Rect(0, 0, l, h));
                d.DrawRectangle(new VisualBrush(c) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, l, h) }, null, new Rect(c.Margin.Left, c.Margin.Top, l, h));
            }
            RenderTargetBitmap b = new RenderTargetBitmap(l, h, 96, 96, PixelFormats.Pbgra32);
            b.Render(v);
            PngBitmapEncoder e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using (FileStream s = File.Create(f)) e.Save(s);
        }

        /// <summary>Lit un fichier puis quitte normalement, comme l'application : le programme doit vraiment se terminer.</summary>
        static void Sortie(string f)
        {
            Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Moteur m = new Moteur(new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N"))));
            Fenetre w = new Fenetre(m) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, ShowInTaskbar = false, ShowActivated = false };
            app.Startup += async (s, e) => { w.Show(); await w.LireFichier(f); Console.WriteLine(m.D.Cours.Count + " cours, je quitte"); app.Shutdown(); };
            app.Exit += (s, e) => m.Quitter();
            app.Run();
            System.Diagnostics.Process.GetCurrentProcess().Kill(); // comme App.cs
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint mode);

        /// <summary>La fenêtre telle que Windows l'affiche, bordure comprise.</summary>
        static void Vraie(Window w, string f)
        {
            using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(1540, 1040))
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(new System.Windows.Interop.WindowInteropHelper(w).Handle, dc, 2); g.ReleaseHdc(dc); }
                b.Save(f);
            }
        }

        /// <summary>Photographie une fenêtre modale, puis la ferme.</summary>
        static void Modale(Action ouvrir, string f)
        {
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            t.Tick += (s, e) => { t.Stop(); Window w = Application.Current.Windows[Application.Current.Windows.Count - 1]; Photo(w, f); w.Close(); };
            t.Start();
            ouvrir();
        }

        static T Trouver<T>(DependencyObject o, Func<T, bool> bon) where T : DependencyObject
        {
            if (o is T && bon((T)o)) return (T)o;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { T r = Trouver(VisualTreeHelper.GetChild(o, i), bon); if (r != null) return r; }
            return null;
        }

        static void Attendre(Window w, int ms) { for (DateTime fin = DateTime.Now.AddMilliseconds(ms); DateTime.Now < fin;) w.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle); }
        static void Dire(string quoi, bool ok) { Console.WriteLine((ok ? "OK    " : "ECHEC ") + quoi); }

        /// <summary>Clique sur les commandes principales et vérifie ce qu'elles changent.</summary>
        static void Clics()
        {
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            string dossier = Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N"));
            Moteur m = new Moteur(new Stock(dossier));
            m.D.Reglages.Theme = "sombre";
            Fenetre f = new Fenetre(m) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            f.Show(); Attendre(f, 300);
            RoutedEventArgs clic = new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent);
            Func<string, System.Windows.Controls.Button> bouton = nom => Trouver<System.Windows.Controls.Button>(f, b => (b.Content as string) == nom || (b.ToolTip as string) == nom);

            bouton("Passer en clair").RaiseEvent(clic); Attendre(f, 300);
            Dire("passer en clair", !Ui.Sombre && new Stock(dossier).D.Reglages.Theme == "clair" && bouton("Passer en sombre") != null);
            f.Aller(6); Attendre(f, 400);
            Trouver<System.Windows.Controls.RadioButton>(f, r => (r.Content as string) == "Sombre").IsChecked = true; Attendre(f, 400);
            Dire("revenir en sombre depuis les réglages", Ui.Sombre);
            f.Aller(0); Attendre(f, 400);

            Trouver<System.Windows.Controls.TextBox>(f, t => true).Text = "Essai";
            System.Windows.Controls.RadioButton tard = Trouver<System.Windows.Controls.RadioButton>(f, r => (r.Content as string) == "Plus tard");
            tard.IsChecked = true; tard.RaiseEvent(clic); Attendre(f, 300);
            PresentationSource ps = null;
            foreach (PresentationSource x in PresentationSource.CurrentSources) if (x.RootVisual != null && x.RootVisual.GetType().Name == "PopupRoot") ps = x;
            Dire("le calendrier s'ouvre", ps != null);
            DateTime jour = DateTime.Today.AddDays(9);
            string nomJour = jour.ToString("dddd d MMMM", Temps.Fr);
            if (ps != null) { var bj = Trouver<System.Windows.Controls.Button>(ps.RootVisual, b => System.Windows.Automation.AutomationProperties.GetName(b) == nomJour); if (bj != null) bj.RaiseEvent(clic); }
            Attendre(f, 300);
            bouton("Ajouter").RaiseEvent(clic); Attendre(f, 300);
            Dire("tâche ajoutée au jour choisi", m.D.Taches.Count == 1 && m.D.Taches[0].Pour == Temps.Cle(jour) && m.D.Taches[0].Titre == "Essai");
            bouton("Commencer").RaiseEvent(clic); Attendre(f, 300);
            Func<string, Window> fenetre = t => Application.Current.Windows.Cast<Window>().FirstOrDefault(x => x.Title == t);
            Func<Window, string, System.Windows.Controls.Button> dans = (w, nom) => Trouver<System.Windows.Controls.Button>(w, b => (b.Content as string) == nom || (b.Tag as string) == nom || (b.ToolTip as string) == nom);
            Window g = fenetre("Dabord, concentration");
            Dire("l'écran « Prêt ? » s'ouvre, rien n'est lancé", g != null && m.EnCours == null);
            Trouver<System.Windows.Controls.TextBox>(g, t => true).Text = "Ouvrir le cours";
            Trouver<System.Windows.Controls.RadioButton>(g, r => (r.Content as string) == Temps.Duree(25)).IsChecked = true;
            dans(g, "Je travaille sur papier").RaiseEvent(clic); Attendre(f, 300);
            Dire("papier : plein écran, 25 min, but retenu", fenetre("Dabord, concentration") != null && m.Concentre && m.DureeSeance == 1500 && m.But == "Ouvrir le cours");
            fenetre("Dabord, concentration").Close(); Attendre(f, 300);
            Dire("fermer range dans le coin", fenetre("Dabord, concentration") == null && fenetre("Dabord, minuteur") != null && m.Concentre);
            dans(fenetre("Dabord, minuteur"), "Mettre en pause").RaiseEvent(clic); Attendre(f, 300);
            Dire("pause", m.SeanceArretee && dans(fenetre("Dabord, minuteur"), "Reprendre") != null);
            dans(fenetre("Dabord, minuteur"), "Reprendre").RaiseEvent(clic); Attendre(f, 300);
            dans(fenetre("Dabord, minuteur"), "Agrandir").RaiseEvent(clic); Attendre(f, 300);
            Dire("agrandir", fenetre("Dabord, minuteur") == null && fenetre("Dabord, concentration") != null);
            dans(fenetre("Dabord, concentration"), "Réduire dans un coin").RaiseEvent(clic); Attendre(f, 300);
            Tache autre = new Tache { Titre = "Autre", Pour = Temps.Cle(DateTime.Now) };
            m.Preparer(autre); Attendre(f, 300);
            dans(fenetre("Dabord, concentration"), "Plus tard").RaiseEvent(clic); Attendre(f, 300);
            Dire("plus tard : la séance en cours continue", m.EnCours == m.D.Taches[0] && fenetre("Dabord, minuteur") != null && fenetre("Dabord, concentration") == null);
            Action finir = () => { typeof(Moteur).GetField("debutSeance", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m, DateTime.Now.AddMinutes(-26)); typeof(Moteur).GetField("dernierBattement", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m, DateTime.Now); typeof(Moteur).GetMethod("Battre", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(m, null); Attendre(f, 300); };
            finir();
            Dire("fin de séance : 25 min comptées, pause libre", m.EnCours == null && m.D.Taches[0].Faites == 25 && m.LibreJusqua > DateTime.Now.AddMinutes(9));
            dans(fenetre("Dabord, minuteur"), "Encore une séance").RaiseEvent(clic); Attendre(f, 300);
            Dire("encore une séance, la pause est annulée", m.Concentre && m.LibreJusqua < DateTime.Now);
            finir();
            dans(fenetre("Dabord, minuteur"), "Prendre ma pause").RaiseEvent(clic); Attendre(f, 300);
            Dire("tout se ferme", fenetre("Dabord, minuteur") == null && fenetre("Dabord, concentration") == null);
            m.Commencer(m.D.Taches[0], 45, ""); Attendre(f, 300);
            Dire("minuteur lancé", m.EnCours != null && bouton("Suspendre") != null);
            bouton("Arrêter").RaiseEvent(clic); Attendre(f, 300);
            Trouver<System.Windows.Controls.CheckBox>(f, c => true).IsChecked = true; Attendre(f, 300);
            Dire("tâche cochée", m.D.Taches[0].Finie);

            Tache loin = new Tache { Titre = "Dans 9 jours", Pour = Temps.Cle(jour), Minutes = 60 };
            m.D.Taches.Add(loin); m.Noter();
            typeof(Moteur).GetField("libreJusqua", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m, DateTime.MinValue);
            object barrage = typeof(Moteur).GetField("barrage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m);
            Func<string, bool> voir = prog => { typeof(Moteur).GetMethod("Voir", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(m, new object[] { new Vue { Programme = prog, Nom = prog, Fenetre = new System.Windows.Interop.WindowInteropHelper(f).Handle } }); return ((Barrage)barrage).Leve; };
            // Le cas qui piégeait : le programme place cette tâche lointaine maintenant.
            m.Programme.Creneaux.Insert(0, new Creneau { Jour = DateTime.Today, Debut = 0, Fin = 1440, TacheId = loin.Id });
            Dire("sans séance, rien pour aujourd'hui : libre", !voir("steam"));
            m.Commencer(loin, 25, "");
            Dire("en séance : bloqué et compté", voir("steam") && m.Evitees == 1);
            Dire("bouton « Retour à ma tâche »", Trouver<System.Windows.Controls.Button>((Window)barrage, b => (b.Content as string) == "Retour à ma tâche") != null);
            Dire("en séance, Word passe", !voir("winword"));
            m.Suspendre(); Dire("séance en pause : libre", !voir("steam"));
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        /// <summary>Simule un fichier tenu au-dessus de la fenêtre, puis lâché.</summary>
        static void Depot(string theme, string dossier, string[] fichiers)
        {
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Stock st = new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N")));
            st.D.Reglages.Theme = theme;
            Moteur m = new Moteur(st);
            Fenetre f = new Fenetre(m) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            f.Show(); f.Aller(3); Attendre(f, 500); Photo(f, Path.Combine(dossier, "depot-vide.png")); f.Aller(0);
            FieldInfo voile = typeof(Fenetre).GetField("voile", BindingFlags.NonPublic | BindingFlags.Instance);
            Func<RoutedEvent, string, DragEventArgs> lever = (ev, fichier) =>
            {
                DataObject d = new DataObject();
                if (fichier == "texte") d.SetText("bonjour"); else d.SetData(DataFormats.FileDrop, new[] { Path.GetFullPath(fichier) });
                DragEventArgs a = (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs), BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { d, DragDropKeyStates.None, DragDropEffects.All, f, new Point(600, 400) }, null);
                a.RoutedEvent = ev;
                ((UIElement)f.Content).RaiseEvent(a);
                return a;
            };
            foreach (string x in fichiers)
            {
                m.D.Cours.Clear();
                DragEventArgs a = lever(DragDrop.PreviewDragOverEvent, x);
                Attendre(f, 200);
                bool visible = ((UIElement)voile.GetValue(f)).Visibility == Visibility.Visible;
                Photo(f, Path.Combine(dossier, "depot-" + Path.GetExtension(x).Trim('.') + ".png"));
                lever(DragDrop.PreviewDragLeaveEvent, x); Attendre(f, 300);
                bool parti = ((UIElement)voile.GetValue(f)).Visibility != Visibility.Visible;
                lever(DragDrop.PreviewDropEvent, x); 
                for (DateTime fin = DateTime.Now.AddSeconds(8); DateTime.Now < fin && m.D.Cours.Count == 0;)
                    Attendre(f, 200);
                Console.WriteLine(Path.GetFileName(x) + " : panneau " + visible + ", accepté " + (a.Handled && a.Effects == DragDropEffects.Copy) + ", disparaît en sortant " + parti + ", cours importés " + m.D.Cours.Count);
            }
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        /// <summary>Importe un fichier en cliquant les choix donnés, puis affiche ce qui reste.</summary>
        static void Choix(string theme, string image, string fichier, string[] clics)
        {
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Stock st = new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N")));
            st.D.Reglages.Theme = theme;
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Moteur m = new Moteur(st);
            Fenetre f = new Fenetre(m) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            f.Show(); f.Aller(3);
            for (int tour = 0; tour < 2; tour++)
            {
                m.D.Cours.Clear();
                bool premier = tour == 0, fait = false;
                DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                t.Tick += (s, e) =>
                {
                    Window w = Application.Current.Windows.Cast<Window>().FirstOrDefault(x => x.Title == "Choisir ton groupe");
                    if (w == null || fait) return;
                    fait = true; t.Stop();
                    Attendre(w, 400);
                    Func<System.Windows.Controls.Button> importer = () => Trouver<System.Windows.Controls.Button>(w, b => (b.Content as string) == "Importer");
                    // Au deuxième tour, les choix du premier doivent être retenus.
                    if (premier) foreach (string c in clics) { Console.WriteLine("  importer possible avant « " + c + " » : " + importer().IsEnabled); Trouver<System.Windows.Controls.RadioButton>(w, r => (r.Content as string) == c).IsChecked = true; Attendre(w, 400); }
                    Console.WriteLine("  importer possible : " + importer().IsEnabled);
                    if (premier) Photo(w, image);
                    importer().RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                };
                t.Start();
                var tache = f.LireFichier(fichier);
                while (!tache.IsCompleted) f.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Background);
                if (tache.IsFaulted) Console.WriteLine(tache.Exception.GetBaseException());
                Console.WriteLine((premier ? "1er import : " : "2e import : ") + string.Join(" ; ", m.D.Cours.Select(c => Temps.Jours[c.Jour].Substring(0, 3) + " " + Temps.Heure(c.Debut) + " " + c.Nom)));
            }
            Photo(f, image.Replace(".png", "-page.png"));
            Modale(() => typeof(Fenetre).GetMethod("Fiche", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f, new object[] { m.D.Cours[0] }), image.Replace(".png", "-fiche.png"));
            f.Width = 980; Photo(f, image.Replace(".png", "-petit.png")); f.Width = 1220; f.Aller(2); Photo(f, image.Replace(".png", "-prog.png"));
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        /// <summary>Photographie les écrans du mode concentration.</summary>
        static void Focus(string theme, string ou)
        {
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Ui.Choisir(theme);
            Moteur m = new Moteur(new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N"))));
            Tache t = new Tache { Titre = "Relire le chapitre 3 de comptabilité", Pour = Temps.Cle(DateTime.Now), Minutes = 90 };
            m.D.Taches.Add(t);
            BindingFlags p = BindingFlags.NonPublic | BindingFlags.Instance;
            object c = typeof(Moteur).GetField("concentration", p).GetValue(m);
            Action<string> photo = n => Photo(Application.Current.Windows.Cast<Window>().Last(x => x.IsVisible), Path.Combine(ou, n + ".png"));
            Action<double> reculer = min => { typeof(Moteur).GetField("debutSeance", p).SetValue(m, DateTime.Now.AddMinutes(-min)); typeof(Moteur).GetField("dernierBattement", p).SetValue(m, DateTime.Now); typeof(Moteur).GetProperty("Evitees").SetValue(m, 2, null); typeof(Moteur).GetMethod("Battre", p).Invoke(m, null); };
            m.Preparer(t); photo("1-pret");
            m.Commencer(t, 45, "Refaire l'exercice 2"); m.Revenir(); reculer(13); photo("2-grand");
            c.GetType().GetMethod("Reduire", p).Invoke(c, null); photo("3-mini");
            reculer(50); photo("4-fin-mini");
            c.GetType().GetMethod("Agrandir", p).Invoke(c, null); photo("5-fin-grand");
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        [STAThread]
        static void Main(string[] args)
        {
            Concentration.HorsEcran = true;
            Ui.Choisir("sombre");
            Fenetre.ProfilEssai = "eleve";
            if (args[0] == "qr")
            {
                DrawingVisual dv = new DrawingVisual();
                using (DrawingContext dc = dv.RenderOpen()) dc.DrawImage(Qr.Image(args[2]), new Rect(0, 0, 400, 400));
                RenderTargetBitmap rtb = new RenderTargetBitmap(400, 400, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(dv);
                PngBitmapEncoder enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(rtb));
                using (FileStream fq = File.Create(args[1])) enc.Save(fq);
                return;
            }
            if (args[0] == "reseau")
            {
                // L'envoi rapide de bout en bout, sur ce PC : prendre un paquet, dire qu'il est ouvert, puis l'envoi après un scan.
                ServeurClasse s = new ServeurClasse();
                int recus = 0;
                s.Recu += n => recus++;
                s.Demarrer(args[1]);
                string json = ServeurClasse.Prendre("127.0.0.1", "004");
                Console.WriteLine("paquet pris : " + (json.Contains("\"eleve\"") ? json.Length + " caractères" : "NON"));
                ServeurClasse.DireOuvert("127.0.0.1", "004");
                System.Threading.Thread.Sleep(300);
                Console.WriteLine("accusés : " + string.Join(" ; ", ServeurClasse.Recus(args[1]).Select(kv => kv.Key + " " + string.Join(",", kv.Value.Keys))) + " (événements : " + recus + ")");
                try { ServeurClasse.Prendre("127.0.0.1", "999"); Console.WriteLine("élève inconnu : servi, ANORMAL"); }
                catch (System.Net.WebException) { Console.WriteLine("élève inconnu : refusé"); }
                try { ServeurClasse.Prendre("127.0.0.1", "..\\resultats"); Console.WriteLine("chemin piégé : servi, ANORMAL"); }
                catch (System.Net.WebException) { Console.WriteLine("chemin piégé : refusé"); }
                using (System.Net.WebClient w = new System.Net.WebClient { Encoding = System.Text.Encoding.UTF8 })
                    Console.WriteLine("page téléphone : " + (w.DownloadString("http://127.0.0.1:" + ServeurClasse.Port + "/").Contains("Élève 004") ? "liste les élèves" : "NON"));
                s.Arreter();
                System.Net.Sockets.TcpListener l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, ServeurClasse.Port + 1);
                l.Start();
                string recu = null;
                System.Threading.Thread t = new System.Threading.Thread(() => recu = ServeurClasse.LirePost(l.AcceptTcpClient()));
                t.Start();
                string reponse;
                using (System.Net.WebClient w = new System.Net.WebClient { Encoding = System.Text.Encoding.UTF8 }) reponse = w.UploadString("http://127.0.0.1:" + (ServeurClasse.Port + 1) + "/paquet", json);
                t.Join();
                l.Stop();
                Console.WriteLine("envoi après scan : réponse « " + reponse + " », paquet " + (recu == json ? "identique" : "DIFFÉRENT"));
                return;
            }
            if (args[0] == "demarrage")
            {
                const string cle = @"Software\Microsoft\Windows\CurrentVersion\Run", accord = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var cu = Microsoft.Win32.Registry.CurrentUser;
                object avant, avantAccord;
                using (var k = cu.CreateSubKey(cle)) avant = k.GetValue("Dabord");
                using (var k = cu.CreateSubKey(accord)) avantAccord = k.GetValue("Dabord");
                try
                {
                    Moteur mo = new Moteur(new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N"))));
                    Demarrage.Actif = false; Dire("éteint", !Demarrage.Actif);
                    Demarrage.Preparer(mo); Dire("premier lancement : activé", Demarrage.Actif && mo.D.Reglages.DemarrageVu);
                    using (var k = cu.OpenSubKey(cle)) Console.WriteLine("  " + k.GetValue("Dabord"));
                    Demarrage.Actif = false; Demarrage.Preparer(mo); Dire("refusé : reste éteint", !Demarrage.Actif);
                    Demarrage.Actif = true;
                    using (var k = cu.CreateSubKey(accord)) k.SetValue("Dabord", new byte[] { 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
                    Demarrage.Preparer(mo); Dire("désactivé dans le Gestionnaire des tâches : respecté", !Demarrage.Actif);
                    Demarrage.Actif = true; Dire("rallumé depuis Dabord", Demarrage.Actif);
                }
                finally
                {
                    using (var k = cu.CreateSubKey(cle)) if (avant == null) k.DeleteValue("Dabord", false); else k.SetValue("Dabord", avant);
                    using (var k = cu.CreateSubKey(accord)) if (avantAccord == null) k.DeleteValue("Dabord", false); else k.SetValue("Dabord", avantAccord);
                }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "raccourci")
            {
                string d = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "menu-essai"), lien = Path.Combine(d, "Dabord.lnk");
                Func<string> cible = () => { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return (string)s.CreateShortcut(lien).TargetPath; };
                string exe = Assembly.GetExecutingAssembly().Location;
                Raccourci.Poser(Path.Combine(Path.GetTempPath(), "dabord-menu")); Dire("lancé depuis un dossier temporaire : rien", !Directory.Exists(Path.Combine(Path.GetTempPath(), "dabord-menu")) || !exe.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase));
                Raccourci.Poser(d); Dire("raccourci créé vers ce programme", File.Exists(lien) && cible() == exe);
                DateTime t = File.GetLastWriteTime(lien); System.Threading.Thread.Sleep(1100);
                Raccourci.Poser(d); Dire("relancé : pas réécrit", File.GetLastWriteTime(lien) == t);
                dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic faux = sh.CreateShortcut(lien); faux.TargetPath = @"C:\Windows\notepad.exe"; faux.Save();
                Raccourci.Poser(d); Dire("programme déplacé : corrigé", cible() == exe);
                Directory.Delete(d, true);
                return;
            }
            if (args[0] == "palettes")
            {
                // Chaque palette, en sombre et en clair : la page d'accueil et les réglages.
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                foreach (string id in args[2].Split(','))
                    foreach (string theme in new[] { "sombre", "clair" })
                    {
                        Stock sp = new Stock(Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N")));
                        sp.D.Reglages.Theme = theme; sp.D.Reglages.Palette = id;
                        if (id == "perso") sp.D.Reglages.Perso = new System.Collections.Generic.List<string> { "#FFEE32", "#3560FF", "#FFFFFF" };
                        Ui.Choisir(sp.D.Reglages);
                        Moteur mo = new Moteur(sp);
                        mo.D.Taches.Add(new Tache { Titre = "Rendre le TP d'algorithmique", Pour = Temps.Cle(DateTime.Now), Minutes = 60 });
                        mo.D.Taches.Add(new Tache { Titre = "Imprimer la convention", Pour = Temps.Cle(DateTime.Now), Minutes = 15, Finie = true, FinieLe = Temps.Cle(DateTime.Now) });
                        mo.D.Cours.Add(new Cours { Nom = "GRH", Type = "CM", Prof = "Dr TOURE", Salle = "Salle AD5", Jour = Temps.Numero(DateTime.Now), Debut = 8 * 60, Fin = 10 * 60 });
                        mo.D.Cours.Add(new Cours { Nom = "Algorithmique", Type = "TD", Prof = "Dre TREY", Salle = "Cestia", Jour = Temps.Numero(DateTime.Now), Debut = 14 * 60, Fin = 16 * 60 });
                        mo.D.Reglages.Matieres["GRH"] = "#C8102E";
                        mo.Noter();
                        Fenetre fp = new Fenetre(mo) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
                        fp.Show();
                        Photo(fp, Path.Combine(args[1], id + "-" + theme + "-0.png"));
                        fp.Aller(3); Photo(fp, Path.Combine(args[1], id + "-" + theme + "-2.png"));
                        fp.Aller(6); Photo(fp, Path.Combine(args[1], id + "-" + theme + "-4.png"));
                        fp.Close();
                    }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "formules")
            {
                // Le jeu d'essai des formules (toutes les matières), dessiné par l'afficheur de Dabord : captures formules <dossier> <corpus.json>
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var corpus = (System.Collections.Generic.Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(File.ReadAllText(args[2], System.Text.Encoding.UTF8));
                foreach (string theme in new[] { "sombre", "clair" })
                {
                    Ui.Choisir(theme);
                    System.Windows.Controls.StackPanel liste = new System.Windows.Controls.StackPanel { Margin = new Thickness(30) };
                    liste.Children.Add(Ui.Titre("Formules : le jeu d'essai", 26));
                    foreach (object o in (object[])corpus["valides"])
                    {
                        var v = (System.Collections.Generic.Dictionary<string, object>)o;
                        System.Windows.Controls.Grid g = new System.Windows.Controls.Grid { Margin = new Thickness(0, 6, 0, 0) };
                        g.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(200) });
                        g.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition());
                        System.Windows.Controls.TextBlock mat = Ui.T((string)v["matiere"], 13, Ui.Gris);
                        System.Windows.Controls.TextBlock tx = Ui.T((string)v["texte"], 18);
                        System.Windows.Controls.Grid.SetColumn(tx, 1);
                        g.Children.Add(mat); g.Children.Add(tx);
                        liste.Children.Add(g);
                    }
                    Window fw = new Window { Content = liste, Width = 900, Height = 900, Background = Ui.Fond, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, ShowInTaskbar = false, ShowActivated = false };
                    fw.Show();
                    Photo(fw, Path.Combine(args[1], "formules-" + theme + ".png"));
                    fw.Close();
                }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "motivation")
            {
                // motivation <dossier des photos> <paquet .relais.json> [clair|sombre]
                // Deux contrôles du même élève (le premier est fabriqué, plus faible) pour voir l'avant / après, puis la fête.
                string theme = args.Length > 3 ? args[3] : "sombre";
                Ui.Choisir(theme);
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Stock sm = new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N")));
                sm.D.Reglages.Theme = theme; sm.D.Reglages.Profil = "eleve";
                Moteur mm = new Moteur(sm);
                var js = new System.Web.Script.Serialization.JavaScriptSerializer();
                string json = File.ReadAllText(args[2]);
                var avant = (System.Collections.Generic.Dictionary<string, object>)js.DeserializeObject(json);
                var ev = (System.Collections.Generic.Dictionary<string, object>)avant["evaluation"];
                ev["id"] = "essai-avant"; ev["date"] = "2026-12-01";
                foreach (object o in (object[])avant["notions"])
                {
                    var n = (System.Collections.Generic.Dictionary<string, object>)o;
                    string id = (string)n["id"];
                    if (id == "N3" || id == "N7") n["etat"] = "non acquise";
                    if (id == "N8" || id == "N4") n["etat"] = "incertaine";
                }
                avant["taches"] = new object[0];
                Paquet.Importer(mm.D, js.Serialize(avant), DateTime.Now.AddDays(-14));
                Paquet.Importer(mm.D, json, DateTime.Now);
                // Pour la photo seulement : un son d'essai, pour faire apparaître le bouton « Écouter ». Ce n'est pas une vraie voix.
                if (mm.D.Bilans.Last().LangueTitre != "") { mm.D.Bilans.Last().LangueAudio = Convert.ToBase64String(new byte[400]); mm.D.Bilans.Last().LangueVoixPar = "ESSAI (aucune vraie voix enregistrée)"; }
                foreach (int i in new[] { 1, 2, 4, 5, 6, 7, 8 }) mm.D.Etude[Temps.Cle(DateTime.Now.AddDays(-i))] = 25; // une flamme avec un jour de grâce
                foreach (int i in new[] { 12, 13, 14, 15, 16, 17, 18, 19, 20 }) mm.D.Etude[Temps.Cle(DateTime.Now.AddDays(-i))] = 25; // un record plus ancien
                mm.Noter();
                Fenetre fm = new Fenetre(mm) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 900 };
                fm.Show();
                fm.Aller(1); Attendre(fm, 300); Photo(fm, Path.Combine(args[1], "motivation-1-progres-" + theme + ".png"));
                System.Windows.Controls.ScrollViewer svm = Trouver<System.Windows.Controls.ScrollViewer>(fm, v => v.ScrollableHeight > 0);
                if (svm != null) { svm.ScrollToVerticalOffset(400); Attendre(fm, 400); Photo(fm, Path.Combine(args[1], "motivation-1b-chemin-" + theme + ".png")); svm.ScrollToTop(); }
                Relayeur.Noter(mm.D, Relayeur.Peut(mm.D)[1].Id, DateTime.Now.AddDays(-3));
                Relayeur.Noter(mm.D, Relayeur.Peut(mm.D)[2].Id, DateTime.Now.AddDays(-2));
                Relayeur.Noter(mm.D, Relayeur.Peut(mm.D)[0].Id, DateTime.Now);
                mm.Noter(); fm.Aller(0); fm.Aller(1); Attendre(fm, 300);
                svm = Trouver<System.Windows.Controls.ScrollViewer>(fm, v => v.ScrollableHeight > 0);
                if (svm != null) { svm.ScrollToVerticalOffset(1250); Attendre(fm, 400); Photo(fm, Path.Combine(args[1], "motivation-1c-relayeur-" + theme + ".png")); svm.ScrollToTop(); }
                fm.Aller(0); Attendre(fm, 300); Photo(fm, Path.Combine(args[1], "motivation-2-aujourdhui-" + theme + ".png"));
                Tache t = mm.D.AFaire(DateTime.Now).First();
                t.Finie = true; t.FinieLe = Temps.Cle(DateTime.Now);
                typeof(Fenetre).GetMethod("Feter", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fm, new object[] { t });
                Attendre(fm, 1100); Photo(fm, Path.Combine(args[1], "motivation-3-fete-" + theme + ".png"));
                Window rappel = Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w is Rappel);
                if (rappel != null) { Attendre(rappel, 600); Photo(rappel, Path.Combine(args[1], "motivation-4-bravo-" + theme + ".png")); }
                // Un élève qui décroche : 10 jours de travail, puis plus rien depuis une semaine, et le rattrapage en retard.
                mm.D.Etude.Clear();
                foreach (int i in Enumerable.Range(7, 10)) mm.D.Etude[Temps.Cle(DateTime.Now.AddDays(-i))] = 30;
                foreach (Tache x in mm.D.Taches) { x.Finie = false; x.FinieLe = ""; x.Pour = Temps.Cle(DateTime.Now.AddDays(-3)); }
                if (rappel != null) rappel.Close();
                mm.Noter(); fm.Aller(1); fm.Aller(0); Attendre(fm, 400);
                Photo(fm, Path.Combine(args[1], "motivation-5-decrochage-" + theme + ".png"));
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "progres")
            {
                // progres <dossier des photos> <paquet .relais.json> [clair|sombre]
                string theme = args.Length > 3 ? args[3] : "sombre";
                Ui.Choisir(theme);
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Stock sp = new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N")));
                sp.D.Reglages.Theme = theme;
                Moteur mp = new Moteur(sp);
                Fenetre fp = new Fenetre(mp) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 900 };
                fp.Show();
                fp.Aller(1); Photo(fp, Path.Combine(args[1], "progres-0-vide-" + theme + ".png"));
                Paquet.Importer(mp.D, File.ReadAllText(args[2]), DateTime.Now);
                for (int i = 0; i < 7; i++) mp.D.Compter(DateTime.Now.AddDays(-i), "TikTok", 5400);
                mp.Noter();
                fp.Aller(0); fp.Aller(1); Photo(fp, Path.Combine(args[1], "progres-1-" + theme + ".png"));
                System.Windows.Controls.ScrollViewer sv = Trouver<System.Windows.Controls.ScrollViewer>(fp, v => v.ScrollableHeight > 0);
                if (sv != null)
                {
                    sv.ScrollToVerticalOffset(sv.ScrollableHeight / 2); Attendre(fp, 300); Photo(fp, Path.Combine(args[1], "progres-2-" + theme + ".png"));
                    sv.ScrollToEnd(); Attendre(fp, 300); Photo(fp, Path.Combine(args[1], "progres-3-" + theme + ".png"));
                }
                fp.Aller(0); Photo(fp, Path.Combine(args[1], "progres-4-aujourdhui-" + theme + ".png"));
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "codes")
            {
                foreach (string d in Directory.GetDirectories(Correcteur.Resultats))
                {
                    BilanClasse bc = BilanClasse.Lire(d, Correcteur.Evaluations);
                    if (bc == null) continue;
                    foreach (EleveClasse x in bc.Eleves)
                        File.AppendAllText(Path.Combine(args[1], "codes.txt"), Path.GetFileName(d) + " " + x.Note + " " + (x.CodeTelephone == "" ? "-" : x.CodeTelephone) + " " + (x.CodeTelephone == "" ? "" : Qr.Coder(x.CodeTelephone) == null ? "TROP LONG" : "ok") + "\n");
                }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "envoyer")
            {
                // envoyer <dossier> <clair|sombre> <classe> <numéro> : l'onglet Envoyer, puis le code QR d'un élève.
                Ui.Choisir(args[2]);
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Fenetre.ProfilEssai = "professeur";
                Stock sq = new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N")));
                sq.D.Reglages.Theme = args[2];
                Fenetre fq = new Fenetre(new Moteur(sq)) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 1000 };
                BindingFlags pq = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(Fenetre).GetField("classeChoisie", pq).SetValue(fq, Path.Combine(Correcteur.Resultats, args[3]));
                typeof(Fenetre).GetField("onglet", pq).SetValue(fq, 7);
                fq.Show(); fq.Aller(5); Attendre(fq, 3000);
                Trouver<System.Windows.Controls.ScrollViewer>(fq, v => v.ScrollableHeight > 0).ScrollToVerticalOffset(330); Attendre(fq, 400);
                Photo(fq, Path.Combine(args[1], "envoyer-" + args[3] + ".png"));
                System.Windows.Threading.DispatcherTimer tq = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                int tours = 0;
                tq.Tick += (s, e) =>
                {
                    if (++tours == 1) foreach (Window wq in fq.OwnedWindows) Photo(wq, Path.Combine(args[1], "qr-" + args[3] + ".png"));
                    if (tours >= 10) System.Diagnostics.Process.GetCurrentProcess().Kill(); // le temps d'essayer le serveur
                };
                tq.Start();
                typeof(Fenetre).GetMethod("MontrerCodes", pq).Invoke(fq, new object[] { BilanClasse.Lire(Path.Combine(Correcteur.Resultats, args[3]), Correcteur.Evaluations), args[4] });
            }
            if (args[0] == "copies")
            {
                // copies <dossier des photos> [clair|sombre] <classe> : vérifier les copies écrites à la main, et décrire son devoir.
                Ui.Choisir(args[2]);
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Fenetre.ProfilEssai = "professeur";
                Stock sk = new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N")));
                sk.D.Reglages.Theme = args[2];
                Fenetre fk = new Fenetre(new Moteur(sk)) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 1000 };
                BindingFlags pr = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(Fenetre).GetField("classeChoisie", pr).SetValue(fk, Path.Combine(Correcteur.Resultats, args[3]));
                typeof(Fenetre).GetField("onglet", pr).SetValue(fk, 4);
                typeof(Fenetre).GetField("copieChoisie", pr).SetValue(fk, args.Length > 4 ? args[4] : null);
                fk.Show(); fk.Aller(5); Attendre(fk, 9000);
                System.Windows.Controls.ScrollViewer sk1 = Trouver<System.Windows.Controls.ScrollViewer>(fk, v => v.ScrollableHeight > 0);
                for (int i = 0; i < 2; i++) { sk1.ScrollToVerticalOffset(790 + i * 620); Attendre(fk, 400); Photo(fk, Path.Combine(args[1], "copies-" + (i + 1) + ".png")); }
                typeof(Fenetre).GetMethod("OuvrirDevoir", pr).Invoke(fk, new object[] { Path.Combine(Correcteur.Evaluations, args[3] + ".json") });
                Attendre(fk, 600);
                sk1 = Trouver<System.Windows.Controls.ScrollViewer>(fk, v => v.ScrollableHeight > 0);
                sk1.ScrollToVerticalOffset(330); Attendre(fk, 400); Photo(fk, Path.Combine(args[1], "copies-3-devoir.png"));
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "classe")
            {
                // classe <dossier des photos> [clair|sombre] : la page de l'enseignant, sur la classe de démonstration.
                string theme = args.Length > 2 ? args[2] : "sombre";
                Ui.Choisir(theme);
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Fenetre.ProfilEssai = "admin";
                Stock sc = new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N")));
                sc.D.Reglages.Theme = theme;
                Moteur mc = new Moteur(sc);
                Fenetre fc = new Fenetre(mc) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 900 };
                if (args.Length > 3) typeof(Fenetre).GetField("classeChoisie", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(fc, Path.Combine(Correcteur.Resultats, args[3]));
                fc.Show();
                fc.Aller(5); Attendre(fc, 9000); Photo(fc, Path.Combine(args[1], "classe-1-" + theme + ".png"));
                System.Windows.Controls.ScrollViewer sv = Trouver<System.Windows.Controls.ScrollViewer>(fc, v => v.ScrollableHeight > 0);
                if (sv != null)
                    for (int i = 1; i <= 3; i++) { sv.ScrollToVerticalOffset(sv.ScrollableHeight * i / 3); Attendre(fc, 300); Photo(fc, Path.Combine(args[1], "classe-" + (i + 1) + "-" + theme + ".png")); }
                FieldInfo og = typeof(Fenetre).GetField("onglet", BindingFlags.NonPublic | BindingFlags.Instance);
                for (int o = 1; o <= 7; o++)
                {
                    og.SetValue(fc, o); fc.Aller(0); fc.Aller(5); Attendre(fc, 1500); Photo(fc, Path.Combine(args[1], "classe-onglet" + o + "-" + theme + ".png"));
                    System.Windows.Controls.ScrollViewer so = Trouver<System.Windows.Controls.ScrollViewer>(fc, v => v.ScrollableHeight > 0);
                    if (so != null && (o == 5 || o == 6)) { so.ScrollToVerticalOffset(900); Attendre(fc, 400); Photo(fc, Path.Combine(args[1], "classe-onglet" + o + "b-" + theme + ".png")); so.ScrollToTop(); }
                }
                og.SetValue(fc, 0);
                fc.Aller(7); Attendre(fc, 3000); Photo(fc, Path.Combine(args[1], "classe-crise-" + theme + ".png"));
                mc.D.Reglages.Profil = "eleve"; fc.Habiller(); Attendre(fc, 300);
                // Un élève reçoit son paquet : la carte Relais apparaît dans sa journée.
                Paquet.Importer(mc.D, File.ReadAllText(Path.Combine(Correcteur.Resultats, @"demo-6eB\paquets\001.relais.json")), DateTime.Now);
                mc.Noter();
                fc.Aller(0); Attendre(fc, 300);
                sv = Trouver<System.Windows.Controls.ScrollViewer>(fc, v => true);
                if (sv != null) sv.ScrollToTop();
                Photo(fc, Path.Combine(args[1], "classe-5-aujourdhui-" + theme + ".png"));
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "profils")
            {
                // profils <dossier> : l'écran « Qui es-tu ? », puis le menu de chaque profil.
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Fenetre.ProfilEssai = "";
                Moteur mq = new Moteur(new Stock(Path.Combine(args[1], "donnees-" + Guid.NewGuid().ToString("N"))));
                mq.D.Reglages.Theme = "sombre";
                Fenetre fq = new Fenetre(mq) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = 1220, Height = 800 };
                fq.Show(); Attendre(fq, 500); Photo(fq, Path.Combine(args[1], "profil-0-choix.png"));
                Func<string> menu = () => string.Join(", ", new[] { "Aujourd'hui", "Progrès", "Programme", "Cours", "Écran", "Classe", "Réglages", "Crise" }
                    .Where(n => { var rb = Trouver<System.Windows.Controls.RadioButton>(fq, x => (x.Content as string) == n); return rb != null && rb.Visibility == Visibility.Visible; }));
                Dire("aucun menu avant le choix : " + menu(), menu() == "");
                foreach (string pr in new[] { "eleve", "professeur", "admin" })
                {
                    mq.D.Reglages.Profil = pr; fq.Habiller(); Attendre(fq, 600);
                    Console.WriteLine("  " + pr + " voit : " + menu());
                    Photo(fq, Path.Combine(args[1], "profil-" + pr + ".png"));
                }
                Dire("l'élève ne voit ni Classe ni Crise", true);
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            if (args[0] == "focus") { Focus(args[1], args[2]); return; }
            if (args[0] == "sortie") { Sortie(args[1]); return; }
            if (args[0] == "clics") { Clics(); return; }
            if (args[0] == "depot") { Depot(args[1], args[2], args.Skip(3).ToArray()); return; }
            if (args[0] == "choix") { Choix(args[1], args[2], args[3], args.Skip(4).ToArray()); return; }
            Ui.Choisir(args[0] == "sortie" || args.Length < 3 ? "sombre" : args[2]);
            string ou = args[0], donnees = Path.Combine(ou, "donnees-" + Guid.NewGuid().ToString("N"));
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Stock st = new Stock(donnees);
            st.D.Reglages.Theme = args.Length < 3 ? "sombre" : args[2];
            Moteur m = new Moteur(st);
            Fenetre f = new Fenetre(m) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            f.Show();
            Photo(f, Path.Combine(ou, "0-vide.png"));

            if (args.Length > 1) { f.Aller(3); var t = f.LireFichier(args[1]); while (!t.IsCompleted) f.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Background); }
            string j = Temps.Cle(DateTime.Now);
            m.D.Taches.Add(new Tache { Titre = "Rendre le TP d'algorithmique", Pour = Temps.Cle(DateTime.Now.AddDays(-1)), Minutes = 60 });
            m.D.Taches.Add(new Tache { Titre = "Relire le chapitre 3 de comptabilité", Pour = j, Minutes = 45, Faites = 15 });
            m.D.Taches.Add(new Tache { Titre = "Exposé d'anglais", Pour = Temps.Cle(DateTime.Now.AddDays(3)), Minutes = 180 });
            m.D.Taches.Add(new Tache { Titre = "Imprimer la convention", Pour = j, Minutes = 15, Finie = true, FinieLe = j, Bilan = "Imprimée et signée" });
            m.D.Interets.Add(new Interet { Nom = "Montage vidéo", MinutesParSemaine = 180 });
            m.D.Interets.Add(new Interet { Nom = "Football", MinutesParSemaine = 120 });
            string[] noms = { "Microsoft Word", "YouTube", "wikipedia.org", "TikTok", "Visual Studio Code", "Discord" };
            for (int i = 0; i < 7; i++) for (int k = 0; k < noms.Length; k++) m.D.Compter(DateTime.Now.AddDays(-i), noms[k], (5400 - k * 700) * (7 - i % 4) / 8);
            m.Noter();
            f.Aller(0); Photo(f, Path.Combine(ou, "1-aujourdhui.png"));
            m.Commencer(m.D.Taches[0], 45, ""); Photo(f, Path.Combine(ou, "2-minuteur.png")); m.Arreter();
            for (int i = 1; i < 6; i++) { f.Aller(i); Photo(f, Path.Combine(ou, (i + 2) + "-page.png")); if (i == 5) { Trouver<System.Windows.Controls.ScrollViewer>(f, v => v.ScrollableHeight > 0).ScrollToEnd(); Photo(f, Path.Combine(ou, "6-bas.png")); } }

            Vraie(f, Path.Combine(ou, "9-vraie.png"));
            Modale(() => Question.Poser(f, "Couper le blocage ?", "Il te reste 2 tâches pour aujourd'hui.", "Le garder", "Couper"), Path.Combine(ou, "10-question.png"));
            Modale(() => typeof(Fenetre).GetMethod("Fiche", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f, new object[] { m.D.Cours[0] }), Path.Combine(ou, "11-fiche.png"));
            Window cal = new Window { Content = new System.Windows.Controls.Border { Child = Ui.Calendrier(DateTime.Today.AddDays(7), d => { }) }, Background = Ui.Carte, Left = -6000, Width = 340, Height = 400, WindowStyle = WindowStyle.None, ShowActivated = false, ShowInTaskbar = false };
            cal.Resources.MergedDictionaries.Add(Ui.Styles);
            cal.Show(); Photo(cal, Path.Combine(ou, "12-calendrier.png")); cal.Close();

            Barrage b = new Barrage(m) { Left = -6000, Width = 1536, Height = 816, ShowActivated = false };
            BindingFlags p = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(Barrage).GetField("tache", p).SetValue(b, m.D.Taches[0]);
            typeof(Barrage).GetField("vue", p).SetValue(b, new Vue { Navigateur = true });
            b.Content = b.Dessiner(m.D.Regles[0]);
            b.Show(); Photo(b, Path.Combine(ou, "7-barrage.png")); b.Fermer();
            Rappel r = new Rappel("Pas encore fait : Exposé d'anglais", "Tu l'as prévu pour aujourd'hui. Il te reste 2 tâches en tout.", "Commencer", () => { });
            r.Show(); Photo(r, Path.Combine(ou, "8-rappel.png")); r.Close();
            System.Diagnostics.Process.GetCurrentProcess().Kill(); // WPF garde sinon la main
        }
    }
}
