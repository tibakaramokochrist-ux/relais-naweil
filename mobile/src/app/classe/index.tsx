// « Ma classe » (FenetreClasse.cs de Dabord-Relais) : en haut ce qu'il faut retenir (moyenne, copies,
// ce qui bloque vraiment), puis les onglets RÉSULTATS (En bref, Notions, Idées fausses, Élèves)
// et ACTIONS (Corriger, Devoirs et interro, Contrôle suivant, Envoyer).
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, Share, Text, View } from 'react-native';

import { appliquer, controleSuivant, devoir, interrogation, type BilanClasse, type EleveClasse } from '../../coeur/classe.ts';
import { lineaire } from '../../coeur/formules.ts';
import { QuestionEditable } from '../../composants/QuestionEditable.tsx';
import { codeEleve, jourCourt, useClasses } from '../../classes.ts';
import { RESSOURCES } from '../../donnees/index.ts';
import { useEtat } from '../../etat.tsx';
import { Barre, Bouton, Carte, Ecran, EnTete, Etiquette, Icone, JAUNE, NUIT, POLICE, Puce, Puces, Sous, Texte, Titre, useLarge, useTheme } from '../../ui.tsx';

const sur20 = (e: EleveClasse) => (e.note * 20) / e.sur;
const virgule = (x: number) => x.toFixed(1).replace('.', ',');

const ONGLETS = ['En bref', 'Notions', 'Idées fausses', 'Élèves', 'Corriger', 'Devoirs et interro', 'Contrôle suivant', 'Envoyer'];

export default function Classe() {
  const classes = useClasses();
  const { c } = useTheme();
  const large = useLarge();
  const [choix, setChoix] = useState(0);
  const [onglet, setOnglet] = useState(0);
  const b = classes[Math.min(choix, classes.length - 1)];
  const top = b.causes[0];

  const tuile = (haut: string, grand: string, petit: string, bas: string, jaune = false) => (
    <View style={{ flex: 1, minWidth: 140, backgroundColor: 'rgba(255,255,255,0.14)', borderRadius: 16, padding: 14, gap: 2 }}>
      <Text style={{ color: '#DCE3FF', fontSize: 12, fontFamily: POLICE.grasse, letterSpacing: 0.5 }}>{haut.toUpperCase()}</Text>
      <Text style={{ color: jaune ? JAUNE : '#FFFFFF', fontSize: jaune ? 20 : 34, fontFamily: POLICE.grasse }}>
        {grand}
        {petit ? <Text style={{ fontSize: 16, color: '#DCE3FF' }}> {petit}</Text> : null}
      </Text>
      <Text style={{ color: '#DCE3FF', fontSize: 13, fontFamily: POLICE.normale }}>{bas}</Text>
    </View>
  );

  return (
    <Ecran>
      <EnTete
        titre="Ma classe"
        sous="Corriger les copies, comprendre la vraie cause des erreurs, envoyer à chaque élève son rattrapage."
        droite={
          <Pressable accessibilityLabel="Réglages" onPress={() => router.push('/classe/reglages')} hitSlop={10}>
            <Icone nom="reglages" couleur={c.doux} />
          </Pressable>
        }
      />
      <Puces>
        {classes.map((x, i) => (
          <Puce key={x.id} titre={`${x.classe} · ${x.ev.titre}`} choisie={i === choix} onPress={() => setChoix(i)} />
        ))}
      </Puces>

      <View style={{ backgroundColor: c.heros, borderRadius: 22, padding: 16, gap: 12 }}>
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 8 }}>
          <Text style={{ color: '#FFFFFF', fontFamily: POLICE.grasse, fontSize: 16, flexShrink: 1 }}>
            {b.classe} · Contrôle « {b.ev.titre} »{b.date ? ` du ${jourCourt(b.date)}` : ''}
          </Text>
          {b.demo ? <Etiquette texte="Démonstration : élèves inventés" fond="rgba(255,255,255,0.22)" encre="#FFFFFF" /> : null}
        </View>
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 10 }}>
          {tuile('Moyenne de la classe', virgule(b.moyenne), '/20', 'à ce contrôle')}
          {tuile('Copies corrigées', String(b.eleves.length), '', `${b.sous10} élève${b.sous10 > 1 ? 's' : ''} sous 10/20`)}
          {large ? null : <View style={{ width: '100%', height: 0 }} />}
          {tuile('Ce qui bloque vraiment', top ? `${lineaire(top.nom)} (${top.classe})` : 'Rien de commun', '', top ? `${top.n} élève${top.n > 1 ? 's' : ''} bloquent sur cette notion de base` : 'Pas de lacune partagée', true)}
        </View>
        {b.aVerifier ? (
          <View style={{ backgroundColor: JAUNE, borderRadius: 12, paddingHorizontal: 12, paddingVertical: 6, alignSelf: 'flex-start' }}>
            <Text style={{ color: NUIT, fontFamily: POLICE.grasse, fontSize: 13 }}>
              {b.aVerifier} copie{b.aVerifier > 1 ? 's ont' : ' a'} une réponse peu lisible : à vérifier avant d'envoyer (onglet Élèves).
            </Text>
          </View>
        ) : null}
      </View>

      <View style={{ gap: 6 }}>
        <Sous style={{ fontFamily: POLICE.grasse, fontSize: 12 }}>RÉSULTATS</Sous>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
          {ONGLETS.slice(0, 4).map((o, i) => <Puce key={o} titre={i === 3 ? `Élèves (${b.eleves.length})` : o} choisie={onglet === i} onPress={() => setOnglet(i)} />)}
        </ScrollView>
        <Sous style={{ fontFamily: POLICE.grasse, fontSize: 12 }}>ACTIONS</Sous>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
          {ONGLETS.slice(4).map((o, i) => <Puce key={o} titre={o} choisie={onglet === i + 4} onPress={() => setOnglet(i + 4)} />)}
        </ScrollView>
      </View>

      {onglet === 0 ? <EnBref b={b} /> : null}
      {onglet === 1 ? <Notions b={b} /> : null}
      {onglet === 2 ? <IdeesFausses b={b} /> : null}
      {onglet === 3 ? <Eleves b={b} /> : null}
      {onglet === 4 ? <Corriger b={b} /> : null}
      {onglet === 5 ? <Devoirs b={b} /> : null}
      {onglet === 6 ? <ControleSuivant b={b} /> : null}
      {onglet === 7 ? <Envoyer b={b} /> : null}
    </Ecran>
  );
}

