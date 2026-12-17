using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Dabord
{
    /// <summary>
    /// Le mode concentration : on se prépare, on travaille, on finit. Sur papier, le minuteur prend tout l'écran ;
    /// sur le PC, il se range dans un coin pour laisser la place au travail.
    /// </summary>
    class Concentration
    {
        enum Etape { Rien, Pret, Travail, Fin }

        internal static bool HorsEcran = false; // pour les essais : rien ne s'affiche devant l'utilisateur

        readonly Moteur m;
        Etape etape = Etape.Rien;
        Tache tache;
        Grand grand;
        Mini mini;
        bool petit;
        int bloquees;
        string but = "";
        TextBlock temps, pied;
        Anneau anneau;
        Point? place;

        public Concentration(Moteur m)
        {
            this.m = m;
            m.Seconde += Battre;
            m.Change += () =>
            {
                if (etape == Etape.Rien) return;
                if (etape == Etape.Travail ? m.EnCours == null : tache.Finie) Fermer();
                else if (etape == Etape.Travail) Dessiner();
            };
        }

        public void Preparer(Tache t)
        {
            if (m.EnCours == t) { Montrer(); return; }
            tache = t; but = "";
            etape = Etape.Pret;
            Dessiner();
        }

        /// <summary>Ramène la séance en cours, dans la forme où elle était.</summary>
        public void Montrer()
        {
            if (m.EnCours == null) return;
            tache = m.EnCours; etape = Etape.Travail;
            Dessiner();
        }

        void Agrandir() { petit = false; Dessiner(); }
        void Reduire() { petit = true; Dessiner(); }

        void Lancer(bool surPc)
        {
            petit = surPc;
            etape = Etape.Travail;
            m.Commencer(tache, m.D.Reglages.Seance, but);
            if (surPc) m.Reduire();
        }

        /// <summary>La séance est allée au bout.</summary>
        public void Finir(Tache t, int evitees)
        {
            tache = t; bloquees = evitees;
            etape = Etape.Fin;
            Dessiner();
            if (!HorsEcran) System.Media.SystemSounds.Asterisk.Play();
        }

        void Fermer()
        {
            etape = Etape.Rien;
            temps = pied = null; anneau = null;
            Natif.SetThreadExecutionState(0x80000000);
            if (grand != null) { Grand g = grand; grand = null; g.Close(); }
            if (mini != null) { Mini x = mini; mini = null; x.Close(); }
            // On avait ouvert « Prêt ? » pour une autre tâche : la séance qui tourne toujours reste visible.
            if (m.EnCours != null) { petit = true; Montrer(); }
        }

        void Battre()
        {
            if (etape != Etape.Travail || temps == null || m.EnCours == null) return;
            temps.Text = (m.SecondesSeance / 60).ToString("00") + ":" + (m.SecondesSeance % 60).ToString("00");
            anneau.Part = m.SecondesSeance / (double)m.DureeSeance;
            if (pied == null) return;
            string s = m.SeanceArretee ? "En pause. Reprends quand tu es prêt." : "Fin à " + DateTime.Now.AddSeconds(m.SecondesSeance).ToString("H'h'mm") + ".";
            pied.Text = m.Evitees == 0 ? s : s + " " + Evitees(m.Evitees);
        }

        static string Evitees(int n) { return n + (n > 1 ? " distractions bloquées." : " distraction bloquée."); }

        void Dessiner()
        {
            temps = pied = null; anneau = null;
            bool coin = petit && etape != Etape.Pret;
            if (coin)
            {
                if (grand != null) { Grand g = grand; grand = null; g.Close(); }
                if (mini == null) mini = new Mini { Deplacee = p => place = p };
                mini.Poser(etape == Etape.Fin ? FinMini() : TravailMini(), etape == Etape.Fin ? 530 : 350, place);
            }
            else
            {
                if (mini != null) { Mini x = mini; mini = null; x.Close(); }
                bool neuf = grand == null;
                if (neuf)
                {
                    grand = new Grand();
                    grand.Closing += (s, e) =>
                    {
                        if (!ReferenceEquals(s, grand)) return;
                        grand = null;
                        // Fermer pendant la séance la range dans le coin : le travail continue.
                        ApresFermeture();
                    };
                }
                FrameworkElement vue = etape == Etape.Pret ? Pret() : etape == Etape.Travail ? Travail() : Fin();
                grand.Poser(vue);
                if (neuf) { grand.Show(); Ui.Entrer(vue); }
                if (!HorsEcran) grand.Activate();
            }
            // Sur papier, l'écran ne doit pas s'éteindre pendant la séance.
            Natif.SetThreadExecutionState(etape == Etape.Travail && !coin && !m.SeanceArretee ? 0x80000002 : 0x80000000);
            Battre();
        }

        void ApresFermeture()
        {
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() => { if (etape == Etape.Travail) Reduire(); else Fermer(); }));
        }

        // ---------- En grand

        FrameworkElement Pret()
        {
            Reglages r = m.D.Reglages;
            TextBox par = Ui.Champ("Par quoi tu commences ? (facultatif)", but, 520);
            par.FontSize = 17;
            par.HorizontalAlignment = HorizontalAlignment.Left;
            par.TextChanged += (s, e) => but = par.Text.Trim();

            WrapPanel durees = new WrapPanel();
            foreach (int x in new[] { 25, 45, 60 })
            {
                int v = x;
                RadioButton b = Ui.Puce(Temps.Duree(v), "dureeseance", r.Seance == v, () => { r.Seance = v; m.Enregistrer(); });
                b.FontSize = 16;
                durees.Children.Add(b);
            }

            Button plusTard = Ui.Bouton("Plus tard", Fermer, "Lien");
            plusTard.FontSize = 16;
            return Ui.Pile(
                Ui.Titre("Prêt ?", 84, Ui.Accent),
                Ui.Titre(tache.Titre, 44).Marge(0, 10, 0, 0),
                Ui.T("Encore " + Temps.Duree(tache.Reste) + " de travail prévu.", 18, Ui.Gris).Marge(2, 8, 0, 30),
                par,
                durees.Marge(0, 18, 0, 30),
                Ui.Suite(Choix("", "Je travaille sur ce PC", "Un petit minuteur reste dans un coin.", "Fort", () => Lancer(true)),
                    Choix("", "Je travaille sur papier", "Le minuteur prend tout l'écran.", null, () => Lancer(false))),
                Ui.T(r.Blocage ? "Les réseaux et les jeux choisis dans Réglages sont bloqués jusqu'à la fin de la séance." : "Le blocage est coupé dans Réglages : rien ne sera bloqué.", 15, r.Blocage ? Ui.Gris : Ui.Alerte).Marge(2, 14, 0, 14),
                plusTard.Marge(-8, 0, 0, 0));
        }

        static Button Choix(string glyphe, string titre, string sous, string style, Action clic)
        {
            Brush encre = style == null ? Ui.Encre : Ui.Nuit;
            Button b = Ui.Bouton(titre, clic, style);
            AutomationProperties.SetName(b, titre);
            b.Tag = titre;
            b.Content = Ui.Colonnes(new double[] { 0, 1 }, Ui.Glyphe(glyphe, 26, encre).Marge(0, 0, 18, 0), Ui.Pile(Ui.T(titre, 19, encre, true), Ui.T(sous, 14.5, encre)));
            b.Padding = new Thickness(26, 18, 30, 18);
            b.Margin = new Thickness(0, 0, 14, 14);
            return b;
        }

        FrameworkElement Travail()
        {
            temps = Ui.Titre("", 92);
            temps.HorizontalAlignment = HorizontalAlignment.Center;
            anneau = new Anneau(380, 1) { Epaisseur = 18, Piste = Ui.Creux, Plein = Couleur(), HorizontalAlignment = HorizontalAlignment.Center };
            pied = Centre(Ui.T("", 17, Ui.Gris));
            StackPanel p = Ui.Pile(Centre(Ui.Titre(tache.Titre, 40)));
            if (m.But != "") p.Children.Add(Centre(Ui.T("D'abord : " + m.But, 19, Ui.Gris)).Marge(0, 8, 0, 0));
            p.Children.Add(Ui.Dessus(anneau, temps).Marge(0, 34, 0, 24));
            p.Children.Add(pied);
            WrapPanel w = Ui.Suite(Large(m.SeanceArretee ? "Reprendre" : "Mettre en pause", m.Suspendre, "Fort"), Large("J'ai fini la tâche", () => m.Terminer(tache, ""), null),
                Large("Réduire dans un coin", Reduire, null), Large("Arrêter", m.Arreter, "Lien"));
            w.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(w.Marge(0, 30, 0, 0));
            return p;
        }

        FrameworkElement Fin()
        {
            return Ui.Pile(Ui.Titre("Bravo.", 84, Ui.Accent), Ui.Titre(Bilan(), 34).Marge(0, 10, 0, 0), Ui.T(Suite(), 18, Ui.Gris).Marge(2, 12, 0, 36),
                Ui.Suite(Large("J'ai fini la tâche", () => m.Terminer(tache, ""), "Fort"), Large("Encore une séance", () => Lancer(false), null), Large("Prendre ma pause", Fermer, null)));
        }

        Brush Couleur() { return m.SeanceArretee ? Ui.Gris : Ui.Sombre ? Ui.Jaune : Ui.Bleu; }
        string Bilan() { return Temps.Duree(m.DureeSeance / 60) + " sur « " + tache.Titre + " »"; }
        string Suite() { return (bloquees > 0 ? Evitees(bloquees) + " " : "") + "Tu as 10 minutes de vraie pause, rien n'est bloqué."; }
        static TextBlock Centre(TextBlock t) { t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
        static Button Large(string texte, Action clic, string style) { Button b = Ui.Bouton(texte, clic, style); b.FontSize = 18; b.Padding = new Thickness(26, 14, 26, 14); b.Margin = new Thickness(0, 0, 12, 12); return b; }

        // ---------- Dans le coin

        UIElement TravailMini()
        {
            temps = Ui.Titre("", 24);
            anneau = new Anneau(46, 1) { Epaisseur = 6, Plein = Couleur() };
            TextBlock nom = Ui.T(m.But == "" ? tache.Titre : m.But, 13.5, Ui.Gris);
            nom.TextWrapping = TextWrapping.NoWrap; nom.TextTrimming = TextTrimming.CharacterEllipsis; nom.ToolTip = Formules.Lineaire(tache.Titre);
            return Ui.Colonnes(new double[] { 0, 1, 0 }, anneau, Ui.Pile(temps, nom).Marge(14, 0, 6, 0),
                Ui.Rang(Ui.Icone(m.SeanceArretee ? "" : "", m.SeanceArretee ? "Reprendre" : "Mettre en pause", m.Suspendre), Ui.Icone("", "Agrandir", Agrandir)));
        }

        UIElement FinMini()
        {
            return Ui.Pile(Ui.Titre("Séance finie, bravo.", 20), Ui.T(Bilan() + ". " + Suite(), 14.5, Ui.Gris).Marge(0, 6, 0, 14),
                Ui.Suite(Ui.Bouton("J'ai fini la tâche", () => m.Terminer(tache, ""), "Fort").Marge(0, 0, 8, 8), Ui.Bouton("Encore une séance", () => Lancer(true)).Marge(0, 0, 8, 8), Ui.Bouton("Prendre ma pause", Fermer).Marge(0, 0, 0, 8)));
        }

        // ---------- Les deux fenêtres

        class Grand : Window
        {
            public Grand()
            {
                Title = "Dabord, concentration";
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                FontFamily = Ui.Texte;
                WindowStartupLocation = WindowStartupLocation.Manual;
                if (HorsEcran) { Left = -6000; Top = 0; Width = 1536; Height = 864; ShowActivated = ShowInTaskbar = false; }
                else { Left = Top = 0; WindowState = WindowState.Maximized; }
                KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
            }

            public void Poser(FrameworkElement vue)
            {
                Resources.MergedDictionaries.Clear();
                Resources.MergedDictionaries.Add(Ui.Styles);
                Background = Ui.Fond;
                vue.MaxWidth = 1000;
                // Sur un petit écran, tout rétrécit au lieu de déborder.
                Content = new Viewbox { Child = vue, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(60, 40, 60, 40) };
            }
        }

        class Mini : Window
        {
            public Action<Point> Deplacee = p => { };
            Point? voulue;

            public Mini()
            {
                Title = "Dabord, minuteur";
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                AllowsTransparency = true;
                Background = Brushes.Transparent;
                ShowInTaskbar = false; ShowActivated = false; Topmost = true;
                FontFamily = Ui.Texte;
                SizeToContent = SizeToContent.Height;
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = Top = -6000;
                SizeChanged += (s, e) => Ranger();
                MouseLeftButtonDown += (s, e) => { DragMove(); voulue = new Point(Left, Top); Deplacee(voulue.Value); };
            }

            void Ranger()
            {
                if (HorsEcran) return;
                Rect z = SystemParameters.WorkArea;
                Point p = voulue ?? new Point(z.Right - ActualWidth - 4, z.Bottom - ActualHeight - 4);
                // Reste visible même si un écran a été débranché depuis.
                double g = SystemParameters.VirtualScreenLeft, h = SystemParameters.VirtualScreenTop;
                Left = Math.Max(g, Math.Min(p.X, g + SystemParameters.VirtualScreenWidth - ActualWidth));
                Top = Math.Max(h, Math.Min(p.Y, h + SystemParameters.VirtualScreenHeight - ActualHeight));
            }

            public void Poser(UIElement contenu, double largeur, Point? ou)
            {
                Resources.MergedDictionaries.Clear();
                Resources.MergedDictionaries.Add(Ui.Styles);
                voulue = ou;
                Border b = Ui.Panneau(contenu, 14).Marge(14, 14, 14, 14);
                b.BorderBrush = Ui.Trait; b.BorderThickness = new Thickness(1);
                b.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 3, Opacity = 0.4 };
                Width = largeur;
                Content = b;
                if (!IsVisible) Show(); else Ranger();
            }
        }
    }
}
