using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;

namespace Dabord
{
    partial class Fenetre : Window
    {
        static readonly string[,] Pages = { { "Aujourd'hui", "\uE80F" }, { "Progrès", "\uE9D9" }, { "Programme", "\uE787" }, { "Cours", "\uE7BE" }, { "Écran", "\uE9D2" }, { "Classe", "\uE716" }, { "Réglages", "\uE713" }, { "Crise", "\uE7BA" } };
        const int PageReglagesN = 6, PageCrise = 7;

        /// <summary>Ce que chaque profil voit : l'élève n'a jamais la page Classe, la console de crise est à l'administrateur.</summary>
        internal static string ProfilEssai = ""; // pour les photos d'écran automatiques seulement

        bool Visible(int n)
        {
            if (m.D.Reglages.Profil == "" && ProfilEssai != "") m.D.Reglages.Profil = ProfilEssai;
            string pr = m.D.Reglages.Profil;
            if (pr == "eleve") return n <= 4 || n == PageReglagesN;
            if (pr == "professeur") return n == PageClasse || n == PageReglagesN;
            if (pr == "admin") return n == PageClasse || n == PageCrise || n == PageReglagesN;
            return false;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int quoi, ref int valeur, int taille);

        readonly Moteur m;
        ScrollViewer vue;
        List<RadioButton> menu;
        Border etat;
        TextBlock etatTexte, etatIcone;
        Button maj;
        int page;
        TextBlock chrono;
        Anneau anneau;
        double partJour;
        string avis = "";
        bool lecture, reprendreSaisie;
        Grid voile;
        TextBlock voileTitre, voileTexte;
        System.Windows.Threading.DispatcherTimer sortie;

        // Saisie en cours d'une tâche, gardée d'un rafraîchissement à l'autre.
        string saisie = "";
        DateTime pourDate = DateTime.Today;
        int duree = 30;

        public Fenetre(Moteur moteur)
        {
            m = moteur;
            Title = Edition.Titre;
            Width = 1220; Height = 820; MinWidth = 980; MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = Ui.Texte;
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 44, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            SourceInitialized += (s, e) => Bords();
            StateChanged += (s, e) => { if (Content is FrameworkElement) ((FrameworkElement)Content).Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0); };
            AllowDrop = true;
            PreviewDragEnter += Survoler;
            PreviewDragOver += Survoler;
            PreviewDragLeave += (s, e) => sortie.Start();
            PreviewDrop += Deposer;
            // En passant d'un élément à l'autre, Windows signale une sortie : on attend un instant avant d'y croire.
            sortie = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            sortie.Tick += (s, e) => { sortie.Stop(); voile.Visibility = Visibility.Collapsed; };
            m.Change += Dessiner;
            m.Seconde += Battre;
            m.Fini += Feter;
            m.Maj.Change += () => { AfficherMaj(); if (page == 6) Dessiner(); };
            Habiller();
        }