function EnBref({ b }: { b: BilanClasse }) {
  const sans = b.eleves.filter((e) => !e.cause).length;
  return (
    <Carte>
      <Titre>Ce qu'il faut faire en classe</Titre>
      {b.causes.slice(0, 3).map((x, i) => (
        <View key={x.notion} style={{ gap: 2 }}>
          <Texte gras>{i + 1}. Reprendre « {lineaire(x.nom)} » ({x.classe})</Texte>
          <Sous>C'est la vraie cause des erreurs pour {x.n} élève{x.n > 1 ? 's' : ''}. Le reprendre avec eux règle aussi les notions qui en dépendent.</Sous>
        </View>
      ))}
      {b.causes.length === 0 ? <Sous>Aucune lacune commune : la classe a compris l'essentiel.</Sous> : null}
      <Sous>{sans} élève{sans > 1 ? 's' : ''} sans lacune trouvée. Chaque élève reçoit son propre rattrapage (onglet Envoyer).</Sous>
      <Sous>Comment l'IA décide : elle compare, pour chaque élève, les explications possibles de ses réponses (une notion de base manquante, ou aucune) et garde la plus probable. Vous pouvez changer la cause d'un élève dans l'onglet Élèves.</Sous>
    </Carte>
  );
}

function Notions({ b }: { b: BilanClasse }) {
  const { c } = useTheme();
  return (
    <Carte>
      <Titre>Les notions de la classe</Titre>
      <Sous>Part des élèves pour qui la notion n'est pas acquise. « Cause » : c'est là que leurs erreurs commencent.</Sous>
      {b.notions.map((n) => {
        const part = n.fragiles / Math.max(1, b.eleves.length);
        return (
          <View key={n.id} style={{ gap: 4 }}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', gap: 8 }}>
              <Texte style={{ flex: 1 }}>{lineaire(n.nom)} <Sous>({n.classe})</Sous></Texte>
              <Texte gras>{Math.round(part * 100)} %</Texte>
            </View>
            <Barre part={part} couleur={part > 0.5 ? c.alerte : part > 0.25 ? c.moyen : c.ok} />
            {n.cause ? <Sous>Cause pour {n.cause} élève{n.cause > 1 ? 's' : ''}</Sous> : null}
          </View>
        );
      })}
    </Carte>
  );
}

function IdeesFausses({ b }: { b: BilanClasse }) {
  return (
    <Carte>
      <Titre>Les idées fausses repérées</Titre>
      <Sous>Chaque mauvaise réponse d'un QCM correspond à une erreur de raisonnement précise.</Sous>
      {b.erreurs.length === 0 ? <Sous>Aucune idée fausse repérée.</Sous> : null}
      {b.erreurs.map((x) => (
        <View key={x.code} style={{ gap: 2 }}>
          <Texte gras>{lineaire(x.texte)}</Texte>
          <Sous>{x.eleves} élève{x.eleves > 1 ? 's' : ''}, {x.fois} fois dans les copies</Sous>
        </View>
      ))}
    </Carte>
  );
}

function Eleves({ b }: { b: BilanClasse }) {
  const { c } = useTheme();
  const { etat } = useEtat();
  const [tri, setTri] = useState(0);
  const l = [...b.eleves].sort((x, y) =>
    tri === 1 ? sur20(x) - sur20(y) : tri === 2 ? (x.cause?.nom ?? '~').localeCompare(y.cause?.nom ?? '~') : x.numero.localeCompare(y.numero),
  );
  const montres = etat.prof.montres[b.id] ?? [];
  return (
    <View style={{ gap: 10 }}>
      <Puces>
        {['Par numéro', 'Notes les plus basses', 'Par cause'].map((t, i) => <Puce key={t} titre={t} choisie={tri === i} onPress={() => setTri(i)} />)}
      </Puces>
      {l.map((e) => (
        <Pressable key={e.numero} onPress={() => router.push({ pathname: '/classe/eleve', params: { classe: b.id, numero: e.numero } })}>
          <Carte style={{ gap: 6 }}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <Titre>Élève {e.numero}</Titre>
              <Text style={{ fontFamily: POLICE.grasse, fontSize: 22, color: sur20(e) < 10 ? c.alerte : c.texte }}>
                {virgule(sur20(e))}
                <Text style={{ fontSize: 14, color: c.doux }}>/20</Text>
              </Text>
            </View>
            <Sous>Note au contrôle « {b.ev.titre} »{b.date ? `, ${jourCourt(b.date)}` : ''}</Sous>
            <Texte>
              <Texte gras>Ce qui le bloque : </Texte>
              {e.cause ? `${lineaire(e.cause.nom)} (${e.cause.classe})` : 'rien de précis'}
              {e.cause && e.cause.par === 'ia' && !e.cause.certaine ? ' — piste à vérifier' : ''}
            </Texte>
            <View style={{ flexDirection: 'row', gap: 6, flexWrap: 'wrap' }}>
              {e.cause?.par === 'professeur' ? <Etiquette texte="Choisi par vous" fond={c.okClair} encre={c.ok} /> : null}
              {e.aVerifier.length ? <Etiquette texte={`${e.aVerifier.length} réponse(s) à vérifier`} fond={JAUNE} encre={NUIT} /> : null}
              {montres.includes(e.numero) ? <Etiquette texte="Code montré" fond={c.creux} encre={c.doux} /> : null}
            </View>
          </Carte>
        </Pressable>
      ))}
    </View>
  );
}

function Corriger({ b }: { b: BilanClasse }) {
  const etape = (n: number, titre: string, texte: string) => (
    <View style={{ flexDirection: 'row', gap: 12 }}>
      <View style={{ width: 32, height: 32, borderRadius: 16, backgroundColor: JAUNE, alignItems: 'center', justifyContent: 'center' }}>
        <Text style={{ fontFamily: POLICE.grasse, color: NUIT }}>{n}</Text>
      </View>
      <View style={{ flex: 1, gap: 2 }}>
        <Texte gras>{titre}</Texte>
        <Sous>{texte}</Sous>
      </View>
    </View>
  );
  return (
    <Carte>
      <Titre>Corriger les copies</Titre>
      {etape(1, 'Les élèves répondent sur la feuille-réponse', 'Une feuille à cases A, B, C, D, une ligne par question, avec le numéro de l’élève. Elle s’imprime depuis le PC (correcteur Relais).')}
      {etape(2, 'Vous saisissez chaque copie', 'Touchez les lettres cochées par l’élève : la note, la vraie cause et le rattrapage sont calculés tout de suite, sur le téléphone, sans Internet.')}
      {etape(3, 'Vous envoyez', 'Onglet Envoyer : chaque élève scanne son code et reçoit son rattrapage.')}
      <Bouton titre={`Corriger une copie (${b.ev.titre})`} onPress={() => router.push({ pathname: '/classe/saisie', params: { ev: b.ev.id } })} />
      <Sous>La lecture automatique des feuilles à la caméra se fait sur le PC (80 copies en moins d'une minute). Sur le téléphone, c'est la saisie, qui marche partout.</Sous>
    </Carte>
  );
}

function Devoirs({ b }: { b: BilanClasse }) {
  const { etat } = useEtat();
  const { c } = useTheme();
  const [n, setN] = useState(0);
  const [corrige, setCorrige] = useState(false);
  const [sujet, setSujet] = useState<'A' | 'B'>('A');
  const e = b.eleves[Math.min(n, b.eleves.length - 1)];
  const d = devoir(b, e, RESSOURCES[b.ev.id] ?? { notions: {} }, b.ev.erreurs);
  const interro = interrogation(b, sujet);
  return (
    <View style={{ gap: 12 }}>
      <Carte>
        <Titre>Devoirs d'entraînement</Titre>
        <Sous>L'IA prépare un devoir pour chaque élève, d'après ses propres erreurs, avec les questions validées du sujet. Vous relisez et modifiez tout ici avant de l'envoyer.</Sous>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
          {b.eleves.map((x, i) => <Puce key={x.numero} titre={x.numero} choisie={i === n} onPress={() => setN(i)} />)}
        </ScrollView>
        <Puces>
          <Puce titre="Sujet" choisie={!corrige} onPress={() => setCorrige(false)} />
          <Puce titre="Avec le corrigé" choisie={corrige} onPress={() => setCorrige(true)} />
        </Puces>
      </Carte>
      <Carte>
        <Titre>Élève {e.numero}</Titre>
        <Sous>Travaille : {d.notions.map((x) => lineaire(b.ev.notions[x]?.nom ?? x)).join(', ') || 'révision générale'}</Sous>
        <Texte gras style={{ textDecorationLine: 'underline' }}>EXERCICE 1 (4 points) : vrai ou faux</Texte>
        {d.vraiFaux.map((x, i) => (
          <View key={x.cle} style={{ gap: 2 }}>
            <Texte>{i + 1}. {lineaire(x.affirmation)}</Texte>
            {corrige ? <Sous style={{ color: x.vrai ? c.ok : c.alerte }}>{x.vrai ? 'Vrai' : `Faux : la bonne réponse est ${lineaire(x.bonne)}.${x.piege ? ` Le piège : ${lineaire(x.piege)}.` : ''}`}</Sous> : null}
          </View>
        ))}
        <Texte gras style={{ textDecorationLine: 'underline', marginTop: 6 }}>EXERCICE 2 (6 points) : A, B ou C</Texte>
        {d.qcm.map((q, i) => <QuestionEditable key={q.cle} q={q} numero={i + 1} erreurs={b.ev.erreurs} corrige={corrige} />)}
        {d.relier.gauche.length ? (
          <>
            <Texte gras style={{ textDecorationLine: 'underline', marginTop: 6 }}>EXERCICE 3 (4 points) : relier</Texte>
            {d.relier.gauche.map((g, i) => <Texte key={i}>{i + 1}. {lineaire(g)}</Texte>)}
            <Sous>Colonne B : {d.relier.droite.map((x, i) => `${'abcde'[i]}) ${lineaire(x)}`).join('   ')}</Sous>
            {corrige ? <Sous style={{ color: c.ok }}>{d.relier.solution.map((s, i) => `${i + 1} → ${'abcde'[s]}`).join('   ')}{d.relier.enTrop ? `. En trop : ${lineaire(d.relier.enTrop)}` : ''}</Sous> : null}
          </>
        ) : null}
        <Texte gras style={{ textDecorationLine: 'underline', marginTop: 6 }}>EXERCICE 4 (6 points) : {lineaire(d.rattrapage.titre)}</Texte>
        <Texte>{lineaire(d.rattrapage.exercice)}</Texte>
        {corrige ? <Sous>Méthode : {lineaire(d.rattrapage.methode)} (corrigé par le professeur)</Sous> : null}
      </Carte>
      <Carte>
        <Titre>Interrogation de 10 minutes</Titre>
        <Sous>Pour toute la classe, sur ses vraies causes. Deux sujets (A et B) pour les voisins de table.</Sous>
        <Puces>
          <Puce titre="Sujet A" choisie={sujet === 'A'} onPress={() => setSujet('A')} />
          <Puce titre="Sujet B" choisie={sujet === 'B'} onPress={() => setSujet('B')} />
        </Puces>
        {interro.map((q, i) => <QuestionEditable key={q.cle} q={q} numero={i + 1} erreurs={b.ev.erreurs} />)}
      </Carte>
      <Bouton titre="Partager le devoir de cet élève (texte)" discret onPress={() => Share.share({ message: texteDevoir(b, d, etat.prof.modifs) })} />
    </View>
  );
}

function texteDevoir(b: BilanClasse, d: ReturnType<typeof devoir>, modifs: Parameters<typeof appliquer>[1]) {
  const l = [`DEVOIR D'ENTRAÎNEMENT — ${b.ev.titre} — Élève n° ${d.numero}`, '', 'EXERCICE 1 : Vrai ou faux'];
  d.vraiFaux.forEach((x, i) => l.push(`${i + 1}. ${lineaire(x.affirmation)}`));
  l.push('', 'EXERCICE 2 : A, B ou C');
  d.qcm.map((q) => appliquer(q, modifs)).forEach((q, i) => l.push(`${i + 1}. ${lineaire(q.texte)}`, q.options.map((o, k) => `   ${'ABC'[k]}) ${lineaire(o)}`).join('')));
  if (d.relier.gauche.length) {
    l.push('', 'EXERCICE 3 : Relie');
    d.relier.gauche.forEach((g, i) => l.push(`${i + 1}. ${lineaire(g)}`));
    l.push(d.relier.droite.map((x, i) => `${'abcde'[i]}) ${lineaire(x)}`).join('   '));
  }
  l.push('', `EXERCICE 4 : ${lineaire(d.rattrapage.titre)}`, lineaire(d.rattrapage.exercice));
  return l.join('\n');
}

function ControleSuivant({ b }: { b: BilanClasse }) {
  const { questions, pourquoi } = controleSuivant(b);
  return (
    <View style={{ gap: 12 }}>
      <Carte>
        <Titre>Le contrôle suivant</Titre>
        <Sous>L'IA compose un contrôle de 20 questions qui insiste sur les vraies causes trouvées dans cette classe. Vous relisez et modifiez chaque question ici.</Sous>
        <Texte gras>Pourquoi l'IA propose ces questions</Texte>
        {pourquoi.map((p) => (
          <Sous key={p.notion}>
            {p.questions} question{p.questions > 1 ? 's' : ''} : {lineaire(p.notion)} (cause pour {p.cause} élève{p.cause > 1 ? 's' : ''}, fragile pour {p.fragiles})
          </Sous>
        ))}
      </Carte>
      <Carte>
        {questions.map((q, i) => <QuestionEditable key={q.cle} q={q} numero={i + 1} erreurs={b.ev.erreurs} />)}
      </Carte>
    </View>
  );
}

function Envoyer({ b }: { b: BilanClasse }) {
  const { etat } = useEtat();
  const montres = etat.prof.montres[b.id] ?? [];
  return (
    <View style={{ gap: 12 }}>
      <Carte>
        <Titre>Envoyer à chaque élève son résultat</Titre>
        <Sous>Sans Internet : l'élève scanne son code avec Relais (Progrès, « Scanner le code »). Il reçoit sa note, sa vraie cause, votre choix s'il y en a un, et son rattrapage placé dans sa semaine.</Sous>
        <Bouton titre="Montrer les codes, un élève après l'autre" onPress={() => router.push({ pathname: '/classe/qr', params: { classe: b.id, numero: b.eleves[0].numero } })} />
        <Sous>{montres.length} élève{montres.length > 1 ? 's' : ''} sur {b.eleves.length} ont déjà vu leur code.</Sous>
      </Carte>
      <Carte>
        <Titre>Par WhatsApp ou Bluetooth</Titre>
        <Sous>Pour un élève absent : partagez son résultat en texte. Il le colle dans Relais (Progrès, « Coller un paquet »).</Sous>
        {b.eleves.map((e) => (
          <View key={e.numero} style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
            <Texte style={{ flex: 1 }}>Élève {e.numero}</Texte>
            <Bouton titre="Code" petit discret onPress={() => router.push({ pathname: '/classe/qr', params: { classe: b.id, numero: e.numero } })} />
            <Bouton titre="Partager" petit discret onPress={() => Share.share({ message: codeEleve(b, e) })} />
          </View>
        ))}
      </Carte>
    </View>
  );
}
