using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Ce que l'élève voit pour avoir envie de continuer (idées I17 à I21 de docs/STRATEGIE-100.md).
// Les calculs sont dans Motivation.cs ; ici, seulement l'affichage.
namespace Dabord
{
    partial class Fenetre
    {
        // ---------- I17 : la fête quand une tâche est finie

        /// <summary>Une petite pluie de confettis sur la fenêtre, et le message qui dit ce qu'on a gagné.</summary>
        void Feter(Tache t)
        {
            string[] b = Motivation.Bravo(m.D, t, DateTime.Now);
            Rappel.Montrer(b[0], b[1], null, null);
            Pluie();
        }

        void Pluie()
        {
            Grid tout = Content as Grid;
            if (tout == null || !Ui.Anime || !IsVisible || WindowState == WindowState.Minimized) return;

            Canvas pluie = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            tout.Children.Add(pluie);
            Brush[] teintes = { Ui.Jaune, Ui.Accent, Ui.Ciel, Ui.Bleu, Ui.Ambre };
            Random a = new Random();
            double l = Math.Max(400, tout.ActualWidth), h = Math.Max(300, tout.ActualHeight);
            for (int i = 0; i < 70; i++)
            {
                Border c = new Border { Width = 7 + a.Next(6), Height = 11 + a.Next(8), CornerRadius = new CornerRadius(2), Background = teintes[i % teintes.Length], RenderTransformOrigin = new Point(0.5, 0.5) };
                RotateTransform tourne = new RotateTransform(a.Next(360));
                c.RenderTransform = tourne;
                double x = a.NextDouble() * l;
                Canvas.SetLeft(c, x);
                Canvas.SetTop(c, -30);
                pluie.Children.Add(c);
                TimeSpan retard = TimeSpan.FromMilliseconds(a.Next(500)), duree = TimeSpan.FromMilliseconds(1500 + a.Next(1100));
                c.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-30, h + 30, duree) { BeginTime = retard, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } });
                c.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(x, x + a.Next(-120, 120), duree) { BeginTime = retard });
                tourne.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(tourne.Angle, tourne.Angle + a.Next(-540, 540), duree) { BeginTime = retard });
            }
            DispatcherTimer fin = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
            fin.Tick += (s, e) => { fin.Stop(); tout.Children.Remove(pluie); };
            fin.Start();
        }

        // ---------- I18 : la flamme qui pardonne, et les signaux de décrochage

        /// <summary>Une flamme dessinée (pas d'image), avec le nombre de jours dedans. Grise quand elle est éteinte.</summary>
        static Grid DessinFlamme(int jours, double taille)
        {
            System.Windows.Shapes.Path f = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 32,0 C 42,16 62,28 62,50 C 62,68 48,82 32,82 C 16,82 2,68 2,50 C 2,36 12,27 17,16 C 21,27 25,31 29,32 C 28,20 29,9 32,0 Z"),
                Stretch = Stretch.Uniform, Width = taille, Height = taille * 82 / 64
            };
            if (jours > 0)
            {
                f.Fill = new LinearGradientBrush(((SolidColorBrush)Ui.Jaune).Color, ((SolidColorBrush)Ui.Ambre).Color, 90);
                if (Ui.Sombre) f.Effect = Ui.Lueur(Ui.Ambre, 22);
            }
            else f.Fill = Ui.Creux;
            TextBlock n = Ui.Titre(jours.ToString(), taille * 0.42, jours > 0 ? Ui.Nuit : Ui.Gris);
            n.HorizontalAlignment = HorizontalAlignment.Center;
            n.VerticalAlignment = VerticalAlignment.Bottom;
            n.Margin = new Thickness(0, 0, 0, taille * 0.12);
            return Ui.Dessus(f, n);
        }

        static TextBlock Centre(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; return t; }

        /// <summary>La carte de la flamme sur la page Aujourd'hui : la série, le record, les 7 derniers jours.</summary>
        UIElement CarteFlamme(DateTime n)
        {
            int jours = Flamme.Jours(m.D, n), record = Flamme.Record(m.D, n);
            StackPanel texte = Ui.Pile(Ui.Titre(jours == 0 ? "Ta flamme est éteinte" : jours + (jours > 1 ? " jours de travail de suite" : " jour de travail"), 22),
                Ui.T(Flamme.Phrase(m.D, n), 14, Ui.Gris).Marge(0, 4, 0, 0));
            if (record > jours) texte.Children.Add(Ui.T("Ton record : " + record + " jours.", 13.5, null, true).Marge(0, 4, 0, 0));
            texte.VerticalAlignment = VerticalAlignment.Center;

            StackPanel ronds = Ui.Rang();
            ronds.VerticalAlignment = VerticalAlignment.Center;
            foreach (JourFlamme j in Flamme.Semaine(m.D, n))
            {
                Brush fond = j.Etat == "travail" ? Ui.Ambre : j.Etat == "grace" ? Ui.Ciel : Ui.Creux;
                Border rond = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = fond, HorizontalAlignment = HorizontalAlignment.Center };
                if (j.Etat == "aujourdhui") { rond.BorderBrush = Ui.Ambre; rond.BorderThickness = new Thickness(2); }
                if (j.Etat == "travail") rond.Child = Centre(Ui.Glyphe("\uE73E", 13, Ui.Nuit));
                if (j.Etat == "grace") rond.Child = Centre(Ui.Glyphe("\uEB51", 13, Ui.Nuit));
                rond.ToolTip = j.Etat == "travail" ? "Travaillé" : j.Etat == "grace" ? "Jour de grâce : pardonné" : j.Etat == "aujourdhui" ? "Aujourd'hui, pas encore" : "Pas de travail";
                TextBlock nom = Ui.T(Majuscule(j.Jour.ToString("ddd", Temps.Fr)).TrimEnd('.').Substring(0, 1), 12, Ui.Gris);
                nom.HorizontalAlignment = HorizontalAlignment.Center;
                ronds.Children.Add(Ui.Pile(rond, nom.Marge(0, 4, 0, 0)).Marge(4, 0, 4, 0));
            }
            return Ui.Panneau(Ui.Colonnes(new double[] { 0, 1, 0 }, DessinFlamme(jours, 52).Marge(0, 0, 20, 0), texte, ronds.Marge(16, 0, 0, 0)), 20).Marge(0, 16, 0, 0);
        }

        /// <summary>Les signaux de décrochage, dits avec douceur et avec leurs raisons. Null s'il n'y en a pas.</summary>
        UIElement CarteDecrochage(DateTime n)
        {
            Decrochage.Alerte a = Decrochage.Signaux(m.D, n);
            if (a == null || !a.Forte) return null;
            StackPanel p = Ui.Pile(Ui.Titre("On reprend doucement ?", 21),
                Ui.T("Dabord voit que ça devient difficile en ce moment. Ce n'est pas grave : 10 minutes aujourd'hui suffisent pour repartir.", 14.5).Marge(0, 4, 0, 8));
            foreach (string r in a.Raisons) p.Children.Add(Ui.T("• " + r, 13.5, Ui.Gris));
            p.Children.Add(Ui.T("Montre cette carte à ton professeur ou à tes parents : ils peuvent t'aider. Ces signaux sont mesurés sur ce PC seulement, ils peuvent se tromper.", 13, Ui.Gris).Marge(0, 8, 0, 0));
            return Ui.Panneau(Ui.Colonnes(new double[] { 0, 1 }, Ui.Glyphe("\uE7BA", 26, Ui.Ambre).Marge(0, 2, 18, 0).Haut(), p), 20, null).Marge(0, 16, 0, 0);
        }

        // ---------- I19 : le chemin des notions

        /// <summary>Les prérequis lus dans le sujet du contrôle, quand le paquet est ancien et que le sujet est sur ce PC.</summary>
        static Dictionary<string, List<string>> PrerequisDuSujet(string evaluation)
        {
            Dictionary<string, List<string>> r = new Dictionary<string, List<string>>();
            try
            {
                if (Correcteur.Racine == null || evaluation == "") return r;
                string f = System.IO.Path.Combine(Correcteur.Evaluations, evaluation + ".json");
                if (!System.IO.File.Exists(f)) return r;
                Dictionary<string, object> sujet = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(System.IO.File.ReadAllText(f, System.Text.Encoding.UTF8)) as Dictionary<string, object>;
                object notions;
                if (sujet == null || !sujet.TryGetValue("notions", out notions) || !(notions is Dictionary<string, object>)) return r;
                foreach (KeyValuePair<string, object> n in (Dictionary<string, object>)notions)
                {
                    Dictionary<string, object> info = n.Value as Dictionary<string, object>;
                    object pre;
                    if (info != null && info.TryGetValue("prerequis", out pre) && pre is object[]) r[n.Key] = ((object[])pre).Select(x => Convert.ToString(x)).ToList();
                }
            }
            catch (System.IO.IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return r;
        }

        /// <summary>
        /// Le chemin des notions : une colonne par classe (CE2, CM1, CM2, 6e), un village par notion, allumé quand elle est acquise.
        /// Les traits relient chaque notion à ce qu'il faut savoir avant. « Tu es ici » montre la prochaine marche.
        /// </summary>
        UIElement CarteChemin(Bilan b)
        {
            List<Etape> l = Chemin.Etapes(b, b.Notions.Any(x => x.Prerequis.Count > 0) ? null : PrerequisDuSujet(b.Evaluation));
            if (l.Count < 2) return null;
            int cols = Chemin.Colonnes(l), lignes = l.Max(e => e.Rang) + 1, allumes = l.Count(e => e.Etat == "acquise");
            List<string> classes = Enumerable.Range(0, cols).Select(c => l.First(e => e.Colonne == c).Classe).ToList();
            Etape ici = l.FirstOrDefault(e => e.Ici);

            const double haut = 46, pas = 104, rayon = 19;
            Canvas k = new Canvas { Height = haut + lignes * pas + 8 };
            k.SizeChanged += (s, e) =>
            {
                if (!e.WidthChanged) return;
                k.Children.Clear();
                double cw = k.ActualWidth / cols;
                Func<Etape, Point> centre = x => new Point((x.Colonne + 0.5) * cw, haut + x.Rang * pas + rayon + 6);
                for (int c = 0; c < cols; c++)
                {
                    if (c > 0) k.Children.Add(Poser(new Border { Width = 1, Height = k.Height - 20, Background = Ui.Trait }, c * cw, 10));
                    TextBlock t = Ui.T(classes[c], 14, Ui.Gris, true);
                    t.Width = cw; t.TextAlignment = TextAlignment.Center;
                    k.Children.Add(Poser(t, c * cw, 10));
                }
                // Les traits d'abord, les villages par-dessus.
                foreach (Etape x in l)
                    foreach (string id in x.Prerequis)
                    {
                        Etape pre = l.First(z => z.Id == id);
                        Point a = centre(pre), z2 = centre(x);
                        bool vivant = pre.Etat == "acquise" && x.Etat == "acquise";
                        PathFigure fig = new PathFigure { StartPoint = a };
                        double mx = (a.X + z2.X) / 2;
                        fig.Segments.Add(new BezierSegment(new Point(mx, a.Y), new Point(mx, z2.Y), z2, true));
                        System.Windows.Shapes.Path trait = new System.Windows.Shapes.Path { Data = new PathGeometry(new[] { fig }), Stroke = vivant ? Ui.Accent : Ui.Trait, StrokeThickness = vivant ? 4 : 2.5, IsHitTestVisible = false };
                        if (!vivant) trait.StrokeDashArray = new DoubleCollection { 3, 2.5 };
                        k.Children.Add(trait);
                    }
                foreach (Etape x in l)
                {
                    Point c = centre(x);
                    bool acquise = x.Etat == "acquise", presque = x.Etat != "acquise" && x.Etat != "non acquise";
                    Border village = new Border
                    {
                        Width = rayon * 2, Height = rayon * 2, CornerRadius = new CornerRadius(rayon),
                        Background = acquise ? Ui.Accent : presque ? Ui.Ambre : Ui.Carte,
                        BorderBrush = acquise ? Ui.Accent : presque ? Ui.Ambre : Ui.Alerte, BorderThickness = new Thickness(acquise || presque ? 0 : 2.5),
                        ToolTip = x.Nom + " (" + x.Classe + ") : " + Motivation.Mot(x.Etat).ToLowerInvariant() + (x.Cause ? ". C'est ton vrai blocage." : "")
                    };
                    if (acquise) { village.Child = Centre(Ui.Glyphe("\uE73E", 15, Ui.Nuit)); if (Ui.Sombre) village.Effect = Ui.Lueur(Ui.Accent, 16); }
                    else if (x.Cause) village.Child = Centre(Ui.Glyphe("\uE72E", 14, presque ? Ui.Nuit : Ui.Alerte));
                    k.Children.Add(Poser(village, c.X - rayon, c.Y - rayon));
                    if (x.Ici)
                    {
                        Border anneauIci = new Border { Width = rayon * 2 + 14, Height = rayon * 2 + 14, CornerRadius = new CornerRadius(rayon + 7), BorderBrush = Ui.Jaune, BorderThickness = new Thickness(3), IsHitTestVisible = false };
                        if (Ui.Anime) anneauIci.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.25, TimeSpan.FromSeconds(0.9)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                        k.Children.Add(Poser(anneauIci, c.X - rayon - 7, c.Y - rayon - 7));
                        Border tag = new Border { Background = Ui.Jaune, CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), Child = Ui.T("Tu es ici", 12, Ui.Nuit, true), IsHitTestVisible = false };
                        tag.Measure(new Size(200, 50));
                        k.Children.Add(Poser(tag, c.X + rayon + 4, c.Y - rayon - 12));
                    }
                    TextBlock nom = Ui.T(x.Nom, 12.5, acquise ? null : Ui.Gris, x.Ici || x.Cause);
                    nom.TextAlignment = TextAlignment.Center; nom.TextWrapping = TextWrapping.Wrap; nom.MaxHeight = 36; nom.TextTrimming = TextTrimming.CharacterEllipsis;
                    nom.MaxWidth = Math.Max(60, cw - 24);
                    // Le nom sur un fond de la couleur de la carte, pour que les traits ne passent pas dessus.
                    Border etiquette = new Border { Background = Ui.Carte, CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 1, 5, 2), Child = nom, IsHitTestVisible = false };
                    etiquette.Measure(new Size(cw, 60));
                    k.Children.Add(Poser(etiquette, c.X - etiquette.DesiredSize.Width / 2, c.Y + rayon + 4));
                }
            };

            string phrase = ici == null ? "Tout le chemin est allumé. Bravo !"
                : "Prochaine marche : " + ici.Nom + " (" + ici.Classe + ")" + (ici.Cause ? ". C'est ton vrai blocage : une fois allumé, les villages d'après s'allument plus vite." : ".");
            StackPanel p = Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Sous("Ton chemin, du " + classes.First() + " à la " + classes.Last()).Marge(0, 0, 0, 2),
                    Ui.T(allumes + " villages allumés sur " + l.Count, 14, null, true)),
                Ui.T(phrase, 14, Ui.Gris).Marge(0, 0, 0, 8), k,
                Ui.Rang(Legende("Acquis", Ui.Accent), Legende("Presque", Ui.Ambre), Ui.Rang(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), BorderBrush = Ui.Alerte, BorderThickness = new Thickness(2) }, Ui.T("À travailler", 13.5, Ui.Gris).Marge(8, 0, 22, 0)), Ui.Rang(new Border { Width = 22, Height = 4, CornerRadius = new CornerRadius(2), Background = Ui.Accent }, Ui.T("Chemin déjà ouvert", 13.5, Ui.Gris).Marge(8, 0, 0, 0))).Marge(0, 6, 0, 0));
            return Ui.Panneau(p).Marge(0, 16, 0, 0);
        }

        // ---------- I21 : entendre son blocage dans sa langue

        System.Media.SoundPlayer lecteur;

        /// <summary>
        /// Le message du diagnostic dans la langue de l'élève, dans le grand panneau bleu de la page Progrès.
        /// Si une personne a enregistré l'explication, un bouton la fait écouter. Null si le paquet n'a pas de langue.
        /// </summary>
        UIElement CarteLangue(Bilan b)
        {
            if (b.LangueTitre == "") return null;
            bool relue = Motivation.LangueRelue(b);
            StackPanel p = Ui.Pile(Ui.Rang(Ui.Glyphe("\uE774", 15, Ui.Jaune).Marge(0, 0, 8, 0), Ui.T("En " + b.Langue.ToLowerInvariant(), 14, Ui.Jaune, true),
                    new Border { Background = relue ? Ui.Jaune : Ui.B("#33FFFFFF"), CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(10, 0, 0, 0),
                        Child = Ui.T(relue ? "Relu par un locuteur" : "Brouillon, pas encore relu", 12, relue ? Ui.Nuit : Ui.Blanc, true), ToolTip = b.LangueStatut }),
                Ui.T(b.LangueTitre, 17, Ui.Blanc).Marge(0, 6, 0, 0));
            ((TextBlock)p.Children[1]).TextWrapping = TextWrapping.Wrap;
            if (b.LangueAudio != "")
            {
                Button ecouter = null;
                ecouter = Ui.Bouton("Écouter l'explication", () =>
                {
                    try
                    {
                        if (lecteur != null) lecteur.Stop();
                        lecteur = new System.Media.SoundPlayer(new System.IO.MemoryStream(Convert.FromBase64String(b.LangueAudio)));
                        lecteur.Play();
                    }
                    catch (InvalidOperationException) { Question.Poser(this, "Lecture impossible", "Le son reçu n'a pas pu être lu.", "OK"); }
                    catch (FormatException) { Question.Poser(this, "Lecture impossible", "Le son reçu n'a pas pu être lu.", "OK"); }
                }, "Fort");
                ecouter.HorizontalAlignment = HorizontalAlignment.Left;
                p.Children.Add(Ui.Rang(ecouter, Ui.T(b.LangueVoixPar == "" ? "Voix d'une vraie personne, pas d'une machine." : "Voix de " + b.LangueVoixPar + ".", 13, Ui.Doux).Marge(12, 0, 0, 0)).Marge(0, 10, 0, 0));
                ((FrameworkElement)((StackPanel)p.Children[2]).Children[1]).VerticalAlignment = VerticalAlignment.Center;
            }
            return new Border { Background = Ui.B("#22000000"), CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 12, 16, 14), Child = p, Margin = new Thickness(0, 14, 0, 0) };
        }

        // ---------- I20 : les badges de relayeur

        /// <summary>Aider un camarade sur une notion acquise : des badges qui valorisent l'entraide, pas la note. Null sans contrôle reçu.</summary>
        UIElement CarteRelayeur()
        {
            List<EtatNotion> peut = Relayeur.Peut(m.D);
            if (peut.Count == 0 && m.D.Aides.Count == 0) return null;
            DateTime n = DateTime.Now;
            int niveau = Relayeur.Niveau(m.D);

            StackPanel badges = Ui.Rang();
            for (int i = 0; i < Relayeur.Seuils.Length; i++)
            {
                bool gagne = i < niveau;
                Border medaille = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = gagne ? Ui.Jaune : Ui.Creux, HorizontalAlignment = HorizontalAlignment.Center,
                    Child = Centre(Ui.Glyphe(gagne ? "\uE735" : "\uE734", 20, gagne ? Ui.Nuit : Ui.Gris)), ToolTip = Relayeur.Titres[i] + " : " + Relayeur.Seuils[i] + (Relayeur.Seuils[i] > 1 ? " aides" : " aide") };
                if (gagne && Ui.Sombre) medaille.Effect = Ui.Lueur(Ui.Jaune, 14);
                TextBlock nom = Ui.T(Relayeur.Titres[i], 12, gagne ? null : Ui.Gris, gagne);
                nom.TextAlignment = TextAlignment.Center; nom.TextWrapping = TextWrapping.Wrap; nom.Width = 86;
                badges.Children.Add(Ui.Pile(medaille, nom.Marge(0, 6, 0, 0)).Marge(0, 0, 6, 0));
            }

            StackPanel texte = Ui.Pile(Ui.Rang(Ui.Glyphe("\uE716", 20, Ui.Accent).Marge(0, 0, 10, 0), Ui.Titre("Tu peux aider tes camarades", 19)),
                Ui.T("Tu maîtrises ces notions. Explique-en une à un camarade qui bloque dessus : celui qui explique retient encore mieux.", 14, Ui.Gris).Marge(0, 6, 0, 4),
                Ui.T(m.D.Aides.Count == 0 ? "Pas encore d'aide notée." : m.D.Aides.Count + (m.D.Aides.Count > 1 ? " aides notées. " : " aide notée. ") + Relayeur.Suivant(m.D), 13.5, null, true).Marge(0, 0, 0, 10));
            foreach (EtatNotion x in peut.Take(4))
            {
                EtatNotion ici = x;
                bool deja = Relayeur.DejaAujourdhui(m.D, x.Id, n);
                int fois = m.D.Aides.Count(a => a.Notion == x.Id);
                StackPanel nom = Ui.Pile(Ui.T(x.Nom, 15, null, true), Ui.T(x.Classe + (fois > 0 ? " · expliquée " + fois + " fois" : ""), 13, Ui.Gris));
                UIElement action;
                if (deja) action = Ui.T("Notée aujourd'hui", 13.5, Ui.Gris);
                else action = Ui.Bouton("Je l'ai expliquée", () =>
                {
                    if (Question.Poser(this, "Tu as expliqué « " + ici.Nom + " » à un camarade ?", "Note-le seulement si c'est vrai : ton professeur pourra te demander de lui montrer. Le nom de ton camarade n'est pas gardé.", "Pas encore", "Oui, je l'ai aidé") != 1) return;
                    int avant = Relayeur.Niveau(m.D);
                    if (!Relayeur.Noter(m.D, ici.Id, DateTime.Now)) return;
                    m.Noter();
                    if (Relayeur.Niveau(m.D) > avant) { Rappel.Montrer("Nouveau badge : " + Relayeur.Titres[avant] + " !", "Merci d'aider ta classe. " + Relayeur.Suivant(m.D), null, null); Pluie(); }
                });
                ((FrameworkElement)action).VerticalAlignment = VerticalAlignment.Center;
                texte.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, nom, action).Marge(0, 5, 0, 5));
            }
            badges.VerticalAlignment = VerticalAlignment.Top;
            return Ui.Panneau(Ui.Colonnes(new double[] { 1, 0 }, texte, badges.Marge(24, 4, 0, 0))).Marge(0, 16, 0, 0);
        }

        // ---------- I17 : ce qui a avancé depuis le dernier contrôle

        static Border Pastille(string mot)
        {
            Brush fond = mot == "Acquis" ? Ui.Accent : mot == "À travailler" ? Ui.Alerte : Ui.Ambre;
            return new Border { Background = fond, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3, 10, 4), Child = Ui.T(mot, 13, Ui.Nuit, true), VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>« Fractions égales : À travailler → Presque ». Null s'il n'y a pas encore deux contrôles à comparer.</summary>
        UIElement CarteAvancees()
        {
            List<Avancee> l = Motivation.Avancees(m.D);
            if (l.Count == 0) return null;
            int montees = l.Count(x => x.Pas > 0);
            StackPanel p = Ui.Pile(Sous(montees > 0 ? "Depuis ton dernier contrôle, tu as avancé" : "Depuis ton dernier contrôle").Marge(0, 0, 0, 4),
                Ui.T(montees > 0 ? montees + (montees > 1 ? " notions sont montées d'une marche ou plus. C'est ton travail qui se voit." : " notion est montée d'une marche. C'est ton travail qui se voit.")
                    : "Rien n'est encore monté. Continue ton rattrapage : c'est souvent au deuxième contrôle que ça se voit.", 14, Ui.Gris).Marge(0, 0, 0, 12));
            foreach (Avancee x in l)
            {
                TextBlock nom = Ui.T(x.Nom, 15, null, true);
                nom.VerticalAlignment = VerticalAlignment.Center;
                TextBlock fleche = Ui.Glyphe("\uE72A", 14, x.Pas > 0 ? Ui.Accent : Ui.Alerte).Marge(10, 0, 10, 0);
                if (x.Pas < 0) fleche.Opacity = 0.8;
                p.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, nom, Ui.Rang(Pastille(x.Avant), fleche, Pastille(x.Apres))).Marge(0, 4, 0, 4));
            }
            return Ui.Panneau(p).Marge(0, 16, 0, 0);
        }
    }
}
