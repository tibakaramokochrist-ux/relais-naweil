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
