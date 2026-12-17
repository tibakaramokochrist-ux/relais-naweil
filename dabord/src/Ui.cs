using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace Dabord
{
    /// <summary>
    /// L'apparence, tirée de la palette choisie : une couleur principale (bleu électrique par défaut), une couleur vive
    /// pour l'action (jaune néon), une couleur douce pour les passions (bleu ciel), et l'ambre pour les retards. Deux modes : sombre et clair.
    /// </summary>
    static class Ui
    {
        public static bool Sombre { get; private set; }
        public static Brush Fond, Carte, Creux, Trait, Encre, Gris, Accent, Alerte;
        // Jaune, Bleu et Ciel sont les rôles de la palette : vive, principale et douce. Leurs vraies couleurs dépendent du choix de l'étudiant.
        public static Brush Jaune, Bleu, Ciel, Nuit, Prof, Lieu, Doux;
        public static readonly Brush Ambre = B("#FFB020"), Blanc = B("#FFFFFF");
        public static string[] Couleurs = { "#3560FF", "#FFEE32", "#7ADBFF" };
        static Color el1, el2, el3;
        public static readonly FontFamily Titres = new FontFamily("Segoe UI Variable Display, Segoe UI"), Texte = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            Icones = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        public static ResourceDictionary Styles;

        public static Brush B(string c) { SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
        public static Brush Couleur(string type) { return type == Creneau.Classe ? Bleu : type == Creneau.Passion ? Ciel : Jaune; }
        public static Brush Sur(string type) { return type == Creneau.Classe ? Blanc : Nuit; }

        // Les professeurs et les salles ont toujours la même couleur. Chaque matière a la sienne, toujours avec du texte blanc.
        static readonly string[] ParMatiere = { "#3560FF", "#C2307F", "#0B8A66", "#7C4DF0", "#C4540A", "#0B7C9E", "#A82FC0", "#4C6A1E" };
        static readonly Dictionary<string, Brush> matieres = new Dictionary<string, Brush>(StringComparer.CurrentCultureIgnoreCase);

        /// <summary>Une couleur par matière : celle que l'étudiant a choisie, sinon la suivante de la liste.</summary>
        public static void Colorer(IEnumerable<string> noms, Dictionary<string, string> choisies)
        {
            matieres.Clear();
            int k = 0;
            foreach (string n in noms)
            {
                if (matieres.ContainsKey(n)) continue;
                string c;
                bool voulue = choisies != null && choisies.TryGetValue(n, out c);
                if (!voulue) c = ParMatiere[k++ % ParMatiere.Length]; else c = choisies[n];
                matieres[n] = SurBlanc(c);
            }
        }

        /// <summary>Une couleur de fond sur laquelle un texte blanc reste lisible.</summary>
        public static Brush SurBlanc(string hex) { return new SolidColorBrush(Palette.Lisible(Palette.Lire(hex, Colors.Gray), Colors.White, 4.5)).Geler(); }
        static Brush Geler(this SolidColorBrush b) { b.Freeze(); return b; }
        static Brush P(Color c) { return new SolidColorBrush(c).Geler(); }
        public static Brush Matiere(string nom) { Brush b; return matieres.TryGetValue(nom, out b) ? b : Bleu; }

        /// <summary>Une étiquette colorée, avec une icône facultative.</summary>
        public static Border Bulle(string glyphe, string texte, Brush fond, Brush encre, double taille = 14.5, bool gras = true)
        {
            TextBlock t = T(texte, taille, encre, gras);
            return new Border { Background = fond, CornerRadius = new CornerRadius(14), Padding = new Thickness(13, 10, 13, 10), Child = glyphe == null ? (UIElement)t : Colonnes(new double[] { 0, 1 }, Glyphe(glyphe, taille + 1, encre).Marge(0, 0, 10, 0), t) };
        }

        /// <summary>« sombre », « clair », ou « auto » pour suivre Windows.</summary>
        public static void Choisir(Reglages r)
        {
            Palette.Modele p = Palette.Trouver(r.Palette);
            Couleurs = r.Palette == "perso" && r.Perso != null && r.Perso.Count == 3 ? r.Perso.ToArray() : new[] { p.Principale, p.Vive, p.Douce };
            Choisir(r.Theme);
        }

        public static void Choisir(string theme)
        {
            Sombre = theme == "sombre" || theme != "clair" && WindowsSombre();
            Color principale = Palette.Lire(Couleurs[0], Colors.RoyalBlue), vive = Palette.Lire(Couleurs[1], Colors.Yellow), douce = Palette.Lire(Couleurs[2], Colors.SkyBlue);
            double h, s;
            Palette.Teinte(principale, out h, out s);
            double k = Math.Min(1, s);  // une couleur principale grise donne des fonds gris
            Color nuit = Palette.Hsl(h, 0.69 * k, 0.125);
            // Texte blanc sur la principale, texte nuit sur la vive et la douce : on corrige ce qui ne se lirait pas.
            principale = Palette.Lisible(principale, Colors.White, 4.5);
            vive = Palette.Lisible(vive, nuit, 8);
            douce = Palette.Lisible(douce, nuit, 8);
            Palette.Teinte(principale, out h, out s);

            Color fond = Sombre ? Palette.Hsl(h, 0.56 * k, 0.071) : Palette.Hsl(h, 1.0 * k, 0.955), carte = Sombre ? Palette.Hsl(h, 0.49 * k, 0.131) : Colors.White,
                creux = Sombre ? Palette.Hsl(h, 0.44 * k, 0.196) : Palette.Hsl(h, 1.0 * k, 0.918), trait = Sombre ? Palette.Hsl(h, 0.40 * k, 0.282) : Palette.Hsl(h, 0.88 * k, 0.843),
                encre = Sombre ? Palette.Hsl(h, 1.0 * k, 0.975) : nuit, gris = Sombre ? Palette.Hsl(h, 0.40 * k, 0.733) : Palette.Hsl(h, 0.30 * k, 0.412),
                accent = Sombre ? Palette.Lisible(vive, fond, 7) : Palette.Lisible(principale, fond, 5), alerte = Palette.Lire(Sombre ? "#FFB020" : "#9A5200", Colors.Orange);
            gris = Palette.Lisible(gris, carte, 4.5);
            Fond = P(fond); Carte = P(carte); Creux = P(creux); Trait = P(trait); Encre = P(encre); Gris = P(gris); Accent = P(accent); Alerte = P(alerte);
            Bleu = P(principale); Jaune = P(vive); Ciel = P(douce); Nuit = P(nuit); Prof = Jaune;
            Color lieu = Palette.Melanger(douce, Colors.White, 0.45);
            Lieu = P(Palette.Contraste(lieu, carte) < 1.15 ? creux : lieu); // une bulle blanche sur une carte blanche ne se verrait pas
            Doux = P(Palette.Melanger(principale, Colors.White, 0.8));
            el1 = Palette.Melanger(principale, Colors.White, 0.12); el2 = Palette.Melanger(principale, Colors.Black, 0.06); el3 = Palette.Melanger(principale, Colors.Black, 0.3);
            Func<Color, string> x = Palette.Hex;
            Styles = (ResourceDictionary)XamlReader.Parse(Xaml.Replace("#FFEE32", x(vive)).Replace("#3560FF", x(principale)).Replace("#0A1436", x(nuit))
                .Replace("$carte", x(carte)).Replace("$creux", x(creux)).Replace("$trait", x(trait)).Replace("$encre", x(encre)).Replace("$gris", x(gris)).Replace("$accent", x(accent)));
        }

        /// <summary>Change quand l'apparence change : les écrans déjà dessinés savent qu'il faut se redessiner.</summary>
        public static string Signature { get { return Sombre + string.Join("", Couleurs); } }

        static bool WindowsSombre()
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return k == null || !(k.GetValue("AppsUseLightTheme") is int) || (int)k.GetValue("AppsUseLightTheme") == 0;
        }

        const string Survol = @"<EventTrigger RoutedEvent='MouseEnter'><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='v' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.12'/></Storyboard></BeginStoryboard></EventTrigger><EventTrigger RoutedEvent='MouseLeave'><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='v' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.2'/></Storyboard></BeginStoryboard></EventTrigger>";
        const string Commun = "<Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>";

        static readonly string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='Focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-3' CornerRadius='16' BorderBrush='$accent' BorderThickness='2'/></ControlTemplate></Setter.Value></Setter></Style>

  <Style TargetType='Button'>" + Commun + @"
    <Setter Property='Background' Value='$creux'/><Setter Property='Foreground' Value='$encre'/><Setter Property='FontSize' Value='14'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Padding' Value='18,10'/>
    <Setter Property='VerticalAlignment' Value='Center'/><Setter Property='HorizontalAlignment' Value='Left'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid x:Name='g'><Border Background='{TemplateBinding Background}' CornerRadius='14'/><Border x:Name='v' Background='#22FFFFFF' CornerRadius='14' Opacity='0'/>
        <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Grid>
      <ControlTemplate.Triggers>" + Survol + @"<Trigger Property='IsPressed' Value='True'><Setter TargetName='g' Property='Opacity' Value='.8'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='g' Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Fort' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Background' Value='#FFEE32'/><Setter Property='Foreground' Value='#0A1436'/></Style>
  <Style x:Key='Verre' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Background' Value='#30FFFFFF'/><Setter Property='Foreground' Value='#FFFFFF'/></Style>
  <Style x:Key='Lien' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='$accent'/><Setter Property='Padding' Value='10,8'/></Style>

  <Style x:Key='Icone' TargetType='Button'>" + Commun + @"
    <Setter Property='Foreground' Value='$gris'/><Setter Property='Background' Value='Transparent'/><Setter Property='FontFamily' Value='Segoe Fluent Icons, Segoe MDL2 Assets'/><Setter Property='FontSize' Value='15'/><Setter Property='Width' Value='40'/><Setter Property='Height' Value='40'/><Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Grid><Border Background='{TemplateBinding Background}' CornerRadius='20'/><Border x:Name='v' Background='$creux' CornerRadius='20' Opacity='0'/><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Grid>
      <ControlTemplate.Triggers>" + Survol + @"<Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='$encre'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='IconeForte' TargetType='Button' BasedOn='{StaticResource Icone}'><Setter Property='Background' Value='#FFEE32'/><Setter Property='Foreground' Value='#0A1436'/>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='.85'/><Setter Property='Foreground' Value='#0A1436'/></Trigger></Style.Triggers></Style>
  <Style x:Key='Cadre' TargetType='Button'>
    <Setter Property='Foreground' Value='$gris'/><Setter Property='FontFamily' Value='Segoe Fluent Icons, Segoe MDL2 Assets'/><Setter Property='FontSize' Value='10'/><Setter Property='Width' Value='46'/><Setter Property='Height' Value='36'/><Setter Property='Focusable' Value='False'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='$creux'/><Setter Property='Foreground' Value='$encre'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style x:Key='Menu' TargetType='RadioButton'>" + Commun + @"
    <Setter Property='Foreground' Value='$gris'/><Setter Property='FontSize' Value='12'/><Setter Property='Margin' Value='0,0,0,10'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'><StackPanel Background='Transparent'>
        <Grid Width='56' Height='40'><Border x:Name='v' Background='$creux' CornerRadius='20' Opacity='0'/><Border x:Name='b' Background='#FFEE32' CornerRadius='20' Opacity='0'/><TextBlock x:Name='i' Text='{TemplateBinding Tag}' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='18' HorizontalAlignment='Center' VerticalAlignment='Center'/></Grid>
        <TextBlock x:Name='t' Text='{TemplateBinding Content}' HorizontalAlignment='Center' Margin='0,4,0,0'/></StackPanel>
      <ControlTemplate.Triggers>" + Survol + @"<Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='$encre'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Opacity' Value='1'/><Setter TargetName='i' Property='Foreground' Value='#0A1436'/><Setter Property='Foreground' Value='$encre'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style x:Key='Puce' TargetType='RadioButton'>" + Commun + @"
    <Setter Property='Foreground' Value='$encre'/><Setter Property='FontSize' Value='13.5'/><Setter Property='Margin' Value='0,0,6,6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'><Grid><Border x:Name='b' Background='$creux' CornerRadius='17'/><Border x:Name='v' Background='#22FFFFFF' CornerRadius='17' Opacity='0'/><ContentPresenter Margin='14,8'/></Grid>
      <ControlTemplate.Triggers>" + Survol + @"<Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#3560FF'/><Setter Property='Foreground' Value='#FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Pastille' TargetType='CheckBox'>" + Commun + @"
    <Setter Property='Foreground' Value='$gris'/><Setter Property='FontSize' Value='14'/><Setter Property='Margin' Value='0,0,8,8'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Grid><Border x:Name='b' Background='$creux' CornerRadius='19'/><Border x:Name='v' Background='#22FFFFFF' CornerRadius='19' Opacity='0'/>
      <StackPanel Orientation='Horizontal' Margin='14,9,16,9'><TextBlock x:Name='i' Text='&#xE785;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='13' VerticalAlignment='Center' Margin='0,0,8,0'/><ContentPresenter VerticalAlignment='Center'/></StackPanel></Grid>
      <ControlTemplate.Triggers>" + Survol + @"<Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#3560FF'/><Setter TargetName='i' Property='Text' Value='&#xE72E;'/><Setter Property='Foreground' Value='#FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bascule' TargetType='CheckBox'>" + Commun + @"
    <Setter Property='Foreground' Value='$encre'/><Setter Property='FontSize' Value='15'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><ContentPresenter VerticalAlignment='Center'/>
      <Border x:Name='b' Grid.Column='1' Width='52' Height='30' CornerRadius='15' Background='$trait' Margin='20,0,0,0'><Border x:Name='p' Width='22' Height='22' CornerRadius='11' Background='#FFFFFF' HorizontalAlignment='Left' Margin='4,0'><Border.RenderTransform><TranslateTransform/></Border.RenderTransform></Border></Border></Grid>
      <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#3560FF'/><Setter TargetName='p' Property='Background' Value='#FFEE32'/>
        <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='p' Storyboard.TargetProperty='RenderTransform.X' To='22' Duration='0:0:0.15'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
        <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='p' Storyboard.TargetProperty='RenderTransform.X' To='0' Duration='0:0:0.15'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='CheckBox'>" + Commun + @"
    <Setter Property='Foreground' Value='$encre'/><Setter Property='FontSize' Value='15'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
      <Border x:Name='b' Width='28' Height='28' CornerRadius='14' BorderThickness='2.5' BorderBrush='$gris' Background='Transparent' VerticalAlignment='Center'><Path x:Name='c' Data='M5.5,12 L10,16.5 L17.5,7.5' Stroke='#0A1436' StrokeThickness='2.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/></Border>
      <ContentPresenter Grid.Column='1' Margin='14,0,0,0' VerticalAlignment='Center'/></Grid>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='$accent'/></Trigger><Trigger Property='IsChecked' Value='True'><Setter TargetName='c' Property='Visibility' Value='Visible'/><Setter TargetName='b' Property='Background' Value='#FFEE32'/><Setter TargetName='b' Property='BorderBrush' Value='#FFEE32'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='$encre'/><Setter Property='CaretBrush' Value='$accent'/><Setter Property='SelectionBrush' Value='#3560FF'/><Setter Property='FontSize' Value='15'/><Setter Property='Background' Value='$creux'/><Setter Property='BorderBrush' Value='Transparent'/><Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='2' CornerRadius='14' Padding='13,9'><Grid>
      <TextBlock x:Name='p' Text='{TemplateBinding Tag}' Foreground='$gris' Margin='3,0' VerticalAlignment='Center' Visibility='Collapsed' IsHitTestVisible='False' TextTrimming='CharacterEllipsis'/><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></Grid></Border>
      <ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='p' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='$accent'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='#0A1436' BorderBrush='#3560FF' BorderThickness='1' CornerRadius='10' Padding='12,8'><ContentPresenter TextElement.Foreground='#FFFFFF' TextElement.FontSize='13'/></Border></ControlTemplate></Setter.Value></Setter></Style>

  <Style x:Key='Poignee' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Border x:Name='b' Background='$trait' CornerRadius='3' Margin='3,0'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='$gris'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='Vide' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'><Setter Property='Width' Value='12'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'>
      <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Vide}' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Vide}' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Style='{StaticResource Poignee}'/></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>";

        // ---------- Briques

        public static TextBlock T(string texte, double taille = 15, Brush couleur = null, bool gras = false)
        {
            TextBlock t = new TextBlock { Text = texte, FontSize = taille, Foreground = couleur ?? Encre, FontWeight = gras ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            if (texte != null && texte.IndexOf('$') >= 0) Formule(t, texte, taille, couleur ?? Encre);
            return t;
        }

        /// <summary>
        /// Les formules du contenu (LaTeX entre $, règle : correcteur/FORMULES.md) dessinées comme en maths :
        /// exposants et indices petits, fractions empilées, racines. Un texte mal écrit reste affiché tel quel.
        /// </summary>
        static void Formule(TextBlock t, string texte, double taille, Brush encre)
        {
            List<KeyValuePair<string, List<NoeudFormule>>> morceaux;
            try { morceaux = Formules.Lire(texte); }
            catch (ErreurFormule) { return; }
            t.Inlines.Clear();
            foreach (KeyValuePair<string, List<NoeudFormule>> m in morceaux)
                t.Inlines.Add(m.Value == null ? (System.Windows.Documents.Inline)new System.Windows.Documents.Run(m.Key) : RenduFormule(m.Value, taille, encre));
        }

        static System.Windows.Documents.Span RenduFormule(List<NoeudFormule> noeuds, double taille, Brush encre)
        {
            System.Windows.Documents.Span s = new System.Windows.Documents.Span();
            foreach (NoeudFormule n in noeuds)
            {
                if (n.Type == "t") s.Inlines.Add(new System.Windows.Documents.Run(n.Texte));
                else if (n.Type == "sup" || n.Type == "sub")
                {
                    System.Windows.Documents.Span e = RenduFormule(n.A, taille * 0.7, encre);
                    e.FontSize = taille * 0.7;
                    e.BaselineAlignment = n.Type == "sup" ? BaselineAlignment.TextTop : BaselineAlignment.Subscript;
                    s.Inlines.Add(e);
                }
                else if (n.Type == "frac")
                {
                    StackPanel p = new StackPanel { Margin = new Thickness(2, 0, 2, 0) };
                    foreach (List<NoeudFormule> partie in new[] { n.A, n.B })
                    {
                        TextBlock tb = new TextBlock { FontSize = taille * 0.8, Foreground = encre, HorizontalAlignment = HorizontalAlignment.Center };
                        tb.Inlines.Add(RenduFormule(partie, taille * 0.8, encre));
                        p.Children.Add(tb);
                        if (partie == n.A) p.Children.Add(new Border { Height = Math.Max(1, Math.Round(taille / 15)), Background = encre, Margin = new Thickness(0, 1, 0, 1) });
                    }
                    s.Inlines.Add(new System.Windows.Documents.InlineUIContainer(p) { BaselineAlignment = BaselineAlignment.Center });
                }
                else if (n.Type == "sqrt")
                {
                    s.Inlines.Add(new System.Windows.Documents.Run("√"));
                    System.Windows.Documents.Span dedans = RenduFormule(n.A, taille, encre);
                    dedans.TextDecorations = TextDecorations.OverLine;
                    s.Inlines.Add(dedans);
                }
            }
            return s;
        }

        public static TextBlock Titre(string texte, double taille = 30, Brush couleur = null)
        {
            TextBlock t = T(texte, taille, couleur, true);
            t.FontFamily = Titres;
            t.LineHeight = taille * 1.12;
            t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            return t;
        }

        public static Button Bouton(string texte, Action clic, string style = null)
        {
            Button b = new Button { Content = texte };
            if (style != null) b.Style = (Style)Styles[style];
            b.Click += (s, e) => clic();
            return b;
        }

        public static Button Icone(string glyphe, string nom, Action clic, string style = "Icone")
        {
            Button b = Bouton(glyphe, clic, style);
            b.ToolTip = Formules.Lineaire(nom);
            AutomationProperties.SetName(b, nom);
            return b;
        }

        public static TextBlock Glyphe(string g, double taille, Brush couleur) { return new TextBlock { Text = g, FontFamily = Icones, FontSize = taille, Foreground = couleur, VerticalAlignment = VerticalAlignment.Center }; }

        public static RadioButton Puce(string texte, string groupe, bool coche, Action choisi)
        {
            RadioButton r = new RadioButton { Content = texte, GroupName = groupe, IsChecked = coche, Style = (Style)Styles["Puce"] };
            r.Checked += (s, e) => choisi();
            return r;
        }

        public static CheckBox Case(object contenu, bool coche, string style, Action<CheckBox> clic)
        {
            CheckBox c = new CheckBox { Content = contenu, IsChecked = coche };
            if (style != null) c.Style = (Style)Styles[style];
            c.Click += (s, e) => clic(c);
            return c;
        }

        public static TextBox Champ(string aide, string valeur = "", double largeur = double.NaN) { return new TextBox { Tag = aide, Text = valeur, Width = largeur }; }

        public static T Marge<T>(this T e, double g, double h, double d, double b) where T : FrameworkElement { e.Margin = new Thickness(g, h, d, b); return e; }
        public static T Haut<T>(this T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Top; return e; }
        public static T Gauche<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }

        public static StackPanel Pile(params UIElement[] enfants) { return Remplir(new StackPanel(), enfants); }
        public static StackPanel Rang(params UIElement[] enfants) { return Remplir(new StackPanel { Orientation = Orientation.Horizontal }, enfants); }
        public static WrapPanel Suite(params UIElement[] enfants) { return Remplir(new WrapPanel(), enfants); }
        static T Remplir<T>(T p, UIElement[] enfants) where T : Panel { foreach (UIElement e in enfants) p.Children.Add(e); return p; }

        /// <summary>Colonnes : un nombre positif est une part de la place, 0 prend la taille du contenu.</summary>
        public static Grid Colonnes(double[] parts, params UIElement[] enfants)
        {
            Grid g = new Grid();
            for (int i = 0; i < parts.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = parts[i] == 0 ? GridLength.Auto : new GridLength(parts[i], GridUnitType.Star) });
                Grid.SetColumn(enfants[i], i);
                g.Children.Add(enfants[i]);
            }
            return g;
        }

        public static Grid Dessus(params UIElement[] enfants) { return Remplir(new Grid(), enfants); }

        public static Border Panneau(UIElement contenu, double bord = 24, Brush fond = null)
        {
            return new Border { Background = fond ?? Carte, CornerRadius = new CornerRadius(22), Padding = new Thickness(bord), Child = contenu };
        }

        /// <summary>Le grand panneau de la couleur principale, avec une lueur plus claire dans un coin.</summary>
        public static Border Electrique(UIElement contenu)
        {
            RadialGradientBrush f = new RadialGradientBrush { Center = new Point(0.95, 0), GradientOrigin = new Point(0.95, 0), RadiusX = 0.95, RadiusY = 1.5 };
            f.GradientStops.Add(new GradientStop(el1, 0));
            f.GradientStops.Add(new GradientStop(el2, 0.5));
            f.GradientStops.Add(new GradientStop(el3, 1));
            return Panneau(contenu, 28, f);
        }

        public static Effect Lueur(Brush b, double rayon) { return new DropShadowEffect { Color = ((SolidColorBrush)b).Color, BlurRadius = rayon, ShadowDepth = 0, Opacity = 0.75 }; }

        public static bool Anime { get { return SystemParameters.ClientAreaAnimation; } }

        /// <summary>Fait apparaître un élément en le glissant légèrement vers le haut.</summary>
        public static void Entrer(FrameworkElement e, double depuis = 14)
        {
            if (!Anime) return;
            TranslateTransform t = new TranslateTransform();
            e.RenderTransform = t;
            CubicEase c = new CubicEase { EasingMode = EasingMode.EaseOut };
            t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(depuis, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = c });
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
        }

        /// <summary>Un petit panneau flottant accroché à un élément.</summary>
        public static Popup Flottant(UIElement ancre, UIElement contenu)
        {
            Border b = Panneau(contenu, 14);
            b.BorderBrush = Trait; b.BorderThickness = new Thickness(1);
            b.Resources.MergedDictionaries.Add(Styles);
            TextElementPolice(b);
            return new Popup { PlacementTarget = ancre, Placement = PlacementMode.Bottom, VerticalOffset = 6, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, Child = b };
        }

        static void TextElementPolice(FrameworkElement e) { e.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, Texte); }

        /// <summary>Un calendrier du mois. Les jours passés ne se choisissent pas.</summary>
        public static UIElement Calendrier(DateTime choisi, Action<DateTime> choisir)
        {
            StackPanel p = new StackPanel { Width = 294 };
            DateTime mois = new DateTime(choisi.Year, choisi.Month, 1);
            Action dessiner = null;
            dessiner = () =>
            {
                p.Children.Clear();
                string nom = mois.ToString("MMMM yyyy", Temps.Fr);
                Button avant = Icone("", "Mois précédent", () => { mois = mois.AddMonths(-1); dessiner(); });
                avant.IsEnabled = mois > DateTime.Today;
                p.Children.Add(Colonnes(new double[] { 1, 0, 0 }, T(char.ToUpper(nom[0]) + nom.Substring(1), 15, null, true).Marge(8, 0, 0, 0), avant, Icone("", "Mois suivant", () => { mois = mois.AddMonths(1); dessiner(); })));
                UniformGrid g = new UniformGrid { Columns = 7, Margin = new Thickness(0, 6, 0, 0) };
                foreach (string j in new[] { "L", "M", "M", "J", "V", "S", "D" }) { TextBlock t = T(j, 12, Gris); t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(0, 4, 0, 4); g.Children.Add(t); }
                for (int i = 1; i < Temps.Numero(mois); i++) g.Children.Add(new Border());
                for (DateTime d = mois; d.Month == mois.Month; d = d.AddDays(1))
                {
                    DateTime x = d;
                    Button b = Icone(d.Day.ToString(), d.ToString("dddd d MMMM", Temps.Fr), () => choisir(x), d == choisi ? "IconeForte" : "Icone");
                    b.FontFamily = Texte; b.FontSize = 14; b.ToolTip = null;
                    if (d != choisi) b.Foreground = Encre;
                    if (d < DateTime.Today) { b.IsEnabled = false; b.Opacity = 0.3; }
                    g.Children.Add(b);
                }
                p.Children.Add(g);
            };
            dessiner();
            return p;
        }
    }

    /// <summary>Un anneau de progression.</summary>
    class Anneau : FrameworkElement
    {
        public static readonly DependencyProperty PartProperty = DependencyProperty.Register("Part", typeof(double), typeof(Anneau), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Part { get { return (double)GetValue(PartProperty); } set { SetValue(PartProperty, value); } }
        public double Epaisseur = 12;
        public Brush Piste = Ui.Creux, Plein = Ui.Jaune;

        public Anneau(double taille, double part) { Width = Height = taille; Part = part; }

        protected override void OnRender(DrawingContext d)
        {
            double r = (ActualWidth - Epaisseur) / 2, c = ActualWidth / 2, p = Math.Max(0, Math.Min(1, Part));
            if (r <= 0) return;
            d.DrawEllipse(null, new Pen(Piste, Epaisseur), new Point(c, c), r, r);
            Pen plume = new Pen(Plein, Epaisseur) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (p >= 0.999) { d.DrawEllipse(null, plume, new Point(c, c), r, r); return; }
            if (p <= 0.001) return;
            double a = 2 * Math.PI * p;
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext x = g.Open())
            {
                x.BeginFigure(new Point(c, c - r), false, false);
                x.ArcTo(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new Size(r, r), 0, p > 0.5, SweepDirection.Clockwise, true, false);
            }
            d.DrawGeometry(null, plume, g);
        }
    }

    /// <summary>Demande un code (professeur, administrateur). Les caractères ne s'affichent pas.</summary>
    class DemandeCode : Window
    {
        string code;

        DemandeCode(Window parent, string titre, string texte)
        {
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; Title = titre; FontFamily = Ui.Texte; Width = 460; SizeToContent = SizeToContent.Height;
            if (parent != null && parent.IsVisible) { Owner = parent; WindowStartupLocation = WindowStartupLocation.CenterOwner; } else WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Resources.MergedDictionaries.Add(Ui.Styles);
            PasswordBox champ = new PasswordBox { FontSize = 18, Padding = new Thickness(12, 8, 12, 8), Background = Ui.Creux, Foreground = Ui.Encre, BorderThickness = new Thickness(0), CaretBrush = Ui.Encre };
            Action valider = () => { code = champ.Password; Close(); };
            champ.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) valider(); };
            WrapPanel boutons = Ui.Suite(Ui.Bouton("Valider", valider, "Fort").Marge(0, 0, 8, 0), Ui.Bouton("Annuler", Close));
            Border b = Ui.Panneau(Ui.Pile(Ui.Titre(titre, 24), Ui.T(texte, 15, Ui.Gris).Marge(0, 8, 0, 16), champ, boutons.Marge(0, 18, 0, 0)), 28).Marge(20, 20, 20, 20);
            b.BorderBrush = Ui.Trait; b.BorderThickness = new Thickness(1);
            b.Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 4, Opacity = 0.45 };
            Content = b;
            PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
            Loaded += (s, e) => { Ui.Entrer(b); champ.Focus(); };
        }

        /// <summary>Le code tapé, ou null si on annule.</summary>
        public static string Demander(Window parent, string titre, string texte)
        {
            DemandeCode d = new DemandeCode(parent, titre, texte);
            d.ShowDialog();
            return d.code;
        }

        public static string Empreinte(string code)
        {
            using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes("relais:" + code))).Replace("-", "");
        }
    }

    /// <summary>Remplace les boîtes de message grises de Windows.</summary>
    class Question : Window
    {
        int reponse = -1;

        Question(Window parent, string titre, string texte, string[] choix)
        {
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; Topmost = parent == null; Title = titre; FontFamily = Ui.Texte;
            Width = 460; SizeToContent = SizeToContent.Height;
            if (parent != null && parent.IsVisible) { Owner = parent; WindowStartupLocation = WindowStartupLocation.CenterOwner; } else WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Resources.MergedDictionaries.Add(Ui.Styles);
            WrapPanel boutons = new WrapPanel();
            for (int i = 0; i < choix.Length; i++) { int n = i; boutons.Children.Add(Ui.Bouton(choix[i], () => { reponse = n; Close(); }, i == 0 ? "Fort" : null).Marge(0, 0, 8, 8)); }
            Border b = Ui.Panneau(Ui.Pile(Ui.Titre(titre, 24), Ui.T(texte, 15, Ui.Gris).Marge(0, 8, 0, 22), boutons), 28).Marge(20, 20, 20, 20);
            b.BorderBrush = Ui.Trait; b.BorderThickness = new Thickness(1);
            b.Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 4, Opacity = 0.45 };
            Content = b;
            PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
            Loaded += (s, e) => Ui.Entrer(b);
        }

        /// <summary>Renvoie le numéro du choix, ou -1 si on ferme sans répondre.</summary>
        public static int Poser(Window parent, string titre, string texte, params string[] choix)
        {
            Question q = new Question(parent, titre, texte, choix);
            q.ShowDialog();
            return q.reponse;
        }
    }
}
