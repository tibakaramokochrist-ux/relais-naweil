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