        void Bords()
        {
            IntPtr h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero) return;
            int sombre = Ui.Sombre ? 1 : 0, rond = 2;
            DwmSetWindowAttribute(h, 20, ref sombre, 4);
            DwmSetWindowAttribute(h, 33, ref rond, 4);
        }

        /// <summary>Applique le thème et reconstruit le cadre.</summary>
        public void Habiller()
        {
            Ui.Choisir(m.D.Reglages);
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(Ui.Styles);
            Background = Ui.Fond;
            Bords();

            if (!Visible(page)) page = m.D.Reglages.Profil == "eleve" ? 0 : PageClasse;
            menu = new List<RadioButton>();
            StackPanel liens = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < Pages.GetLength(0); i++)
            {
                int n = i;
                RadioButton r = new RadioButton { Content = Pages[i, 0], Tag = Pages[i, 1], GroupName = "menu", IsChecked = i == page, Style = (Style)Ui.Styles["Menu"] };
                r.Checked += (s, e) => Aller(n);
                r.Visibility = Visible(i) ? Visibility.Visible : Visibility.Collapsed;
                menu.Add(r);
                liens.Children.Add(r);
            }
            Button mode = Ui.Icone(Ui.Sombre ? "\uE706" : "\uE708", Ui.Sombre ? "Passer en clair" : "Passer en sombre", () => { m.D.Reglages.Theme = Ui.Sombre ? "clair" : "sombre"; m.Enregistrer(); Habiller(); });
            mode.HorizontalAlignment = HorizontalAlignment.Center;
            mode.VerticalAlignment = VerticalAlignment.Bottom;
            Border rail = Ui.Panneau(Ui.Dessus(liens, mode), 12).Marge(16, 0, 0, 16);
            rail.Width = 100;

            vue = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };

            // Barre du haut : le nom, l'état du blocage, les boutons de la fenêtre.
            etatTexte = Ui.T("", 13, null, true);
            etatIcone = Ui.Glyphe("", 13, Ui.Encre).Marge(0, 0, 8, 0);
            etat = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(13, 5, 14, 5), Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ui.Rang(etatIcone, etatTexte) };
            maj = Ui.Bouton("", m.Maj.Installer, "Fort").Marge(10, 0, 0, 0);
            maj.FontSize = 13; maj.Padding = new Thickness(14, 5, 14, 6);
            WindowChrome.SetIsHitTestVisibleInChrome(maj, true);
            AfficherMaj();
            StackPanel cadre = Ui.Rang(Ui.Icone("\uE921", "Réduire", () => WindowState = WindowState.Minimized, "Cadre"),
                Ui.Icone("\uE922", "Agrandir", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized, "Cadre"), Ui.Icone("\uE8BB", "Fermer", Close, "Cadre"));
            cadre.VerticalAlignment = VerticalAlignment.Top;
            foreach (UIElement b in cadre.Children) WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            Grid haut = Ui.Colonnes(new double[] { 0, 1, 0 }, Ui.Rang(Ui.Titre("dabord", 22, Ui.Accent).Marge(30, 0, 0, 2), etat, maj), new Border(), cadre);
            haut.Height = 56;

            Grid corps = Ui.Colonnes(new double[] { 0, 1 }, rail, vue);
            DockPanel dessous = new DockPanel { Background = Ui.Fond };
            DockPanel.SetDock(haut, Dock.Top);
            dessous.Children.Add(haut); dessous.Children.Add(corps);
            Grid tout = Ui.Dessus(dessous, voile = Voile());
            tout.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
            Content = tout;
            Dessiner();
        }

        void AfficherMaj()
        {
            maj.Visibility = m.Maj.Disponible == "" ? Visibility.Collapsed : Visibility.Visible;
            maj.Content = m.Maj.Occupe ? "Mise à jour…" : "Installer Dabord " + m.Maj.Disponible;
            maj.IsEnabled = !m.Maj.Occupe;
        }

        // ---------- Glisser-déposer

        /// <summary>Le panneau qui s'affiche tant qu'un fichier est tenu au-dessus de la fenêtre.</summary>
        Grid Voile()
        {
            TextBlock g = Ui.Glyphe("\uE896", 54, Ui.Accent);
            voileTitre = Ui.Titre("", 34);
            voileTexte = Ui.T("", 16, Ui.Gris);
            g.HorizontalAlignment = voileTitre.HorizontalAlignment = voileTexte.HorizontalAlignment = HorizontalAlignment.Center;
            StackPanel p = Ui.Pile(g, voileTitre.Marge(0, 18, 0, 6), voileTexte);
            p.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Shapes.Rectangle cadre = new System.Windows.Shapes.Rectangle { RadiusX = 26, RadiusY = 26, Stroke = Ui.Accent, StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 4, 3 }, StrokeDashCap = PenLineCap.Round, Margin = new Thickness(28) };
            return new Grid { Visibility = Visibility.Collapsed, IsHitTestVisible = false, Children = { new Border { Background = Ui.Fond, Opacity = 0.94 }, cadre, p } };
        }

        /// <summary>Le premier fichier lisible parmi ceux qui sont tenus, ou null.</summary>
        static string Lisible(IDataObject d)
        {
            string[] l = d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null;
            return l == null ? null : l.FirstOrDefault(f => Bureau.Connait(f) || System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetExtension(f), @"^\.(pdf|png|jpe?g|bmp|webp)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        }

        /// <summary>Un fichier de résultats de contrôle parmi ceux qui sont tenus, ou null.</summary>
        static string Resultats(IDataObject d)
        {
            string[] l = d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null;
            return l == null ? null : l.FirstOrDefault(f => f.EndsWith(".relais.json", StringComparison.OrdinalIgnoreCase));
        }

        void Survoler(object o, DragEventArgs e)
        {
            // Un texte glissé dans un champ garde son comportement normal.
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            sortie.Stop();
            if (Resultats(e.Data) != null)
            {
                voileTitre.Text = "Lâche tes résultats de contrôle ici";
                voileTexte.Text = "Ton plan de rattrapage sera ajouté à ton programme.";
                voile.Visibility = Visibility.Visible;
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
                return;
            }
            bool ok = !lecture && Lisible(e.Data) != null;
            voileTitre.Text = ok ? "Lâche ton emploi du temps ici" : lecture ? "Une lecture est déjà en cours" : "Ce fichier ne peut pas être lu";
            voileTexte.Text = ok ? "Je cherche tes cours dedans." : lecture ? "Attends qu'elle se termine." : "Il faut un fichier Excel, Word, PDF ou une image.";
            voile.Visibility = Visibility.Visible;
            e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        void Deposer(object o, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            sortie.Stop();
            voile.Visibility = Visibility.Collapsed;
            e.Handled = true;
            string paquet = Resultats(e.Data);
            if (paquet != null) { Dispatcher.BeginInvoke(new Action(() => { Activate(); ImporterPaquet(paquet); })); return; }
            string f = Lisible(e.Data);
            if (f == null || lecture) return;
            // On rend la main tout de suite, sinon l'Explorateur reste figé pendant la lecture.
            Dispatcher.BeginInvoke(new Action(async () => { Activate(); Aller(3); await LireFichier(f); }));
        }

        public void Aller(int n)
        {
            bool change = page != n;
            if (change) avis = "";
            page = n;
            if (menu[n].IsChecked != true) { menu[n].IsChecked = true; return; }
            Dessiner();
            if (change) { vue.ScrollToTop(); Ui.Entrer((FrameworkElement)vue.Content); }
        }

        void Battre()
        {
            if (chrono != null && m.EnCours != null)
            {
                chrono.Text = (m.SecondesSeance / 60).ToString("00") + ":" + (m.SecondesSeance % 60).ToString("00");
                if (anneau != null) anneau.Part = m.SecondesSeance / (double)m.DureeSeance;
            }
            int reste = m.D.AFaire(DateTime.Now).Count;
            bool bloque = m.D.Reglages.Blocage && (m.Concentre || DateTime.Now >= m.LibreJusqua && reste > 0);
            string s = !m.D.Reglages.Blocage ? "Blocage coupé" : DateTime.Now < m.LibreJusqua ? "En pause jusqu'à " + m.LibreJusqua.ToString("H'h'mm") : bloque ? "Réseaux et jeux bloqués" : "Rien de bloqué";
            if (etatTexte.Text == s) return;
            etatTexte.Text = s;
            etatIcone.Text = bloque ? "\uE72E" : "\uE785";
            etat.Background = bloque ? Ui.Bleu : Ui.Creux;
            etatTexte.Foreground = etatIcone.Foreground = bloque ? Ui.Blanc : Ui.Encre;
        }

        void Dessiner()
        {
            chrono = null; anneau = null;
            Ui.Colorer(m.D.Cours.OrderBy(c => c.Nom, StringComparer.CurrentCultureIgnoreCase).Select(c => c.Nom), m.D.Reglages.Matieres);
            StackPanel p = m.D.Reglages.Profil == "" ? ChoixProfil() : page == PageCrise ? PageDeCrise() : page == 0 ? Aujourdhui() : page == 1 ? MesProgres() : page == 2 ? MonProgramme() : page == 3 ? MesCours() : page == 4 ? TempsEcran() : page == PageClasse ? MaClasse() : PageReglages();
            p.Margin = new Thickness(26, 6, 26, 30);
            p.MaxWidth = 1240;
            vue.Content = p;
            Battre();
        }

        static string Majuscule(string s) { return char.ToUpper(s[0]) + s.Substring(1); }
        static TextBlock Sous(string t) { return Ui.Titre(t, 19).Marge(0, 0, 0, 14); }
        static StackPanel Entete(string titre, string sous) { return Ui.Pile(Ui.Titre(titre, 36), Ui.T(sous, 15, Ui.Gris).Marge(0, 4, 0, 20)); }

        // ---------- Aujourd'hui

        StackPanel Aujourdhui()
        {
            DateTime n = DateTime.Now;
            List<Tache> faire = m.D.AFaire(n), suite = m.D.Taches.Where(t => !t.Finie && t.Date > n.Date).OrderBy(t => t.Date).ToList();
            List<Tache> finies = m.D.Taches.Where(t => t.Finie && t.FinieLe == Temps.Cle(n)).ToList();

            StackPanel p = new StackPanel();
            p.Children.Add(Ui.Colonnes(new double[] { 2, 1 }, Vedette(faire, finies.Count > 0), Avancement(faire.Count, finies.Count).Marge(16, 0, 0, 0)));
            UIElement decroche = CarteDecrochage(n);
            if (decroche != null) p.Children.Add(decroche);
            p.Children.Add(CarteFlamme(n));
            UIElement relais = CarteRelais(n);
            if (relais != null) p.Children.Add(relais);
            p.Children.Add(Journee().Marge(0, 16, 0, 0));
            p.Children.Add(Ui.Panneau(Ajouter()).Marge(0, 16, 0, 0));

            StackPanel liste = new StackPanel();
            Action<string, List<Tache>> groupe = (titre, l) =>
            {
                if (l.Count == 0) return;
                liste.Children.Add(Sous(titre).Marge(0, liste.Children.Count > 0 ? 22 : 0, 0, 8));
                foreach (Tache t in l) liste.Children.Add(LigneTache(t));
            };
            groupe("À faire aujourd'hui", faire); groupe("Ensuite", suite); groupe("Fini aujourd'hui", finies);
            if (liste.Children.Count > 0) p.Children.Add(Ui.Panneau(liste).Marge(0, 16, 0, 0));
            return p;
        }

        /// <summary>Le grand panneau : ce qu'il faut faire maintenant, ou le minuteur s'il tourne.</summary>
        UIElement Vedette(List<Tache> faire, bool dejaFini)
        {
            DateTime n = DateTime.Now;
            Brush doux = Ui.Doux;
            UIElement dedans;
            if (m.EnCours != null)
            {
                chrono = Ui.Titre("", 40, Ui.Blanc);
                chrono.HorizontalAlignment = HorizontalAlignment.Center;
                anneau = new Anneau(168, 1) { Piste = Ui.B("#33FFFFFF"), Effect = Ui.Lueur(Ui.Jaune, 22) };
                StackPanel texte = Ui.Pile(Ui.T(m.SeanceArretee ? "En pause" : "Tu travailles sur", 15, doux), Ui.Titre(m.EnCours.Titre, 30, Ui.Blanc).Marge(0, 4, 0, 18),
                    Ui.Suite(Ui.Bouton(m.SeanceArretee ? "Reprendre" : "Suspendre", m.Suspendre, "Fort").Marge(0, 0, 8, 8), Ui.Bouton("Voir le minuteur", m.Revenir, "Verre").Marge(0, 0, 8, 8), Ui.Bouton("Arrêter", m.Arreter, "Verre").Marge(0, 0, 0, 8)));
                texte.VerticalAlignment = VerticalAlignment.Center;
                dedans = Ui.Colonnes(new double[] { 1, 0 }, texte.Marge(0, 0, 20, 0), Ui.Dessus(anneau, chrono));
            }
            else if (faire.Count > 0)
            {
                Tache t = faire[0];
                Button b = Ui.Bouton("Me concentrer", () => m.Preparer(t), "Fort");
                b.FontSize = 16; b.Padding = new Thickness(26, 13, 26, 13);
                dedans = Ui.Pile(Ui.T(Majuscule(n.ToString("dddd d MMMM", Temps.Fr)) + ". D'abord :", 15, doux), Ui.Titre(t.Titre, 38, Ui.Blanc).Marge(0, 6, 0, 8),
                    Ui.T(Majuscule(Temps.Quand(t.Date, n)) + ", encore " + Temps.Duree(t.Reste) + " de travail", 15, t.Date < n.Date ? Ui.Jaune : doux).Marge(0, 0, 0, 4),
                    Ui.T(Motivation.Recompense(m.D, n), 15, Ui.Jaune, true).Marge(0, 0, 0, 20), b);
            }
            else dedans = Ui.Pile(Ui.T(Majuscule(n.ToString("dddd d MMMM", Temps.Fr)), 15, doux), Ui.Titre(dejaFini ? "Tout est fait. Profite." : "Qu'est-ce que tu dois finir ?", 38, Ui.Blanc).Marge(0, 6, 0, 8),
                Ui.T(dejaFini ? "Plus rien n'est bloqué pour aujourd'hui." : "Écris ta première tâche juste en dessous. Tant qu'elle n'est pas finie, les réseaux et les jeux restent bloqués.", 15, doux));
            Border e = Ui.Electrique(dedans);
            e.MinHeight = 224;
            ((FrameworkElement)dedans).VerticalAlignment = VerticalAlignment.Center;
            return e;
        }

        Border Avancement(int reste, int finies)
        {
            double part = reste + finies == 0 ? 0 : finies / (double)(reste + finies);
            Anneau a = new Anneau(124, part) { Epaisseur = 13, HorizontalAlignment = HorizontalAlignment.Center };
            if (Ui.Sombre && part > 0) a.Effect = Ui.Lueur(Ui.Jaune, 18);
            if (Ui.Anime && part != partJour) a.BeginAnimation(Anneau.PartProperty, new DoubleAnimation(partJour, part, TimeSpan.FromMilliseconds(600)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            partJour = part;
            TextBlock centre = Ui.Titre(finies + "/" + (reste + finies), 30);
            centre.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock l1 = Ui.T("tâches finies", 14, Ui.Gris), l2 = Ui.T(Temps.Duree(Perdu(DateTime.Now)) + " de réseaux et de jeux", 14, null, true);
            l1.TextAlignment = l2.TextAlignment = TextAlignment.Center;
            StackPanel p = Ui.Pile(Ui.Dessus(a, centre), l1.Marge(0, 10, 0, 2), l2);
            p.VerticalAlignment = VerticalAlignment.Center;
            return Ui.Panneau(p, 18);
        }

        /// <summary>La journée sur une seule ligne, avec l'heure qu'il est.</summary>
        Border Journee()
        {
            DateTime n = DateTime.Now;
            int k0 = n.Hour * 60 + n.Minute;
            List<Creneau> jour = m.Programme.Creneaux.Where(c => c.Jour == n.Date).ToList();
            int de = Math.Min(m.D.Reglages.DebutJour, jour.Select(c => c.Debut).DefaultIfEmpty(1440).Min()) / 60, a = (Math.Max(m.D.Reglages.FinJour, jour.Select(c => c.Fin).DefaultIfEmpty(0).Max()) + 59) / 60;
            Creneau ensuite = jour.FirstOrDefault(c => c.Debut > k0), la = jour.FirstOrDefault(c => c.Contient(n));
            string phrase = la != null ? "Maintenant : " + la.Nom + ", jusqu'à " + Temps.Heure(la.Fin) : ensuite != null ? "Ensuite : " + ensuite.Nom + " à " + Temps.Heure(ensuite.Debut) + (ensuite.Salle == "" ? "" : ", " + ensuite.Salle) : jour.Count > 0 ? "Plus rien de prévu aujourd'hui." : "Ajoute une tâche ou tes cours, ta journée s'affichera ici.";

            Canvas k = new Canvas { Height = 92 };
            k.SizeChanged += (s, e) =>
            {
                if (!e.WidthChanged) return;
                k.Children.Clear();
                double l = k.ActualWidth, parMin = l / ((a - de) * 60.0);
                k.Children.Add(Poser(new Border { Width = l, Height = 58, CornerRadius = new CornerRadius(14), Background = Ui.Creux }, 0, 0));
                for (int h = de; h <= a; h += l / (a - de) < 46 ? 2 : 1)
                {
                    TextBlock t = Ui.T(h + "h", 12, Ui.Gris);
                    t.Measure(new Size(100, 30));
                    k.Children.Add(Poser(t, Math.Max(0, Math.Min(l - t.DesiredSize.Width, (h - de) * 60 * parMin - t.DesiredSize.Width / 2)), 68));
                }
                if (k0 >= de * 60 && k0 <= a * 60) k.Children.Add(Poser(new Border { Width = 3, Height = 66, CornerRadius = new CornerRadius(1.5), Background = Ui.Accent, Effect = Ui.Lueur((SolidColorBrush)Ui.Accent, 14), IsHitTestVisible = false }, (k0 - de * 60) * parMin - 1.5, -4));
                foreach (Creneau c in jour) k.Children.Add(Poser(Bloc(c, Math.Max(6, (c.Fin - c.Debut) * parMin - 3), 46, c.Fin <= k0 ? 0.6 : 1), (c.Debut - de * 60) * parMin + 1.5, 6));
            };
            return Ui.Panneau(Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Sous("Ta journée").Marge(0, 0, 20, 14), Ui.T(phrase, 14, Ui.Gris).Marge(0, 0, 0, 14)), k));
        }

        static Border Bloc(Creneau c, double l, double h, double opacite)
        {
            TextBlock t = Ui.T(c.Nom, 12.5, Ui.Sur(c.Type), true);
            StackPanel deux = null;
            if (c.Type == Creneau.Classe && c.Detail != "" && h >= 60 && l > 80) { TextBlock d = Ui.T(c.Detail, 12, Ui.Blanc); d.VerticalAlignment = VerticalAlignment.Top; deux = Ui.Pile(t, d); }
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = h < 60 && h > 30 && l > 0 ? VerticalAlignment.Center : VerticalAlignment.Top;
            if (h < 36 || l < 90) t.TextWrapping = TextWrapping.NoWrap;
            return new Border
            {
                Background = c.Type == Creneau.Classe ? Ui.Matiere(c.Nom) : Ui.Couleur(c.Type), CornerRadius = new CornerRadius(Math.Min(10, l / 3)), Width = l, Height = h, Opacity = opacite, Child = l <= 44 ? null : deux != null ? (UIElement)deux : t,
                Padding = new Thickness(9, h < 24 ? 1 : 4, 6, h < 24 ? 0 : 3), ClipToBounds = true, ToolTip = c.Nom + "\n" + Temps.Heure(c.Debut) + " à " + Temps.Heure(c.Fin) + (c.Detail == "" ? "" : "\n" + c.Detail)
            };
        }

        static UIElement Poser(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); return e; }

        StackPanel Ajouter()
        {
            TextBox champ = Ui.Champ("Ajoute une chose à finir", saisie);
            champ.FontSize = 17;
            champ.TextChanged += (s, e) => saisie = champ.Text;
            Action ajouter = () =>
            {
                if (saisie.Trim() == "") { champ.Focus(); return; }
                m.D.Taches.Add(new Tache { Titre = saisie.Trim(), Pour = Temps.Cle(pourDate), Minutes = duree });
                saisie = "";
                reprendreSaisie = true;
                m.Noter();
            };
            champ.KeyDown += (s, e) => { if (e.Key == Key.Enter) ajouter(); };
            if (reprendreSaisie) { reprendreSaisie = false; champ.Loaded += (s, e) => champ.Focus(); }

            if (pourDate < DateTime.Today) pourDate = DateTime.Today;
            WrapPanel dates = new WrapPanel();
            bool loin = pourDate > DateTime.Today.AddDays(6);
            RadioButton autre = null;
            for (int i = 0; i < 7; i++)
            {
                DateTime j = DateTime.Today.AddDays(i);
                dates.Children.Add(Ui.Puce(i == 0 ? "Aujourd'hui" : i == 1 ? "Demain" : Majuscule(j.ToString("ddd", Temps.Fr).TrimEnd('.')), "date", pourDate == j, () => { pourDate = j; autre.Content = "Plus tard"; }));
            }
            autre = Ui.Puce(loin ? pourDate.ToString("d MMMM", Temps.Fr) : "Plus tard", "date", loin, () => { });
            Popup calendrier = null;
            calendrier = Ui.Flottant(autre, Ui.Calendrier(loin ? pourDate : DateTime.Today.AddDays(7), d => { pourDate = d; autre.Content = d.ToString("d MMMM", Temps.Fr); calendrier.IsOpen = false; }));
            autre.Click += (s, e) => { if (pourDate <= DateTime.Today.AddDays(6)) pourDate = DateTime.Today.AddDays(7); autre.Content = pourDate.ToString("d MMMM", Temps.Fr); calendrier.IsOpen = true; };
            dates.Children.Add(autre);

            WrapPanel durees = new WrapPanel();
            foreach (int x in new[] { 15, 30, 45, 60, 120, 180 }) { int k = x; durees.Children.Add(Ui.Puce(Temps.Duree(k), "duree", duree == k, () => duree = k)); }
            return Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, champ, Ui.Bouton("Ajouter", ajouter, "Fort").Marge(10, 0, 0, 0)),
                Ui.Colonnes(new double[] { 0, 1 }, Etiquette("Pour"), dates).Marge(0, 14, 0, 0), Ui.Colonnes(new double[] { 0, 1 }, Etiquette("Durée"), durees).Marge(0, 2, 0, -6));
        }

        static TextBlock Etiquette(string t) { TextBlock e = Ui.T(t, 14, Ui.Gris).Marge(2, 8, 0, 0).Haut(); e.Width = 56; return e; }

        UIElement LigneTache(Tache t)
        {
            DateTime n = DateTime.Now;
            bool retard = !t.Finie && t.Date < n.Date;
            TextBlock titre = Ui.T(t.Titre, 16, t.Finie ? Ui.Gris : Ui.Encre, !t.Finie);
            if (t.Finie) titre.TextDecorations = TextDecorations.Strikethrough;
            string detail = t.Finie ? t.Bilan : Majuscule(Temps.Quand(t.Date, n)) + ", " + (t.Faites > 0 ? "encore " + Temps.Duree(t.Reste) : Temps.Duree(t.Minutes));
            StackPanel texte = Ui.Pile(titre);
            if (detail != "") texte.Children.Add(Ui.T(detail, 13.5, retard ? Ui.Alerte : Ui.Gris));

            CheckBox c = new CheckBox { IsChecked = t.Finie, Content = texte };
            AutomationProperties.SetName(c, t.Titre);
            c.Checked += (s, e) => m.Terminer(t, "");
            c.Unchecked += (s, e) => { t.Finie = false; t.FinieLe = ""; m.Noter(); };
            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal };
            actions.Children.Add(Ui.Icone("\uE74D", "Supprimer", () =>
            {
                if (!t.Finie && Question.Poser(this, "Supprimer cette tâche ?", "« " + t.Titre + " » n'est pas finie.", "Garder", "Supprimer") != 1) return;
                if (m.EnCours == t) m.Arreter();
                m.D.Taches.Remove(t);
                m.Noter();
            }));
            if (!t.Finie && m.EnCours != t) actions.Children.Add(Ui.Icone("\uE768", "Commencer", () => m.Preparer(t), "IconeForte").Marge(6, 0, 0, 0));
            return Ui.Colonnes(new double[] { 1, 0 }, c, actions).Marge(0, 7, 0, 7);
        }

        // ---------- Programme

        StackPanel MonProgramme()
        {
            StackPanel p = Entete("Ton programme", "Tes cours, tes tâches et ce que tu aimes sur 7 jours. Il se refait tout seul.");
            foreach (string a in m.Programme.Alertes) p.Children.Add(Message(a, true));
            WrapPanel legende = Ui.Suite(Legende("Étude", Ui.Jaune), Legende("Passion", Ui.Ciel)).Marge(0, 0, 0, 12);
            foreach (string nom in m.Programme.Creneaux.Where(c => c.Type == Creneau.Classe).Select(c => c.Nom).Distinct()) legende.Children.Add(Legende(nom, Ui.Matiere(nom)));
            p.Children.Add(Ui.Panneau(Ui.Pile(legende, Semaine()), 20));

            StackPanel envies = Ui.Pile(Sous("Ce que tu aimes"));
            foreach (Interet i in m.D.Interets.ToList())
            {
                Interet x = i;
                TextBlock d = Ui.T(Temps.Duree(x.MinutesParSemaine) + " par semaine", 15); d.Width = 150; d.TextAlignment = TextAlignment.Center;
                envies.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, Ui.T(x.Nom, 16, null, true), Ui.Rang(
                    Ui.Icone("\uE738", "Moins de " + x.Nom, () => { x.MinutesParSemaine = Math.Max(30, x.MinutesParSemaine - 30); m.Noter(); }), d,
                    Ui.Icone("\uE710", "Plus de " + x.Nom, () => { x.MinutesParSemaine = Math.Min(1200, x.MinutesParSemaine + 30); m.Noter(); }),
                    Ui.Icone("\uE74D", "Retirer " + x.Nom, () => { m.D.Interets.Remove(x); m.Noter(); }).Marge(14, 0, 0, 0))).Marge(0, 3, 0, 3));
            }
            TextBox envie = Ui.Champ("Dessin, foot, montage vidéo...", "", 320);
            Action ajouter = () =>
            {
                string nom = envie.Text.Trim();
                if (nom == "" || m.D.Interets.Any(i => i.Nom.Equals(nom, StringComparison.CurrentCultureIgnoreCase))) return;
                m.D.Interets.Add(new Interet { Nom = nom });
                m.Noter();
            };
            envie.KeyDown += (s, e) => { if (e.Key == Key.Enter) ajouter(); };
            envies.Children.Add(Ui.Rang(envie, Ui.Bouton("Ajouter", ajouter).Marge(10, 0, 0, 0)).Marge(0, 10, 0, 0));
            p.Children.Add(Ui.Panneau(envies).Marge(0, 16, 0, 0));
            return p;
        }

        static UIElement Message(string texte, bool alerte)
        {
            return Ui.Panneau(Ui.Colonnes(new double[] { 0, 1 }, Ui.Glyphe(alerte ? "\uE7BA" : "\uE946", 18, alerte ? Ui.Alerte : Ui.Accent).Marge(0, 0, 14, 0), Ui.T(texte, 14.5)), 16).Marge(0, 0, 0, 12);
        }

        static UIElement Legende(string t, Brush b) { return Ui.Rang(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = b }, Ui.T(t, 13.5, Ui.Gris).Marge(8, 0, 22, 0)); }

        UIElement Semaine()
        {
            const double parHeure = 46, haut = 40, gauche = 42;
            int de = Math.Min(m.D.Reglages.DebutJour, m.Programme.Creneaux.Select(c => c.Debut).DefaultIfEmpty(1440).Min()) / 60;
            int a = (Math.Max(m.D.Reglages.FinJour, m.Programme.Creneaux.Select(c => c.Fin).DefaultIfEmpty(0).Max()) + 59) / 60;
            Canvas k = new Canvas { Height = haut + (a - de) * parHeure + 10 };
            k.SizeChanged += (s, e) =>
            {
                if (!e.WidthChanged) return;
                k.Children.Clear();
                double l = (k.ActualWidth - gauche) / 7;
                int n = DateTime.Now.Hour * 60 + DateTime.Now.Minute;
                k.Children.Add(Poser(new Border { Width = l, Height = k.Height, CornerRadius = new CornerRadius(14), Background = Ui.Creux, Opacity = 0.6 }, gauche, 0));
                for (int h = de; h <= a; h++)
                {
                    double y = haut + (h - de) * parHeure;
                    k.Children.Add(Poser(new Border { Height = 1, Width = k.ActualWidth - gauche, Background = Ui.Trait, Opacity = 0.5 }, gauche, y));
                    k.Children.Add(Poser(Ui.T(h + "h", 12, Ui.Gris), 4, y - 8));
                }
                for (int i = 0; i < 7; i++)
                {
                    DateTime j = DateTime.Today.AddDays(i);
                    k.Children.Add(Poser(Ui.T(i == 0 ? "Aujourd'hui" : Majuscule(j.ToString("ddd d", Temps.Fr).Replace(".", "")), 14, i == 0 ? Ui.Accent : Ui.Encre, true), gauche + i * l + 10, 9));
                }
                if (n >= de * 60 && n <= a * 60) k.Children.Add(Poser(new Border { Width = l, Height = 3, CornerRadius = new CornerRadius(1.5), Background = Ui.Accent, Effect = Ui.Lueur(Ui.Accent, 12), IsHitTestVisible = false }, gauche, haut + (n / 60.0 - de) * parHeure - 1));
                foreach (Creneau c in m.Programme.Creneaux)
                {
                    int i = (c.Jour - DateTime.Today).Days;
                    if (i < 0 || i > 6) continue;
                    k.Children.Add(Poser(Bloc(c, Math.Max(10, l - 8), Math.Max(19, (c.Fin - c.Debut) / 60.0 * parHeure - 3), i == 0 && c.Fin <= n ? 0.6 : 1), gauche + i * l + 4, haut + (c.Debut / 60.0 - de) * parHeure + 1.5));
                }
                if (n >= de * 60 && n <= a * 60) k.Children.Add(Poser(new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(5.5), Background = Ui.Accent, Effect = Ui.Lueur(Ui.Accent, 12), IsHitTestVisible = false }, gauche - 5.5, haut + (n / 60.0 - de) * parHeure - 5));
            };
            return k;
        }

        // ---------- Cours

        StackPanel MesCours()
        {
            Button importer = Ui.Bouton(lecture ? "Lecture en cours..." : "Importer mon emploi du temps", Importer, "Fort");
            importer.IsEnabled = !lecture;
            StackPanel p = Entete("Tes cours", m.D.Cours.Count > 0 ? "Nouvel emploi du temps ? Glisse le fichier ici." : "Excel, Word, PDF ou photo bien droite. S'il y a plusieurs groupes, tu choisis le tien. Rien n'est envoyé sur internet.");
            p.Children.Add(Ui.Suite(importer.Marge(0, 0, 10, 0), Ui.Bouton("Ajouter un cours", () => Fiche(null))).Marge(0, 0, 0, 18));
            if (avis != "") p.Children.Add(Message(avis, false));
            if (m.D.Cours.Count == 0)
            {
                TextBlock fleche = Ui.Glyphe("\uE896", 40, Ui.Accent), t1 = Ui.Titre("Glisse ton emploi du temps ici", 24), t2 = Ui.T("Excel, Word, PDF ou image", 15, Ui.Gris);
                fleche.HorizontalAlignment = t1.HorizontalAlignment = t2.HorizontalAlignment = HorizontalAlignment.Center;
                StackPanel zone = Ui.Pile(fleche, t1.Marge(0, 14, 0, 4), t2);
                zone.VerticalAlignment = VerticalAlignment.Center;
                Grid depot = Ui.Dessus(new System.Windows.Shapes.Rectangle { RadiusX = 22, RadiusY = 22, Fill = Ui.Carte, Stroke = Ui.Trait, StrokeThickness = 2.5, StrokeDashArray = new DoubleCollection { 4, 3 } }, zone);
                depot.Height = 300;
                p.Children.Add(depot);
                return p;
            }

            List<Cours> dates = m.D.Cours.Where(c => !string.IsNullOrEmpty(c.Date)).OrderBy(c => c.Date).ToList();
            if (dates.Count > 0)
            {
                DateTime de = Temps.Jour(dates[0].Date), a = Temps.Jour(dates[dates.Count - 1].Date);
                bool fini = dates.All(c => c.Passe(DateTime.Now));
                TextBlock quoi = Ui.T(fini ? "Cette semaine est terminée. Glisse ici le nouvel emploi du temps." : "Semaine du " + de.AddDays(1 - Temps.Numero(de)).ToString("d MMMM", Temps.Fr) + ". Ton école donne les dates : pense à importer le fichier de la semaine suivante.", 14.5);
                p.Children.Add(Ui.Panneau(Ui.Colonnes(new double[] { 0, 1, 0 }, Ui.Glyphe("\uE787", 18, fini ? Ui.Alerte : Ui.Accent).Marge(0, 0, 14, 0), quoi,
                    Ui.Bouton("C'est pareil chaque semaine", () => { foreach (Cours c in m.D.Cours) c.Date = ""; m.Noter(); }, "Lien")), 12).Marge(0, 0, 0, 12));
            }

            // Une ligne par cours, toujours dans le même ordre : quand, quoi, avec qui, où.
            StackPanel tableau = new StackPanel();
            Func<string, TextBlock> tete = t => Ui.T(t, 14, Ui.Gris, true).Marge(4, 0, 0, 8);
            tableau.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Largeur(tete("Jour"), 138), LigneCours(tete("Heure"), tete("Matière"), tete("Professeur"), tete("Salle"))));
            int dernier = Math.Max(5, m.D.Cours.Max(c => c.Jour));
            for (int j = 1; j <= dernier; j++)
            {
                List<Cours> duJour = m.D.Cours.Where(c => c.Jour == j).OrderBy(c => c.Date).ThenBy(c => c.Debut).ToList();
                DateTime date = duJour.Count > 0 && !string.IsNullOrEmpty(duJour[0].Date) ? Temps.Jour(duJour[0].Date) : DateTime.MinValue;
                bool ici = date == DateTime.MinValue ? j == Temps.Numero(DateTime.Now) : date == DateTime.Today;
                StackPanel nom = Ui.Pile(Ui.Titre(Majuscule(Temps.Jours[j]), 19, ici ? Ui.Accent : Ui.Encre));
                string sous = ici ? "Aujourd'hui" : date != DateTime.MinValue ? date.ToString("d MMMM", Temps.Fr) : "";
                if (sous != "") nom.Children.Add(Ui.T(sous, 13.5, Ui.Gris));
                StackPanel lignes = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                foreach (Cours c in duJour) lignes.Children.Add(CarteCours(c));
                if (duJour.Count == 0) lignes.Children.Add(Ui.T("Pas de cours", 14.5, Ui.Gris).Marge(4, 8, 0, 8));
                if (j > 1) tableau.Children.Add(new Border { Height = 1, Background = Ui.Trait, Opacity = 0.6, Margin = new Thickness(0, 5, 0, 5) });
                tableau.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Largeur(nom.Marge(4, duJour.Count == 0 ? 6 : 14, 0, 6).Haut(), 138), lignes));
            }
            p.Children.Add(Ui.Panneau(Ui.Pile(tableau, Ui.T("Clique sur un cours pour le corriger.", 13.5, Ui.Gris).Marge(4, 12, 0, 0)), 20));

            StackPanel analyse = Ui.Pile(Sous("Ce que ta semaine raconte"));
            foreach (string s in Programme.Analyser(m.D)) analyse.Children.Add(Ui.T(s).Marge(0, 0, 0, 7));
            p.Children.Add(Ui.Panneau(analyse).Marge(0, 16, 0, 0));
            return p;
        }

        static T Largeur<T>(T e, double l) where T : FrameworkElement { e.Width = l - e.Margin.Left; return e; }

        static Grid LigneCours(FrameworkElement heure, FrameworkElement matiere, FrameworkElement prof, FrameworkElement salle)
        {
            return Ui.Colonnes(new double[] { 0, 1.7, 1.1, 0.85 }, Largeur(heure, 104), matiere, prof.Marge(prof.Margin.Left + 8, 0, 0, prof.Margin.Bottom), salle.Marge(salle.Margin.Left + 8, 0, 0, salle.Margin.Bottom));
        }

        UIElement CarteCours(Cours c)
        {
            StackPanel heure = Ui.Pile(Ui.T(Temps.Heure(c.Debut), 17, null, true), Ui.T("à " + Temps.Heure(c.Fin), 14, Ui.Gris));
            heure.VerticalAlignment = VerticalAlignment.Center;

            // La matière : sa couleur à elle, le type dans un coin, les heures de l'école en petit.
            StackPanel nom = Ui.Pile(Ui.T(c.Nom, 16.5, Ui.Blanc, true));
            if (!string.IsNullOrEmpty(c.Volume)) nom.Children.Add(Ui.T(c.Volume, 13, Ui.Blanc));
            nom.VerticalAlignment = VerticalAlignment.Center;
            UIElement dedans = nom;
            if (!string.IsNullOrEmpty(c.Type))
                dedans = Ui.Colonnes(new double[] { 0, 1 }, new Border { Background = Ui.Blanc, CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 4, 9, 5), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ui.T(c.Type, 13.5, Ui.Nuit, true) }, nom);
            Border matiere = new Border { Background = Ui.Matiere(c.Nom), CornerRadius = new CornerRadius(14), Padding = new Thickness(13, 9, 13, 10), MinHeight = 58, Child = dedans };
            FrameworkElement prof = string.IsNullOrEmpty(c.Prof) ? (FrameworkElement)new Border() : Ui.Bulle("\uE77B", c.Prof, Ui.Prof, Ui.Nuit);
            FrameworkElement salle = string.IsNullOrEmpty(c.Salle) ? (FrameworkElement)new Border() : Ui.Bulle("\uE81D", Majuscule(c.Salle), Ui.Lieu, Ui.Nuit);

            Button b = new Button { Content = LigneCours(heure.Marge(4, 0, 0, 0), matiere, prof, salle), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0, 4, 0, 4), FontWeight = FontWeights.Normal };
            AutomationProperties.SetName(b, "Modifier " + c.Nom + ", " + Temps.Jours[c.Jour] + " " + Temps.Heure(c.Debut));
            b.Click += (s, e) => Fiche(c);
            return b;
        }

        /// <summary>La fiche d'un cours, pour l'ajouter ou le corriger.</summary>
        void Fiche(Cours c)
        {
            bool neuf = c == null;
            int jour = neuf ? 1 : c.Jour;
            Window w = new Window { Owner = this, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Width = 540, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = Ui.Texte, Title = "Cours" };
            w.Resources.MergedDictionaries.Add(Ui.Styles);
            TextBox nom = Ui.Champ("Matière", neuf ? "" : c.Nom), prof = Ui.Champ("Professeur", neuf ? "" : c.Prof), salle = Ui.Champ("Salle", neuf ? "" : c.Salle), debut = Ui.Champ("8h00", neuf ? "8h00" : Temps.Heure(c.Debut), 100), fin = Ui.Champ("10h00", neuf ? "10h00" : Temps.Heure(c.Fin), 100);
            WrapPanel jours = new WrapPanel();
            for (int i = 1; i <= 7; i++) { int j = i; jours.Children.Add(Ui.Puce(Majuscule(Temps.Jours[j].Substring(0, 3)), "jourcours", j == jour, () => jour = j)); }
            string type = neuf ? "" : c.Type ?? "";
            WrapPanel types = new WrapPanel();
            foreach (string x in new[] { "CM", "TD", "TP", "" }) { string t = x; types.Children.Add(Ui.Puce(t == "" ? "Autre" : t, "typecours", t == type || t == "" && type != "CM" && type != "TD" && type != "TP", () => type = t)); }
            Dictionary<string, string> choisies = m.D.Reglages.Matieres;
            string couleur = "";
            if (!neuf) choisies.TryGetValue(c.Nom, out couleur);
            WrapPanel teintes = new WrapPanel();
            Action montrer = null;
            montrer = () =>
            {
                teintes.Children.Clear();
                RadioButton auto = Ui.Puce("Auto", "couleurcours", string.IsNullOrEmpty(couleur), () => { couleur = ""; montrer(); });
                teintes.Children.Add(auto.Marge(0, 4, 8, 6));
                for (int i = 0; i < 16; i++) { string x = Palette.Nuancier[i]; teintes.Children.Add(Pastille(Ui.SurBlanc(x), x == couleur, "Couleur " + x, () => { couleur = x; montrer(); })); }
            };
            montrer();
            TextBlock erreur = Ui.T("", 14, Ui.Alerte);
            Action valider = () =>
            {
                int a = Temps.LireHeure(debut.Text), b = Temps.LireHeure(fin.Text);
                if (nom.Text.Trim() == "") { erreur.Text = "Écris le nom de la matière."; return; }
                if (a < 0 || b < 0) { erreur.Text = "Écris les heures comme 8h30."; return; }
                if (b <= a) { erreur.Text = "L'heure de fin doit être après le début."; return; }
                if (neuf) m.D.Cours.Add(c = new Cours());
                c.Nom = nom.Text.Trim(); c.Prof = prof.Text.Trim(); c.Salle = salle.Text.Trim(); c.Type = type;
                // Un cours déplacé garde sa semaine.
                if (!string.IsNullOrEmpty(c.Date)) c.Date = Temps.Cle(Temps.Jour(c.Date).AddDays(jour - c.Jour));
                c.Jour = jour; c.Debut = a; c.Fin = b;
                // La couleur va à la matière : tous ses cours la prennent.
                if (string.IsNullOrEmpty(couleur)) choisies.Remove(c.Nom); else choisies[c.Nom] = couleur;
                w.Close();
                m.Noter();
            };
            WrapPanel boutons = Ui.Suite(Ui.Bouton("Enregistrer", valider, "Fort").Marge(0, 0, 8, 0), Ui.Bouton("Annuler", w.Close).Marge(0, 0, 8, 0));
            if (!neuf) boutons.Children.Add(Ui.Bouton("Retirer ce cours", () => { w.Close(); m.D.Cours.Remove(c); m.Noter(); }, "Lien"));
            StackPanel p = Ui.Pile(Ui.Titre(neuf ? "Nouveau cours" : "Corriger le cours", 24).Marge(0, 0, 0, 18), nom.Marge(0, 0, 0, 12), types.Marge(0, 0, 0, 6), prof.Marge(0, 0, 0, 10), salle.Marge(0, 0, 0, 14), Ui.T("Couleur de la matière", 14, Ui.Gris).Marge(0, 0, 0, 6), teintes.Marge(0, 0, 0, 10), jours,
                Ui.Rang(debut, Ui.T("à", 15, Ui.Gris).Marge(10, 0, 10, 0), fin).Marge(0, 8, 0, 10), erreur.Marge(0, 0, 0, 10), boutons);
            Border carte = Ui.Panneau(p, 28).Marge(20, 20, 20, 20);
            carte.BorderBrush = Ui.Trait; carte.BorderThickness = new Thickness(1);
            w.Content = carte;
            w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); else if (e.Key == Key.Enter && e.OriginalSource is TextBox) valider(); };
            w.Loaded += (s, e) => { nom.Focus(); nom.SelectAll(); Ui.Entrer(carte); };
            w.ShowDialog();
        }

        async void Importer()
        {
            Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Title = "Ton emploi du temps", Filter = "Emploi du temps|*.xlsx;*.xls;*.xlsm;*.docx;*.doc;*.pdf;*.png;*.jpg;*.jpeg;*.bmp;*.webp|Tous les fichiers|*.*" };
            if (o.ShowDialog(this) == true) await LireFichier(o.FileName);
        }

        public async System.Threading.Tasks.Task LireFichier(string f)
        {
            lecture = true; avis = ""; Dessiner();
            List<Proposition> lus = new List<Proposition>();
            try
            {
                lus = Bureau.Connait(f) ? await System.Threading.Tasks.Task.Run(() => Lecteur.Lire(Bureau.Ouvrir(f))) : Lecteur.Lire(await System.Threading.Tasks.Task.Run(() => Ocr.Lire(f)));
                if (lus.Count == 0) avis = "Je n'ai pas reconnu de tableau avec des jours et des heures. Essaie un autre format, ou ajoute tes cours à la main.";
            }
            catch (System.IO.IOException e) { avis = "Ce fichier n'a pas pu être ouvert. S'il est ouvert ailleurs, ferme-le et réessaie. (" + e.Message.Trim().TrimEnd('.') + ")"; }
            catch (Exception e) { avis = "Ce fichier n'a pas pu être lu : " + e.GetBaseException().Message.Trim().TrimEnd('.') + "."; }
            lecture = false;
            List<Cours> trouves = lus.Count == 0 ? new List<Cours>() : lus.Count == 1 && lus[0].Choix().Count == 0 ? lus[0].Garder(new string[0]) : Choisir(lus);
            if (trouves == null) { Dessiner(); return; }
            if (trouves.Count > 0)
            {
                avis = trouves.Count + " cours importés. Vérifie les noms et les heures : la lecture peut se tromper.";
                // Une semaine passée est remplacée sans demander.
                if (m.D.Cours.Count > 0 && m.D.Cours.All(c => c.Passe(DateTime.Now))) m.D.Cours.Clear();
                if (m.D.Cours.Count > 0)
                {
                    int r = Question.Poser(this, trouves.Count + " cours trouvés", "Tu en as déjà " + m.D.Cours.Count + ". Que faire des anciens ?", "Les remplacer", "Garder les deux", "Annuler");
                    if (r != 0 && r != 1) { avis = ""; Dessiner(); return; }
                    if (r == 0) m.D.Cours.Clear();
                }
                m.D.Cours.AddRange(trouves);
            }
            m.Noter();
        }

        /// <summary>Le fichier contient plusieurs feuilles ou plusieurs groupes : l'étudiant dit lesquels sont les siens.</summary>
        List<Cours> Choisir(List<Proposition> lus)
        {
            List<string> avant = m.D.Reglages.Choix ?? new List<string>();
            Func<Proposition, string> cle = x => "F:" + x.Nom;
            Proposition p = lus.Count == 1 ? lus[0] : lus.FirstOrDefault(x => avant.Contains(cle(x)));
            Dictionary<char, string> groupes = new Dictionary<char, string>(); // "" : il ne sait pas, on garde tout
            foreach (string g in avant.Where(x => x.Length > 2 && x[0] != 'F')) groupes[Groupe.Genre(g)] = g;

            Window w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Width = 620, SizeToContent = SizeToContent.Height, FontFamily = Ui.Texte, Title = "Choisir ton groupe", WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this };
            w.Resources.MergedDictionaries.Add(Ui.Styles);
            StackPanel choix = new StackPanel();
            TextBlock bilan = Ui.T("", 14.5, Ui.Gris);
            List<Cours> resultat = null, apercu = null;
            Button importer = Ui.Bouton("Importer", () => { resultat = apercu; w.Close(); }, "Fort");
            Action suite = null;
            suite = () =>
            {
                choix.Children.Clear();
                importer.IsEnabled = false;
                if (p == null) { bilan.Text = "Choisis d'abord ta feuille."; return; }
                List<List<string>> listes = p.Choix();
                List<string> miens = new List<string>();
                bool pret = true;
                foreach (List<string> liste in listes)
                {
                    char genre = Groupe.Genre(liste[0]);
                    string actuel;
                    if (!groupes.TryGetValue(genre, out actuel) || actuel != "" && !liste.Contains(actuel)) { actuel = null; pret = false; }
                    if (!string.IsNullOrEmpty(actuel)) miens.Add(actuel);
                    WrapPanel puces = new WrapPanel();
                    foreach (string g in liste) { string x = g; puces.Children.Add(Ui.Puce(Groupe.Dire(x), "groupe" + genre, x == actuel, () => { groupes[genre] = x; w.Dispatcher.BeginInvoke(suite); })); }
                    puces.Children.Add(Ui.Puce("Je ne sais pas", "groupe" + genre, actuel == "", () => { groupes[genre] = ""; w.Dispatcher.BeginInvoke(suite); }));
                    choix.Children.Add(Ui.T(listes.Count == 1 || genre == 'L' ? "Ton groupe" : genre == 'N' ? "Ton numéro de groupe" : "Ta classe", 15, null, true).Marge(0, 14, 0, 8));
                    choix.Children.Add(puces);
                }
                apercu = p.Garder(miens);
                int autres = p.Cours.Count(c => c.Groupes.Count > 0) == 0 ? 0 : p.Garder(new string[0]).Count - apercu.Count;
                bilan.Text = !pret ? "Choisis ton groupe pour ne garder que tes cours." : apercu.Count + " cours pour toi" + (autres > 0 ? ", " + autres + " d'autres groupes laissés de côté." : ".");
                importer.IsEnabled = pret && apercu.Count > 0;
            };
            StackPanel tout = Ui.Pile(Ui.Titre("Lequel est le tien ?", 26), Ui.T(lus.Count > 1 ? "Ce fichier contient " + lus.Count(x => x.Nom != "Toutes les pages") + " emplois du temps." : "Ce fichier contient les cours de plusieurs groupes.", 15, Ui.Gris).Marge(0, 6, 0, 18));
            if (lus.Count > 1)
            {
                WrapPanel feuilles = new WrapPanel();
                foreach (Proposition x in lus) { Proposition y = x; feuilles.Children.Add(Ui.Puce(y.Nom, "feuille", y == p, () => { p = y; w.Dispatcher.BeginInvoke(suite); })); }
                tout.Children.Add(new ScrollViewer { Content = feuilles, MaxHeight = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            }
            tout.Children.Add(choix);
            tout.Children.Add(bilan.Marge(0, 16, 0, 18));
            tout.Children.Add(Ui.Suite(importer.Marge(0, 0, 8, 0), Ui.Bouton("Annuler", w.Close)));
            Border carte = Ui.Panneau(tout, 28).Marge(20, 20, 20, 20);
            carte.BorderBrush = Ui.Trait; carte.BorderThickness = new Thickness(1);
            w.Content = carte;
            w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); };
            suite();
            w.ShowDialog();
            if (resultat != null)
            {
                m.D.Reglages.Choix = p.Choix().Select(l => Groupe.Genre(l[0])).Where(g => groupes.ContainsKey(g) && groupes[g] != "").Select(g => groupes[g]).ToList();
                if (lus.Count > 1) m.D.Reglages.Choix.Add(cle(p));
            }
            return resultat;
        }

        // ---------- Temps d'écran

        Dictionary<string, int> Du(DateTime j) { Dictionary<string, int> x; return m.D.Temps.TryGetValue(Temps.Cle(j), out x) ? x : new Dictionary<string, int>(); }
        bool Distrait(string nom) { return m.D.Regles.Any(r => r.Active && r.Nom == nom); }
        int Perdu(DateTime j) { return Du(j).Where(x => Distrait(x.Key)).Sum(x => x.Value) / 60; }

        StackPanel TempsEcran()
        {
            DateTime n = DateTime.Now;
            Dictionary<string, int> jour = Du(n);
            int total = jour.Values.Sum() / 60;
            StackPanel p = Entete("Temps d'écran", "Ce que tu fais de ton temps sur ce PC.");

            StackPanel chiffres = Ui.Pile(Ui.T("Réseaux et jeux aujourd'hui", 15, Ui.Doux), Ui.Titre(Temps.Duree(Perdu(n)), 54, Ui.Jaune).Marge(0, 4, 0, 6), Ui.T(jour.Count == 0 ? "Le compteur vient de démarrer." : "sur " + Temps.Duree(total) + " de PC en tout", 15, Ui.Blanc));
            chiffres.VerticalAlignment = VerticalAlignment.Center;

            List<DateTime> jours = Enumerable.Range(0, 7).Select(i => n.Date.AddDays(i - 6)).ToList();
            int max = Math.Max(1, jours.Max(j => Perdu(j)));
            UniformGrid barres = new UniformGrid { Rows = 1 };
            foreach (DateTime j in jours)
            {
                bool ici = j == n.Date;
                int v = Perdu(j);
                TextBlock valeur = Ui.T(v == 0 ? "0" : Temps.Duree(v), 13, ici ? Ui.Encre : Ui.Gris, ici), nom = Ui.T(ici ? "Auj." : Majuscule(j.ToString("ddd", Temps.Fr).TrimEnd('.')), 13, ici ? Ui.Encre : Ui.Gris, ici);
                valeur.HorizontalAlignment = nom.HorizontalAlignment = HorizontalAlignment.Center;
                StackPanel col = Ui.Pile(valeur.Marge(0, 0, 0, 6), new Border { Height = Math.Max(6, 120.0 * v / max), Width = 36, CornerRadius = new CornerRadius(10), Background = ici ? Ui.Jaune : Ui.Bleu }, nom.Marge(0, 8, 0, 0));
                col.VerticalAlignment = VerticalAlignment.Bottom;
                barres.Children.Add(col);
            }
            barres.Height = 190;
            p.Children.Add(Ui.Colonnes(new double[] { 1, 2 }, Ui.Electrique(chiffres), Ui.Panneau(Ui.Pile(Sous("Réseaux et jeux, 7 derniers jours").Marge(0, 0, 0, 6), barres)).Marge(16, 0, 0, 0)));

            List<KeyValuePair<string, int>> haut = jour.Where(x => x.Value >= 60).OrderByDescending(x => x.Value).Take(12).ToList();
            StackPanel liste = Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Sous("Aujourd'hui, par application et par site"), Ui.Rang(Legende("Distraction", Ui.Jaune), Legende("Le reste", Ui.Bleu)).Marge(0, 0, 0, 14)));
            if (haut.Count == 0) liste.Children.Add(Ui.T("Reviens dans quelques minutes, la liste se remplit toute seule.", 15, Ui.Gris));
            foreach (KeyValuePair<string, int> x in haut) liste.Children.Add(Barre(x.Key, x.Value / 60, haut[0].Value / 60, Distrait(x.Key) ? Ui.Jaune : Ui.Bleu));
            p.Children.Add(Ui.Panneau(liste).Marge(0, 16, 0, 0));

            p.Children.Add(Ui.T("Dabord note seulement le nom de l'application ou du site et la durée, sur ce PC. Les pages, les messages et les adresses complètes ne sont jamais enregistrés.", 14, Ui.Gris).Marge(4, 18, 0, 4));
            p.Children.Add(Ui.Bouton("Effacer l'historique", () =>
            {
                if (Question.Poser(this, "Effacer l'historique ?", "Tout le temps d'écran enregistré sera supprimé. C'est définitif.", "Garder", "Effacer") != 1) return;
                m.D.Temps.Clear(); m.Noter();
            }, "Lien").Marge(-6, 0, 0, 0));
            return p;
        }

        static UIElement Barre(string nom, int min, int max, Brush couleur)
        {
            double part = max == 0 ? 0 : (double)min / max;
            TextBlock n = Ui.T(nom, 14.5); n.Width = 200; n.TextTrimming = TextTrimming.CharacterEllipsis; n.TextWrapping = TextWrapping.NoWrap; n.ToolTip = Formules.Lineaire(nom);
            TextBlock d = Ui.T(Temps.Duree(min), 14.5, null, true); d.Width = 78; d.TextAlignment = TextAlignment.Right;
            Grid piste = Ui.Dessus(new Border { Background = Ui.Creux, CornerRadius = new CornerRadius(5), Height = 10 }, Ui.Colonnes(new[] { Math.Max(0.02, part), Math.Max(0.0001, 1 - part) }, new Border { Background = couleur, CornerRadius = new CornerRadius(5), Height = 10 }, new Border()));
            return Ui.Colonnes(new double[] { 0, 1, 0 }, n, piste, d).Marge(0, 6, 0, 6);
        }

        // ---------- Réglages

        // ---------- Le profil : élève, professeur ou administrateur

        StackPanel ChoixProfil()
        {
            StackPanel p = Ui.Pile(Ui.Titre("Bienvenue. Qui es-tu ?", 40).Marge(0, 40, 0, 8),
                Ui.T("Choisis une fois. Tu pourras changer dans les réglages.", 16, Ui.Gris).Marge(0, 0, 0, 30));
            Func<string, string, string, string, Border> carte = (icone, titre, texte, profil) =>
            {
                Button b = Ui.Bouton("Je suis " + titre.ToLowerInvariant(), () => Devenir(profil), "Fort");
                b.HorizontalAlignment = HorizontalAlignment.Left;
                Border c = Ui.Panneau(Ui.Pile(Ui.Glyphe(icone, 40, Ui.Accent).Marge(0, 0, 0, 14), Ui.Titre(titre, 26), Ui.T(texte, 15, Ui.Gris).Marge(0, 6, 0, 20), b), 28);
                c.Width = 300; c.Margin = new Thickness(0, 0, 18, 18);
                return c;
            };
            p.Children.Add(Ui.Suite(
                carte("\uE77B", "Élève", "Ta journée, ton programme, tes progrès et ton rattrapage.", "eleve"),
                carte("\uE716", "Professeur", "Corriger les copies, voir ce que ta classe a compris, aider chaque élève.", "professeur"),
                carte("\uE7BA", "Administrateur", "Tester l'application sur des pannes : la console de crise.", "admin")));
            p.Children.Add(Ui.T("Le professeur et l'administrateur ont un code : un élève ne peut pas ouvrir la page de la classe.", 14, Ui.Gris).Marge(0, 10, 0, 0));
            return p;
        }

        void Devenir(string profil)
        {
            Reglages r = m.D.Reglages;
            if (profil != "eleve")
            {
                if (r.Code == "")
                {
                    string a = DemandeCode.Demander(this, "Choisis ton code", "Ce code protège la page de la classe. Garde-le pour toi : il sera demandé à chaque changement de profil.");
                    if (string.IsNullOrEmpty(a)) return;
                    if (a.Length < 4) { Question.Poser(this, "Code trop court", "Il faut au moins 4 caractères.", "OK"); return; }
                    if (DemandeCode.Demander(this, "Encore une fois", "Retape le même code pour vérifier.") != a) { Question.Poser(this, "Les deux codes sont différents", "Recommence.", "OK"); return; }
                    r.Code = DemandeCode.Empreinte(a);
                }
                else
                {
                    string a = DemandeCode.Demander(this, profil == "admin" ? "Code administrateur" : "Code du professeur", "Tape ton code.");
                    if (a == null) return;
                    if (DemandeCode.Empreinte(a) != r.Code) { Question.Poser(this, "Code faux", "Ce n'est pas le bon code.", "OK"); return; }
                }
            }
            r.Profil = profil;
            page = profil == "eleve" ? 0 : PageClasse;
            m.Enregistrer();
            Habiller();
        }

        StackPanel PageReglages()
        {
            Reglages r = m.D.Reglages;
            StackPanel p = Ui.Pile(Ui.Titre("Réglages", 36).Marge(0, 0, 0, 20));
            string nomProfil = r.Profil == "eleve" ? "Élève" : r.Profil == "professeur" ? "Professeur" : "Administrateur";
            p.Children.Add(Ui.Panneau(Ui.Colonnes(new double[] { 1, 0 }, Ui.Pile(Ui.T("Profil : " + nomProfil, 16, null, true), Ui.T("Chaque profil voit ses propres pages.", 13.5, Ui.Gris).Marge(0, 3, 0, 0)),
                Ui.Bouton("Changer de profil", () => { r.Profil = ""; m.Enregistrer(); Habiller(); }))).Marge(0, 0, 0, 16));

            WrapPanel themes = new WrapPanel();
            foreach (string x in new[] { "auto", "sombre", "clair" }) { string t = x; themes.Children.Add(Ui.Puce(t == "auto" ? "Comme Windows" : Majuscule(t), "theme", r.Theme == t, () => { r.Theme = t; m.Enregistrer(); Dispatcher.BeginInvoke(new Action(Habiller)); })); }
            CheckBox blocage = Ui.Case(Ui.T("Bloquer les distractions tant qu'il reste des tâches pour aujourd'hui"), r.Blocage, "Bascule", c =>
            {
                int reste = m.D.AFaire(DateTime.Now).Count;
                if (c.IsChecked == false && reste > 0 && Question.Poser(this, "Couper le blocage ?", "Il te reste " + reste + (reste > 1 ? " tâches" : " tâche") + " pour aujourd'hui.", "Le garder", "Couper") != 1) { c.IsChecked = true; return; }
                r.Blocage = c.IsChecked == true;
                m.Noter();
            });
            CheckBox demarrage = Ui.Case(Ui.Pile(Ui.T("Lancer Dabord au démarrage de Windows"), Ui.T("Sans fenêtre, juste son icône près de l'horloge. Sinon, ton temps d'écran n'est compté que quand tu ouvres Dabord.", 13.5, Ui.Gris).Marge(0, 3, 0, 0)), Demarrage.Actif, "Bascule", c => Demarrage.Actif = c.IsChecked == true);
            p.Children.Add(Ui.Panneau(Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Apparence"), themes.Marge(0, 0, -6, -6)), blocage.Marge(0, 18, 0, 18), demarrage)));
            p.Children.Add(Couleurs(r).Marge(0, 16, 0, 0));

            CheckBox auto = Ui.Case(Ui.Pile(Ui.T("Chercher les mises à jour"), Ui.T("Une fois par jour, Dabord regarde s'il existe une nouvelle version. Rien de toi n'est envoyé, et rien ne s'installe sans ton clic.", 13.5, Ui.Gris).Marge(0, 3, 0, 0)), r.MisesAJour, "Bascule", c => { r.MisesAJour = c.IsChecked == true; m.Enregistrer(); });
            string version = m.Maj.Message != "" ? m.Maj.Message : m.Maj.Disponible != "" ? "Dabord " + m.Maj.Disponible + " est disponible." : "Tu as la version " + MiseAJour.Actuelle.ToString(3) + ".";
            Button chercher = m.Maj.Disponible != "" ? Ui.Bouton("Mettre à jour", m.Maj.Installer, "Fort") : Ui.Bouton("Vérifier maintenant", () => m.Maj.Chercher(true));
            chercher.IsEnabled = !m.Maj.Occupe;
            p.Children.Add(Ui.Panneau(Ui.Pile(auto, Ui.Colonnes(new double[] { 1, 0 }, Ui.T(version), chercher.Marge(20, 0, 0, 0)).Marge(0, 18, 0, 0))).Marge(0, 16, 0, 0));

            StackPanel bloques = Ui.Pile(Sous("Ce qui est bloqué"));
            WrapPanel w = new WrapPanel();
            foreach (Regle x in m.D.Regles.ToList()) { Regle y = x; w.Children.Add(Ui.Case(y.Nom, y.Active, "Pastille", c => { y.Active = c.IsChecked == true; m.Noter(); })); }
            bloques.Children.Add(w);
            TextBox autre = Ui.Champ("Un site (jeux.fr) ou un programme (monjeu.exe)", "", 390);
            Action ajouter = () =>
            {
                Regle n = Regle.Depuis(autre.Text);
                if (n == null || m.D.Regles.Any(z => z.Nom.Equals(n.Nom, StringComparison.OrdinalIgnoreCase))) return;
                m.D.Regles.Add(n); m.Noter();
            };
            autre.KeyDown += (s, e) => { if (e.Key == Key.Enter) ajouter(); };
            bloques.Children.Add(Ui.Rang(autre, Ui.Bouton("Bloquer aussi", ajouter).Marge(10, 0, 0, 0)).Marge(0, 8, 0, 0));
            p.Children.Add(Ui.Panneau(bloques).Marge(0, 16, 0, 0));

            StackPanel rythme = Ui.Pile(Sous("Ton rythme"),
                Choix("Pauses autorisées par jour", "pauses", new[] { 0, 1, 2, 3, 5 }, r.PausesParJour, v => v.ToString(), v => r.PausesParJour = v),
                Choix("Durée d'une pause", "pause", new[] { 5, 10, 15 }, r.PauseMinutes, Temps.Duree, v => r.PauseMinutes = v),
                Choix("Durée d'une séance de travail", "seance", new[] { 25, 45, 60 }, r.Seance, Temps.Duree, v => r.Seance = v),
                Choix("Étude par jour, au plus", "etude", new[] { 60, 120, 180, 240, 300 }, r.EtudeMax, Temps.Duree, v => r.EtudeMax = v),
                Choix("Rappels", "rappel", new[] { 0, 20, 45, 90 }, r.RappelMinutes, v => v == 0 ? "Jamais" : "Toutes les " + v + " min", v => r.RappelMinutes = v),
                Choix("Ta journée commence à", "debut", new[] { 300, 360, 420, 480, 540 }, r.DebutJour, Temps.Heure, v => r.DebutJour = v),
                Choix("Ta journée finit à", "fin", new[] { 1260, 1320, 1380, 1410 }, r.FinJour, Temps.Heure, v => r.FinJour = v));
            p.Children.Add(Ui.Panneau(rythme).Marge(0, 16, 0, 0));
            p.Children.Add(Ui.T("Dabord " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ". © 2026 Regal, tous droits réservés. Copie, modification et redistribution interdites.", 13.5, Ui.Gris).Marge(4, 18, 0, 0));
            return p;
        }

        /// <summary>Change l'apparence sans perdre l'endroit où l'on était dans la page.</summary>
        void Rhabiller()
        {
            double y = vue.VerticalOffset;
            m.Enregistrer();
            Habiller();
            Dispatcher.BeginInvoke(new Action(() => vue.ScrollToVerticalOffset(y)), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        static Button Pastille(Brush b, bool choisie, string nom, Action clic)
        {
            Grid g = new Grid { Width = 30, Height = 30 };
            g.Children.Add(new System.Windows.Shapes.Ellipse { Fill = b, Stroke = choisie ? Ui.Encre : Ui.Trait, StrokeThickness = choisie ? 3 : 1 });
            if (choisie) g.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Ui.Carte, StrokeThickness = 1.5, Margin = new Thickness(3) });
            Button x = Ui.Icone("", nom, clic);
            x.Content = g;
            x.Width = x.Height = 38;
            return x;
        }

        /// <summary>Les palettes toutes faites, et la sienne : trois couleurs dont tout le reste est tiré.</summary>
        Border Couleurs(Reglages r)
        {
            StackPanel p = Ui.Pile(Sous("Couleurs").Marge(0, 0, 0, 4), Ui.T("Choisis une palette. Toute l'application change de couleurs, l'écran de blocage aussi.", 14, Ui.Gris).Marge(0, 0, 0, 14));
            WrapPanel modeles = new WrapPanel();
            Func<string, string, string[], RadioButton> carte = (id, nom, trois) =>
            {
                StackPanel points = Ui.Rang();
                foreach (string c in trois) points.Children.Add(new System.Windows.Shapes.Ellipse { Width = 16, Height = 16, Margin = new Thickness(0, 0, 4, 0), Fill = Ui.B(c), Stroke = Ui.Trait, StrokeThickness = 1 });
                RadioButton b = new RadioButton { Content = Ui.Rang(points.Marge(0, 0, 6, 0), new TextBlock { Text = nom, VerticalAlignment = VerticalAlignment.Center }), GroupName = "palette", IsChecked = r.Palette == id, Style = (Style)Ui.Styles["Puce"], Margin = new Thickness(0, 0, 8, 8) };
                AutomationProperties.SetName(b, "Palette " + nom);
                b.Checked += (s, e) =>
                {
                    if (r.Palette == id) return;
                    if (id == "perso" && r.Perso.Count != 3) r.Perso = Ui.Couleurs.ToList();
                    r.Palette = id;
                    Dispatcher.BeginInvoke(new Action(Rhabiller));
                };
                return b;
            };
            foreach (Palette.Modele x in Palette.Toutes) modeles.Children.Add(carte(x.Id, x.Nom, new[] { x.Principale, x.Vive, x.Douce }));
            modeles.Children.Add(carte("perso", "La mienne", r.Perso.Count == 3 ? r.Perso.ToArray() : new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF" }));
            p.Children.Add(modeles);
            if (r.Palette != "perso") return Ui.Panneau(p);

            // Sa propre palette : une couleur à la fois, dans le nuancier ou en code.
            string[] roles = { "Principale", "Vive", "Douce" }, aides = { "Les cours, les boutons choisis, le grand panneau.", "L'action : boutons, minuteur, ce qui compte.", "Les passions et les salles." };
            Brush[] vraies = { Ui.Bleu, Ui.Jaune, Ui.Ciel };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                WrapPanel nuancier = new WrapPanel();
                foreach (string x in Palette.Nuancier) { string c = x; nuancier.Children.Add(Pastille(Ui.B(c), c.Equals(r.Perso[k], StringComparison.OrdinalIgnoreCase), roles[k] + " " + c, () => { r.Perso[k] = c; Rhabiller(); })); }
                TextBox code = Ui.Champ("#RRVVBB", r.Perso[k], 120);
                Action lire = () =>
                {
                    string t = code.Text.Trim();
                    if (!t.StartsWith("#")) t = "#" + t;
                    if (Palette.Hex(Palette.Lire(t, Colors.Transparent)) != t.ToUpperInvariant() || t.ToUpperInvariant() == r.Perso[k].ToUpperInvariant()) return;
                    r.Perso[k] = t.ToUpperInvariant();
                    Rhabiller();
                };
                code.KeyDown += (s, e) => { if (e.Key == Key.Enter) lire(); };
                code.LostFocus += (s, e) => lire();
                bool corrigee = !Palette.Hex(((SolidColorBrush)vraies[k]).Color).Equals(r.Perso[k], StringComparison.OrdinalIgnoreCase);
                StackPanel tete = Ui.Pile(Ui.T(roles[k], 15, null, true), Ui.T(aides[k], 13.5, Ui.Gris));
                if (corrigee) tete.Children.Add(Ui.T("Un peu changée pour que le texte reste lisible.", 13.5, Ui.Alerte));
                p.Children.Add(Ui.Colonnes(new double[] { 0, 1 }, Largeur(tete, 250).Haut().Marge(0, 6, 16, 0), Ui.Pile(nuancier, code.Marge(4, 6, 0, 0))).Marge(0, 18, 0, 0));
            }
            return Ui.Panneau(p);
        }

        UIElement Choix(string nom, string groupe, int[] valeurs, int actuel, Func<int, string> dire, Action<int> choisir)
        {
            WrapPanel w = new WrapPanel();
            foreach (int x in valeurs) { int v = x; w.Children.Add(Ui.Puce(dire(v), groupe, v == actuel, () => { choisir(v); m.Noter(); })); }
            TextBlock t = Ui.T(nom); t.Width = 260;
            return Ui.Colonnes(new double[] { 0, 1 }, t.Marge(0, 0, 0, 6), w).Marge(0, 2, 0, 2);
        }
    }
}
