using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Dabord
{
    /// <summary>
    /// L'écran qui recouvre l'application interdite. Il ne couvre que l'écran où elle se trouve et disparaît
    /// dès qu'on passe à autre chose : l'étudiant n'est jamais coincé hors de son PC.
    /// </summary>
    class Barrage : Window
    {
        readonly Moteur moteur;
        Vue vue;
        Tache tache;
        Regle regle;
        string affiche = "";
        int insiste;
        bool parti;
        DateTime treve; // pendant qu'on ferme un onglet, l'écran ne se relève pas par-dessus

        public bool Leve { get; private set; }

        public Barrage(Moteur m)
        {
            moteur = m;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = true;
            Title = "Dabord, écran de blocage";
            FontFamily = Ui.Texte;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = Top = 0; Width = 800; Height = 600;
            Closing += (s, e) => { if (!parti) e.Cancel = true; };
        }

        public void Fermer() { parti = true; Close(); }

        public void Lever(Vue v, Regle r, Tache t)
        {
            if (DateTime.Now < treve) return;
            vue = v;
            tache = t;
            regle = r;
            string cle = r.Nom + t.Id + moteur.D.PausesRestantes(DateTime.Now) + Ui.Signature + moteur.Concentre;
            if (cle != affiche || !Leve) { affiche = cle; Content = Dessiner(r); }
            if (!Leve) { Leve = true; insiste = 0; Show(); }
            Placer();
            // Un jeu en plein écran peut rester devant : on le réduit.
            if (++insiste == 3 && !v.Navigateur) Natif.ShowWindow(v.Fenetre, 6);
        }

        public void Baisser()
        {
            if (!Leve) return;
            Leve = false;
            Hide();
        }

        /// <summary>Notre fenêtre est devant : le barrage reste tant que l'application interdite est derrière.</summary>
        public void Verifier()
        {
            if (Leve && (!Natif.IsWindow(vue.Fenetre) || Natif.IsIconic(vue.Fenetre))) Baisser();
        }

        void Placer()
        {
            IntPtr moi = new WindowInteropHelper(this).Handle;
            Natif.Ecran e = new Natif.Ecran { Taille = 40 };
            if (Natif.GetMonitorInfo(Natif.MonitorFromWindow(vue.Fenetre, 2), ref e))
                Natif.SetWindowPos(moi, new IntPtr(-1), e.Travail.G, e.Travail.H, e.Travail.D - e.Travail.G, e.Travail.B - e.Travail.H, 0x40);
            Natif.Devant(moi);
        }

        public UIElement Dessiner(Regle r)
        {
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(Ui.Styles);
            Background = Ui.Fond;
            List<Tache> liste = moteur.D.AFaire(DateTime.Now);
            int autres = liste.Count(t => t != tache), pauses = moteur.D.PausesRestantes(DateTime.Now);
            StackPanel p = Ui.Pile(
                Ui.Titre(r.Nom + " attendra.", 84, Ui.Accent),
                Ui.T("D'abord :", 22, Ui.Gris).Marge(2, 34, 0, 2),
                Ui.Titre(tache.Titre, 44));
            p.Children.Add(Ui.T("Encore " + Temps.Duree(tache.Reste) + (autres > 0 ? ", puis " + autres + (autres > 1 ? " autres tâches" : " autre tâche") + " pour aujourd'hui." : ", et tu es libre pour aujourd'hui."), 19, Ui.Gris).Marge(2, 8, 0, 0));

            WrapPanel actions = Ui.Suite(Gros(Ui.Bouton(moteur.Concentre ? "Retour à ma tâche" : "Je m'y mets", Commencer, "Fort")));
            if (vue != null && vue.Navigateur) actions.Children.Add(Gros(Ui.Bouton("Fermer l'onglet", FermerOnglet)));
            Button pause = Gros(Ui.Bouton(pauses > 0 ? "Pause de " + moteur.D.Reglages.PauseMinutes + " min (encore " + pauses + ")" : "Plus de pause aujourd'hui", () => { Baisser(); moteur.Pause(); }));
            pause.IsEnabled = pauses > 0;
            if (!moteur.Concentre) actions.Children.Add(pause); // pendant une séance, la pause se prend sur le minuteur
            p.Children.Add(actions.Marge(0, 40, 0, 0));

            TextBox bilan = Ui.Champ("Qu'est-ce que tu as terminé ? Une phrase suffit.", "", 460);
            Button valider = Ui.Bouton("Valider", () => moteur.Terminer(tache, bilan.Text.Trim()), "Fort");
            valider.IsEnabled = false;
            bilan.TextChanged += (s, e) => valider.IsEnabled = bilan.Text.Trim().Length >= 15;
            StackPanel preuve = Ui.Rang(bilan, valider.Marge(10, 0, 0, 0));
            preuve.Visibility = Visibility.Collapsed;
            Button fini = Ui.Bouton("J'ai déjà fini cette tâche", () => { preuve.Visibility = Visibility.Visible; bilan.Focus(); }, "Lien");
            fini.FontSize = 16;
            p.Children.Add(fini.Marge(-8, 16, 0, 8));
            p.Children.Add(preuve);
            p.MaxWidth = 980;
            p.VerticalAlignment = VerticalAlignment.Center;
            p.HorizontalAlignment = HorizontalAlignment.Left;
            return Ui.Dessus(Ondes(), new Viewbox { Child = p, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(96, 40, 60, 40) });
        }

        /// <summary>Les grands cercles bleus du fond, qui respirent lentement.</summary>
        static UIElement Ondes()
        {
            Canvas c = new Canvas { ClipToBounds = true, IsHitTestVisible = false };
            Grid g = new Grid { Width = 1100, Height = 1100, RenderTransformOrigin = new Point(0.5, 0.5) };
            RadialGradientBrush lueur = new RadialGradientBrush();
            Color bleu = ((SolidColorBrush)Ui.Bleu).Color;
            lueur.GradientStops.Add(new GradientStop(Color.FromArgb(Ui.Sombre ? (byte)150 : (byte)90, bleu.R, bleu.G, bleu.B), 0));
            lueur.GradientStops.Add(new GradientStop(Color.FromArgb(0, bleu.R, bleu.G, bleu.B), 1));
            g.Children.Add(new System.Windows.Shapes.Ellipse { Fill = lueur });
            for (int i = 0; i < 4; i++)
            {
                double d = 260 + i * 220;
                g.Children.Add(new System.Windows.Shapes.Ellipse { Width = d, Height = d, Stroke = i == 0 ? Ui.Jaune : Ui.Bleu, StrokeThickness = i == 0 ? 10 : 2.5, Opacity = 1 - i * 0.22 });
            }
            ScaleTransform t = new ScaleTransform();
            g.RenderTransform = t;
            if (Ui.Anime)
            {
                DoubleAnimation a = new DoubleAnimation(0.96, 1.05, TimeSpan.FromSeconds(3.5)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
                t.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                t.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            }
            c.Children.Add(g);
            c.SizeChanged += (s, e) => { Canvas.SetLeft(g, c.ActualWidth - 620); Canvas.SetTop(g, (c.ActualHeight - 1100) / 2); };
            return c;
        }

        static Button Gros(Button b) { b.FontSize = 19; b.Padding = new Thickness(28, 15, 28, 15); b.Margin = new Thickness(0, 0, 12, 12); return b; }

        void Commencer()
        {
            Tache t = tache;
            Natif.ShowWindow(vue.Fenetre, 6);
            Baisser();
            if (moteur.Concentre) moteur.Revenir(); else moteur.Preparer(t);
        }

        /// <summary>Ferme l'onglet interdit avec Ctrl+W, après avoir relu l'adresse : on ne ferme jamais un autre onglet.</summary>
        void FermerOnglet()
        {
            Vue v = vue;
            Regle interdite = regle;
            // Tant que notre écran est devant, Windows nous laisse choisir la fenêtre suivante. Après, non.
            treve = DateTime.Now.AddSeconds(2);
            Natif.Devant(v.Fenetre);
            Baisser();
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            t.Tick += async (s, e) =>
            {
                t.Stop();
                Vue n = await System.Threading.Tasks.Task.Run(() => { try { return new Guetteur(null).Regarder(); } catch (Exception) { return null; } });
                if (n == null || n.Fenetre != v.Fenetre || Natif.GetForegroundWindow() != v.Fenetre || moteur.D.Trouver(n.Programme, n.Domaine, n.Titre, n.Navigateur) != interdite) return;
                Natif.keybd_event(0x11, 0, 0, UIntPtr.Zero);
                Natif.keybd_event(0x57, 0, 0, UIntPtr.Zero);
                Natif.keybd_event(0x57, 0, 2, UIntPtr.Zero);
                Natif.keybd_event(0x11, 0, 2, UIntPtr.Zero);
            };
            t.Start();
        }
    }

    /// <summary>Un rappel en bas à droite, qui ne vole pas le clavier.</summary>
    class Rappel : Window
    {
        static Rappel actuel;

        public static void Montrer(string titre, string texte, string action, Action faire)
        {
            if (actuel != null) actuel.Close();
            Rappel r = actuel = new Rappel(titre, texte, action, faire);
            r.Show();
        }

        public Rappel(string titre, string texte, string action, Action faire)
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            ShowInTaskbar = false; ShowActivated = false; Topmost = true;
            Title = "Rappel Dabord";
            FontFamily = Ui.Texte;
            Resources.MergedDictionaries.Add(Ui.Styles);
            Width = 430; SizeToContent = SizeToContent.Height;

            StackPanel boutons = new StackPanel { Orientation = Orientation.Horizontal };
            if (action != null) boutons.Children.Add(Ui.Bouton(action, () => { Close(); faire(); }, "Fort").Marge(0, 0, 8, 0));
            boutons.Children.Add(Ui.Bouton("Fermer", Close));
            Border carte = Ui.Panneau(Ui.Colonnes(new double[] { 0, 1 }, new Border { Width = 5, CornerRadius = new CornerRadius(2.5), Background = Ui.Jaune, Margin = new Thickness(0, 0, 16, 0) },
                Ui.Pile(Ui.Titre(titre, 19), Ui.T(texte, 14.5, Ui.Gris).Marge(0, 5, 0, 14), boutons)), 18).Marge(14, 14, 14, 14);
            carte.BorderBrush = Ui.Trait; carte.BorderThickness = new Thickness(1);
            carte.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 3, Opacity = 0.4 };
            Content = carte;
            Loaded += (s, e) => Ui.Entrer(carte, 30);
            Loaded += (s, e) => { Left = SystemParameters.WorkArea.Right - ActualWidth - 4; Top = SystemParameters.WorkArea.Bottom - ActualHeight - 4; };
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(14) };
            t.Tick += (s, e) => { if (!IsMouseOver) { t.Stop(); Close(); } };
            t.Start();
            Closed += (s, e) => { t.Stop(); if (actuel == this) actuel = null; };
        }
    }
}
