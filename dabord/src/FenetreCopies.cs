using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dabord
{
    // Corriger de vraies copies, écrites à la main, pour n'importe quel devoir du professeur (correcteur/copies.py).
    // Trois gestes : décrire son devoir (questions et bonnes réponses), donner les photos des copies, puis vérifier
    // ce que l'IA a lu, la photo à côté. Rien n'est rendu aux élèves avant cette vérification.
    partial class Fenetre
    {
        string devoirEcrit;                     // le fichier du devoir choisi (evaluations/*.json)
        Dictionary<string, object> devoirNeuf;  // le devoir en cours d'écriture, null si l'éditeur est fermé
        List<Dictionary<string, object>> devoirLignes;
        int pagesParCopie = 1;
        string copieChoisie;

        static string Guillemets(string s) { return "\"" + s + "\""; }

        static string DossierDuDevoir(string fichier) { return Path.Combine(Correcteur.Resultats, Path.GetFileNameWithoutExtension(fichier)); }

        static bool Vrai(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is bool && (bool)v; }

        static string Maj(string s) { return s == "" ? "" : char.ToUpper(s[0], Temps.Fr) + s.Substring(1); }

        static Dictionary<string, object> LigneVide(string repere)
        {
            return new Dictionary<string, object> { { "repere", repere }, { "texte", "" }, { "bonne", "" }, { "points", "1" }, { "notion", "" }, { "exacte", false } };
        }

        /// <summary>Le panneau principal de l'onglet Corriger : les copies écrites à la main.</summary>
        FrameworkElement PanneauCopies()
        {
            if (devoirNeuf != null) return EditeurDevoir();
            List<string> devoirs = Correcteur.Devoirs();
            if (devoirEcrit == null || !devoirs.Contains(devoirEcrit))
                devoirEcrit = devoirs.FirstOrDefault(f => classeChoisie != null && Path.GetFileNameWithoutExtension(f) == Path.GetFileName(classeChoisie)) ?? devoirs.FirstOrDefault();

            StackPanel s = Ui.Pile(Sous("Corriger des copies écrites à la main").Marge(0, 0, 0, 4),
                Ui.T("Gardez votre devoir comme il est. Montrez les copies à la caméra : l'IA les lit sur ce PC, sans Internet, et vous vérifiez.", 14.5, Ui.Gris).Marge(0, 0, 0, 18));

            WrapPanel choix = Ui.Suite();
            foreach (string f in devoirs)
            {
                string ici = f;
                Dictionary<string, object> d = LireJson(f);
                if (d == null) continue;
                string classe = Texte(d, "classe");
                choix.Children.Add(Ui.Puce((classe == "" ? "" : classe + " · ") + Texte(d, "titre"), "devoirecrit", f == devoirEcrit, () =>
                {
                    devoirEcrit = ici; copieChoisie = null;
                    if (File.Exists(Path.Combine(DossierDuDevoir(ici), "resultats.json"))) classeChoisie = DossierDuDevoir(ici);
                    Dessiner();
                }).Marge(0, 0, 8, 8));
            }
            choix.Children.Add(Ui.Bouton("Nouveau devoir", () => OuvrirDevoir(null), devoirs.Count == 0 ? "Fort" : null).Marge(0, 0, 8, 8));
            if (devoirEcrit != null) choix.Children.Add(Ui.Bouton("Modifier ce devoir", () => OuvrirDevoir(devoirEcrit), "Lien"));
            s.Children.Add(Etape(1, "Votre devoir", "Donnez vos questions, vos bonnes réponses et la notion de chaque question. Une seule fois par devoir.", choix));

            WrapPanel pages = Ui.Suite();
            foreach (int n in new[] { 1, 2, 3, 4 })
            {
                int ici = n;
                pages.Children.Add(Ui.Puce(n + (n == 1 ? " page par copie" : " pages"), "pagescopie", pagesParCopie == n, () => pagesParCopie = ici).Marge(0, 0, 8, 0));
            }
            s.Children.Add(Etape(2, "Combien de pages par copie ?", "Les copies normales des élèves, sans feuille spéciale. L'élève écrit son numéro en haut (N° 12).", pages));

            Button lire = pret == 0 ? Ui.Bouton("Préparer le correcteur", PreparerCorrecteur, "Fort") : Ui.Bouton("Montrer les copies à la caméra", CopiesCamera, "Fort");
            bool possible = !occupe && pret >= 0 && (pret == 0 || (devoirEcrit != null && Correcteur.IaPresente));
            lire.IsEnabled = possible;
            WrapPanel facons = Ui.Suite(lire.Marge(0, 0, 10, 0));
            if (pret != 0) { Button fichiers = Ui.Bouton("Choisir des photos", LirePhotos); fichiers.IsEnabled = possible; facons.Children.Add(fichiers); }
            s.Children.Add(Etape(3, "Montrez les copies, puis vérifiez", Correcteur.IaPresente ? "Chaque page est prise toute seule quand elle ne bouge plus. Échap pour finir : l'IA lit alors les copies, environ une minute par page. Vous pouvez arrêter et reprendre : ce qui est lu est gardé."
                : "L'IA de lecture n'est pas installée sur ce PC (voir le guide, partie « Copies écrites à la main »).", facons));
            StackPanel tout = Ui.Pile(Ui.Panneau(s));
            if (devoirEcrit != null && File.Exists(Path.Combine(DossierDuDevoir(devoirEcrit), "copies.json")))
                tout.Children.Add(VerifierCopies(devoirEcrit).Marge(0, 16, 0, 0));
            return tout;
        }

        void LirePhotos()
        {
            Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Title = "Les photos des copies (choisissez-les toutes)", Filter = "Photos|*.jpg;*.jpeg;*.png;*.webp;*.bmp", Multiselect = true };
            if (o.ShowDialog(this) != true || o.FileNames.Length == 0) return;
            bool ajouter;
            if (DejaLues(out ajouter)) LireCopies(o.FileNames, null, ajouter);
        }

        /// <summary>
        /// Le professeur montre ses copies à la webcam : chaque page est prise toute seule, puis l'IA lit tout.
        /// Les pages sont gardées : on peut s'arrêter et ajouter des copies plus tard.
        /// </summary>
        void CopiesCamera()
        {
            string prises = Path.Combine(DossierDuDevoir(devoirEcrit), "pages-camera");
            bool ajouter;
            if (!DejaLues(out ajouter)) return;
            LireCopies(null, prises, ajouter);
        }

        /// <summary>S'il y a déjà des copies lues pour ce devoir : en ajouter, ou recommencer ? Faux si le professeur annule.</summary>
        bool DejaLues(out bool ajouter)
        {
            ajouter = true;
            Dictionary<string, object> d = LireJson(Path.Combine(DossierDuDevoir(devoirEcrit), "copies.json"));
            object l;
            System.Collections.ICollection copies = d != null && d.TryGetValue("copies", out l) ? l as System.Collections.ICollection : null;
            if (copies == null || copies.Count == 0) return true;
            int r = Question.Poser(this, "Copies déjà lues", copies.Count + (copies.Count > 1 ? " copies sont déjà lues" : " copie est déjà lue") + " pour ce devoir. Voulez-vous en ajouter d'autres, ou recommencer à zéro ? Si vous recommencez, l'ancien travail reste dans le dossier.", "Ajouter", "Recommencer", "Annuler");
            ajouter = r == 0;
            string prises = Path.Combine(DossierDuDevoir(devoirEcrit), "pages-camera"); // sinon les anciennes pages reviendraient à la prochaine caméra
            if (r == 1 && Directory.Exists(prises)) Directory.Move(prises, prises + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            return r == 0 || r == 1;
        }

        /// <summary>L'IA lit les photos choisies, ou celles que la caméra vient de prendre dans le dossier « prises ».</summary>
        void LireCopies(string[] photos, string prises, bool ajouter)
        {
            string devoir = devoirEcrit, dossier = DossierDuDevoir(devoir), liste = Path.Combine(Path.GetTempPath(), "relais-photos-" + Guid.NewGuid().ToString("N") + ".txt");
            int pages = pagesParCopie;
            Travailler(prises == null ? "Je prépare la lecture…" : "La caméra s'ouvre. Montrez les copies une par une. Échap pour finir.", e =>
            {
                try
                {
                    if (prises != null)
                    {
                        Correcteur.Script("camera_copies.py --sortie " + Guillemets(prises) + " --pages " + pages, -1);
                        photos = Directory.Exists(prises) ? Directory.GetFiles(prises, "page-*.jpg").OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];
                        if (photos.Length == 0) return "!Aucune page prise. Tenez la copie face à la caméra, bien éclairée et sans bouger. La touche Espace la prend tout de suite.";
                    }
                    File.WriteAllLines(liste, photos, new UTF8Encoding(false));
                    string dernier = "";
                    int code = Correcteur.Lancer(Correcteur.Python, "copies.py lire --evaluation " + Guillemets(devoir) + " --photos " + Guillemets(liste) + " --pages " + pages + (ajouter ? " --ajouter" : ""), l => { dernier = l; e(l); }, -1);
                    return code == 0 ? dernier + " Comparez avec la photo, puis validez chaque copie." : "!" + (dernier == "" ? "La lecture s'est arrêtée." : dernier);
                }
                finally { File.Delete(liste); }
            }, () => { if (!travailErreur) { classeChoisie = dossier; copieChoisie = null; } });
        }

        static BitmapImage Photographie(string fichier, int largeur)
        {
            try
            {
                BitmapImage i = new BitmapImage();
                i.BeginInit();
                i.CacheOption = BitmapCacheOption.OnLoad; // le fichier n'est pas gardé ouvert
                i.DecodePixelWidth = largeur;
                i.UriSource = new Uri(fichier);
                i.EndInit();
                i.Freeze();
                return i;
            }
            catch (IOException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        /// <summary>Enregistre les corrections du professeur, refait les notes, puis fait la suite.</summary>
        void EnregistrerCopies(string devoir, Dictionary<string, object> lecture, string message, Action fin)
        {
            string dossier = DossierDuDevoir(devoir);
            EcrireJson(Path.Combine(dossier, "copies.json"), lecture);
            Travailler("Je refais les notes…", e =>
            {
                Correcteur.Script("copies.py noter --evaluation " + Guillemets(devoir) + " --dossier " + Guillemets(dossier), 60000);
                return message;
            }, () => { if (!travailErreur) { classeChoisie = dossier; if (fin != null) fin(); } });
        }

        /// <summary>Ce que l'IA a lu, copie par copie, avec la photo à côté. Le professeur corrige et valide.</summary>
        FrameworkElement VerifierCopies(string devoir)
        {
            string dossier = DossierDuDevoir(devoir);
            Dictionary<string, object> sujet = LireJson(devoir), lecture = LireJson(Path.Combine(dossier, "copies.json"));
            if (sujet == null || lecture == null) return Ui.Panneau(Ui.T("Les copies lues sont illisibles.", 15, Ui.Alerte));
            List<Dictionary<string, object>> copies = Liste(lecture["copies"]).Select(x => Dico(x)).ToList();
            if (copies.Count == 0) return Ui.Panneau(Ui.T("Aucune copie lue.", 15, Ui.Gris));
            Dictionary<string, object> ici = copies.FirstOrDefault(c => Texte(c, "photos") == copieChoisie) ?? copies.FirstOrDefault(c => !Vrai(c, "valide")) ?? copies[0];
            copieChoisie = Texte(ici, "photos");
            bool validee = Vrai(ici, "valide");
            int reste = copies.Count(c => !Vrai(c, "valide"));

            StackPanel p = Ui.Pile(Sous("Vérifiez ce que l'IA a lu").Marge(0, 0, 0, 4),
                Ui.T(reste == 0 ? "Toutes les copies sont validées. Vous pouvez préparer les rattrapages."
                    : reste + (reste > 1 ? " copies attendent" : " copie attend") + " votre validation. Regardez surtout les réponses signalées.", 14.5, Ui.Gris).Marge(0, 0, 0, 12));
            WrapPanel nums = Ui.Suite();
            foreach (Dictionary<string, object> c in copies)
            {
                string id = Texte(c, "photos");
                nums.Children.Add(Ui.Puce("N° " + Texte(c, "numero") + (Vrai(c, "valide") ? "  ✓" : ""), "copielue", c == ici, () => { copieChoisie = id; Dessiner(); }).Marge(0, 0, 8, 8));
            }
            p.Children.Add(nums);

            // À gauche, la photo ; à droite, les réponses.
            StackPanel photos = Ui.Pile();
            foreach (object o in Liste(ici["images"]))
            {
                string f = Path.Combine(dossier, Convert.ToString(o).Replace('/', '\\'));
                BitmapImage img = Photographie(f, 900);
                if (img == null) { photos.Children.Add(Ui.T("Photo introuvable.", 14, Ui.Gris)); continue; }
                Image vue = new Image { Source = img, Stretch = Stretch.Uniform, ToolTip = "Cliquez pour agrandir", Cursor = System.Windows.Input.Cursors.Hand };
                vue.MouseLeftButtonUp += (s, e) => Montrer(f);
                photos.Children.Add(new Border { Child = vue, BorderBrush = Ui.Trait, BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, 0, 10) });
            }

            TextBox numero = Ui.Champ("", Texte(ici, "numero"), 90);
            numero.Background = Ui.Creux;
            numero.TextChanged += (s, e) => { int n; ici["numero"] = int.TryParse(numero.Text.Trim(), out n) ? n.ToString("000") : numero.Text.Trim(); };
            StackPanel droite = Ui.Pile(Ui.Rang(Ui.T("Élève n°", 16, null, true).Marge(0, 8, 10, 0), numero,
                Ui.T(Vrai(ici, "numero_lu") || validee ? "" : "Numéro non lu : écrivez-le.", 13.5, Ui.Alerte).Marge(12, 10, 0, 0)).Marge(0, 0, 0, 12));
            Dictionary<string, Dictionary<string, object>> questions = Liste(sujet["questions"]).Select(x => Dico(x)).ToDictionary(q => Texte(q, "repere"));
            int groupe = 0;
            foreach (Dictionary<string, object> r in Liste(ici["reponses"]).Select(x => Dico(x)))
            {
                Dictionary<string, object> rep = r, q;
                if (!questions.TryGetValue(Texte(r, "repere"), out q)) continue;
                bool juste = Vrai(r, "juste"), doute = Texte(r, "doute") != "" && !validee;
                string g = "jugement" + (++groupe);
                TextBlock signal = Ui.T(doute ? Maj(Texte(r, "doute")) + "." : "", 13, Ui.Alerte, true);
                signal.TextWrapping = TextWrapping.Wrap;
                Action<bool> juger = v => { rep["par"] = "professeur"; rep["juste"] = v; rep["doute"] = ""; signal.Text = ""; };
                RadioButton oui = Ui.Puce("Juste", g, juste, () => juger(true)), non = Ui.Puce("Faux", g, !juste, () => juger(false));
                TextBox lu = Ui.Champ("rien de lu", Texte(r, "lu"));
                lu.BorderBrush = Ui.Trait; lu.BorderThickness = new Thickness(2);
                lu.TextChanged += (s, e) =>
                {
                    rep["lu"] = lu.Text; rep["par"] = "relu"; rep["doute"] = "";
                    signal.Text = "Sera comparé au corrigé quand vous validez."; signal.Foreground = Ui.Gris;
                };
                StackPanel bloc = Ui.Pile(Ui.Colonnes(new double[] { 1, 0 }, Ui.T(Texte(q, "repere") + ".  " + Texte(q, "texte"), 14.5, null, true), Ui.T(Texte(q, "points") + " pt", 13, Ui.Gris).Marge(10, 0, 0, 0)),
                    Ui.T("Corrigé : " + Texte(q, "bonne"), 13.5, Ui.Gris).Marge(0, 2, 0, 6),
                    Ui.Colonnes(new double[] { 1, 0, 0 }, lu, oui.Marge(8, 0, 0, 0), non.Marge(6, 0, 0, 0)));
                string passage = Texte(r, "passage");
                if (passage != "" && passage != Texte(r, "lu")) bloc.Children.Add(Ui.T("Lu en entier : " + passage, 12.5, Ui.Gris).Marge(0, 4, 0, 0));
                bloc.Children.Add(signal.Marge(0, 3, 0, 0));
                droite.Children.Add(new Border { Child = bloc, Background = doute ? Ui.Creux : null, CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 10, 14, 8), Margin = new Thickness(0, 0, 0, 8) });
            }
            Button valider = Ui.Bouton(validee ? "Enregistrer mes corrections" : "Valider cette copie", () =>
            {
                ici["valide"] = true;
                ici["numero_lu"] = true;
                Dictionary<string, object> suivante = copies.FirstOrDefault(c => !Vrai(c, "valide"));
                EnregistrerCopies(devoir, lecture, "Copie n° " + Texte(ici, "numero") + " validée.", () => { if (suivante != null) copieChoisie = Texte(suivante, "photos"); });
            }, reste > 0 ? "Fort" : null);
            valider.IsEnabled = !occupe;
            Button finir = Ui.Bouton("Préparer les rattrapages de la classe", () => FinirCopies(devoir, reste), reste == 0 ? "Fort" : null);
            finir.IsEnabled = !occupe;
            droite.Children.Add(Ui.Suite(valider.Marge(0, 0, 10, 8), finir.Marge(0, 0, 0, 8)).Marge(0, 8, 0, 0));
            p.Children.Add(Ui.Colonnes(new double[] { 1, 1.15 }, photos.Haut(), droite.Marge(20, 0, 0, 0).Haut()).Marge(0, 10, 0, 0));
            return Ui.Panneau(p);
        }

        void FinirCopies(string devoir, int reste)
        {
            if (reste > 0 && Question.Poser(this, "Des copies ne sont pas vérifiées", reste + (reste > 1 ? " copies n'ont" : " copie n'a") + " pas votre validation. Les notes et les causes peuvent être fausses pour ces élèves.", "Revenir vérifier", "Préparer quand même") != 1) return;
            string dossier = DossierDuDevoir(devoir);
            Dictionary<string, object> d = LireJson(devoir);
            string classe = d == null ? "" : Texte(d, "classe");
            Travailler("Je cherche la vraie cause des erreurs et je prépare les rattrapages…", e =>
            {
                Correcteur.Script("paquet.py --evaluation " + Guillemets(devoir) + " --resultats " + Guillemets(Path.Combine(dossier, "resultats.json")) + " --classe " + Guillemets(classe));
                return "Un rattrapage est prêt pour chaque élève (onglet Envoyer).";
            }, () => { if (!travailErreur) { classeChoisie = dossier; onglet = 0; } });
        }

        // ---------- Décrire son devoir

        void OuvrirDevoir(string fichier)
        {
            Dictionary<string, object> d = fichier == null ? null : LireJson(fichier);
            if (d == null)
            {
                devoirNeuf = new Dictionary<string, object> { { "titre", "" }, { "classe", "" }, { "niveau", "" }, { "base", "" } };
                devoirLignes = new List<Dictionary<string, object>> { LigneVide("1"), LigneVide("2"), LigneVide("3") };
            }
            else
            {
                devoirNeuf = new Dictionary<string, object> { { "id", Texte(d, "id") }, { "titre", Texte(d, "titre") }, { "classe", Texte(d, "classe") }, { "niveau", Texte(d, "niveau") }, { "base", Texte(d, "base") } };
                Dictionary<string, object> notions = Dico(d["notions"]);
                devoirLignes = Liste(d["questions"]).Select(x => new Dictionary<string, object>(Dico(x))).ToList();
                if (Texte(devoirNeuf, "base") == "") // matière libre : le professeur voit ses mots, pas un code
                    foreach (Dictionary<string, object> q in devoirLignes)
                        if (notions.ContainsKey(Texte(q, "notion"))) q["notion"] = Texte(Dico(notions[Texte(q, "notion")]), "nom");
            }
            Dessiner();
        }

        FrameworkElement EditeurDevoir()
        {
            string baseId = Texte(devoirNeuf, "base");
            Dictionary<string, object> sujet = baseId == "" ? null : LireJson(Path.Combine(Correcteur.Evaluations, baseId + ".json"));
            Dictionary<string, object> notions = sujet == null ? null : Dico(sujet["notions"]);
            Func<string, string, double, FrameworkElement> champ = (nom, cle, largeur) =>
            {
                TextBox t = Ui.Champ("", Texte(devoirNeuf, cle), largeur);
                t.Background = Ui.Creux;
                t.TextChanged += (s, e) => devoirNeuf[cle] = t.Text;
                return Ui.Pile(Ui.T(nom, 13.5, Ui.Gris).Marge(0, 0, 0, 4), t).Marge(0, 0, 14, 12);
            };
            StackPanel p = Ui.Pile(Sous(devoirNeuf.ContainsKey("id") ? "Modifier le devoir" : "Nouveau devoir").Marge(0, 0, 0, 14),
                Ui.Suite(champ("Titre du devoir", "titre", 360), champ("Classe", "classe", 130), champ("Niveau", "niveau", 100)));

            WrapPanel matieres = Ui.Suite();
            foreach (string f in Correcteur.Cartes())
            {
                string id = Path.GetFileNameWithoutExtension(f);
                Dictionary<string, object> c = LireJson(f);
                if (c != null) matieres.Children.Add(Ui.Puce(Texte(c, "titre"), "matiere", id == baseId, () => ChangerMatiere(id)).Marge(0, 0, 8, 8));
            }
            matieres.Children.Add(Ui.Puce("Autre matière", "matiere", baseId == "", () => ChangerMatiere("")).Marge(0, 0, 8, 8));
            p.Children.Add(Ui.T("Sur quoi porte le devoir ?", 15, null, true).Marge(0, 4, 0, 6));
            p.Children.Add(matieres);
            p.Children.Add(Ui.T(baseId == "" ? "Pour une autre matière, écrivez vous-même la notion de chaque question. Relais note et repère les notions fragiles, mais ne remonte pas aux années d'avant."
                : "Relais connaît les liens entre ces notions : il peut remonter jusqu'à la vraie cause des erreurs.", 13.5, Ui.Gris).Marge(0, 0, 0, 14));

            Button photo = Ui.Bouton("Remplir les questions depuis la photo du sujet", RemplirDepuisPhoto);
            photo.IsEnabled = !occupe && pret == 1 && Correcteur.IaPresente;
            p.Children.Add(Ui.Colonnes(new double[] { 1, 0 }, Ui.T("Les questions", 17, null, true).Marge(0, 8, 0, 0), photo).Marge(0, 0, 0, 8));

            foreach (Dictionary<string, object> ligne in devoirLignes)
            {
                Dictionary<string, object> q = ligne;
                Func<string, string, double, TextBox> zone = (aide, cle, largeur) =>
                {
                    TextBox t = Ui.Champ(aide, Texte(q, cle), largeur);
                    t.BorderBrush = Ui.Trait; t.BorderThickness = new Thickness(2);
                    t.ToolTip = aide;
                    t.TextChanged += (s, e) => q[cle] = t.Text;
                    return t;
                };
                FrameworkElement notion;
                if (notions == null) notion = zone("Notion (ex. : accord du verbe)", "notion", 300);
                else
                {
                    string n = Texte(q, "notion");
                    Dictionary<string, object> info = notions.ContainsKey(n) ? Dico(notions[n]) : null;
                    notion = Ui.Bouton(info == null ? "Choisir la notion" : Formules.Lineaire(Texte(info, "nom")) + " (" + Texte(info, "classe") + ")", () =>
                    {
                        string[] ids = notions.Keys.ToArray();
                        int r = Question.Poser(this, "La notion de la question " + Texte(q, "repere"), Texte(q, "texte"),
                            ids.Select(x => Formules.Lineaire(Texte(Dico(notions[x]), "nom")) + " (" + Texte(Dico(notions[x]), "classe") + ")").ToArray());
                        if (r >= 0) { q["notion"] = ids[r]; Dessiner(); }
                    });
                }
                bool exacte = Vrai(q, "exacte");
                Button forme = Ui.Bouton(exacte ? "Forme exacte demandée" : "Toute forme égale acceptée", () => { q["exacte"] = !exacte; Dessiner(); }, "Lien");
                forme.ToolTip = "« Forme exacte » : 6/9 est refusé si le corrigé dit 2/3. Utile pour « Simplifie ».";
                Button retirer = Ui.Bouton("Retirer", () => { devoirLignes.Remove(q); Dessiner(); }, "Lien");
                p.Children.Add(new Border
                {
                    Background = Ui.Creux, CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 12, 14, 6), Margin = new Thickness(0, 0, 0, 10),
                    Child = Ui.Pile(Ui.Colonnes(new double[] { 0, 1, 0, 0 }, zone("N°", "repere", 64), zone("Énoncé (facultatif)", "texte", double.NaN).Marge(8, 0, 8, 0), zone("Bonne réponse", "bonne", 190), zone("Points", "points", 64).Marge(8, 0, 0, 0)),
                        Ui.Suite(notion.Marge(0, 0, 12, 0), forme.Marge(0, 0, 12, 0), retirer).Marge(0, 8, 0, 0))
                });
            }
            Button ajouter = Ui.Bouton("Ajouter une question", () =>
            {
                int n;
                devoirLignes.Add(LigneVide(devoirLignes.Count > 0 && int.TryParse(Texte(devoirLignes[devoirLignes.Count - 1], "repere"), out n) ? (n + 1).ToString() : ""));
                Dessiner();
            });
            Button enregistrer = Ui.Bouton("Enregistrer le devoir", EnregistrerDevoir, "Fort");
            enregistrer.IsEnabled = !occupe && pret == 1;
            p.Children.Add(Ui.T("Dans l'ordre : le numéro comme sur le devoir (1, 2a, 2b), l'énoncé, la bonne réponse (un nombre, une fraction, une liste 1/4 ; 1/2, un mot), les points. Plusieurs écritures justes : séparez-les par |.", 13, Ui.Gris).Marge(0, 2, 0, 12));
            p.Children.Add(Ui.Suite(ajouter.Marge(0, 0, 10, 8), enregistrer.Marge(0, 0, 10, 8), Ui.Bouton("Annuler", () => { devoirNeuf = null; Dessiner(); }, "Lien")));
            return Ui.Panneau(p);
        }

        void ChangerMatiere(string id)
        {
            if (Texte(devoirNeuf, "base") == id) return;
            devoirNeuf["base"] = id;
            foreach (Dictionary<string, object> q in devoirLignes) q["notion"] = ""; // les notions d'une matière n'ont pas de sens dans l'autre
            Dessiner();
        }

        void RemplirDepuisPhoto()
        {
            Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Title = "La photo du sujet", Filter = "Photos|*.jpg;*.jpeg;*.png;*.webp;*.bmp" };
            if (o.ShowDialog(this) != true) return;
            object[] lues = null;
            Travailler("L'IA lit votre sujet sur ce PC (une à deux minutes)…", e =>
            {
                string l = Correcteur.Script("copies.py sujet --photo " + Guillemets(o.FileName), -1).LastOrDefault(x => x.StartsWith("QUESTIONS ", StringComparison.Ordinal));
                lues = l == null ? new object[0] : Liste(Json.DeserializeObject(l.Substring(10)));
                return lues.Length == 0 ? "!L'IA n'a pas trouvé de question sur cette photo. Écrivez-les à la main." : lues.Length + " questions lues. Relisez-les, puis donnez vos bonnes réponses.";
            }, () =>
            {
                if (travailErreur || lues == null || devoirNeuf == null) return;
                devoirLignes = lues.Select(x => { Dictionary<string, object> d = Dico(x), v = LigneVide(Texte(d, "repere")); v["texte"] = Texte(d, "texte"); return v; }).ToList();
            });
        }

        void EnregistrerDevoir()
        {
            Dictionary<string, object> d = new Dictionary<string, object>(devoirNeuf);
            d["questions"] = devoirLignes.ToArray();
            string temp = Path.Combine(Path.GetTempPath(), "relais-devoir-" + Guid.NewGuid().ToString("N") + ".json"), cree = null;
            EcrireJson(temp, d);
            Travailler("J'enregistre le devoir…", e =>
            {
                try
                {
                    string l = Correcteur.Script("copies.py creer --devoir " + Guillemets(temp), 60000).LastOrDefault(x => x.StartsWith("DEVOIR ", StringComparison.Ordinal));
                    cree = l == null ? null : l.Substring(7).Trim();
                    if (cree != null && File.Exists(Path.Combine(DossierDuDevoir(cree), "copies.json")))
                        Correcteur.Script("copies.py noter --evaluation " + Guillemets(cree) + " --dossier " + Guillemets(DossierDuDevoir(cree)), 60000);
                    return cree == null ? "!Le devoir n'a pas été enregistré." : "Devoir enregistré. Vous pouvez donner les photos des copies.";
                }
                finally { File.Delete(temp); }
            }, () => { if (!travailErreur) { devoirEcrit = Correcteur.Devoirs().FirstOrDefault(f => Path.GetFileName(f) == Path.GetFileName(cree)); devoirNeuf = null; } });
        }
    }
}
