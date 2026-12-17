// Affiche un diagnostic : causes probables, erreurs de raisonnement, état des notions.
// Utilisé par l'enseignant (détail d'une copie) et par l'élève (mes résultats).
import { Text, View } from 'react-native';

import type { Diagnostic, Etat } from '../coeur/diagnostic.ts';
import type { Evaluation } from '../coeur/evaluation.ts';
import type { Palette } from '../couleurs.ts';
import { Carte, POLICE, Sous, Titre, useTheme } from '../ui.tsx';

// Chaque état a sa couleur ET son mot écrit : l'information ne dépend jamais de la couleur seule (daltonisme).
const couleur = (c: Palette): Record<Etat, [string, string]> => ({
  acquise: [c.ok, c.okClair],
  fragile: [c.moyen, c.moyenClair],
  'non acquise': [c.alerte, c.alerteClair],
  'non evaluee': [c.doux, c.fond],
});

export function VueDiagnostic({ ev, diag }: { ev: Evaluation; diag: Diagnostic }) {
  const { c, s } = useTheme();
  const COULEUR = couleur(c);
  const nom = (id: string) => ev.notions[id]?.nom ?? id;
  return (
    <View style={{ gap: 12 }}>
      <Carte>
        <Titre>Cause probable</Titre>
        {diag.causes.length === 0 ? (
          <Text style={s.texte}>Aucune notion non acquise.</Text>
        ) : (
          diag.causes.map((c) => (
            <View key={c.symptome} style={{ gap: 2, marginTop: 4 }}>
              <Text style={s.texte}>
                {c.chemin.length > 1
                  ? `« ${nom(c.symptome)} » est raté parce que « ${nom(c.cause)} » (${ev.notions[c.cause]?.classe}) n'est pas acquis.`
                  : `« ${nom(c.cause)} » n'est pas acquis.`}
              </Text>
              <Sous>Certitude {c.certitude} · chemin : {c.chemin.join(' → ')}</Sous>
            </View>
          ))
        )}
        <Sous>Piste à confirmer par l’enseignant, pas une certitude.</Sous>
      </Carte>

      {diag.erreurs.length > 0 && (
        <Carte>
          <Titre>Erreurs de raisonnement</Titre>
          {diag.erreurs.map((e) => (
            <Text key={e.id} style={s.texte}>
              • {e.texte} {e.fois > 1 ? `(${e.fois} fois)` : ''}
            </Text>
          ))}
        </Carte>
      )}

      <Carte>
        <Titre>Notions</Titre>
        {diag.notions
          .filter((n) => n.etat !== 'non evaluee')
          .map((n) => {
            const [fg, bg] = COULEUR[n.etat];
            return (
              <View key={n.id} style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
                <Text style={{ backgroundColor: bg, color: fg, borderRadius: 6, paddingHorizontal: 6, fontSize: 12, fontFamily: POLICE.grasse, overflow: 'hidden', paddingVertical: 2, minWidth: 86, textAlign: 'center' }}>
                  {n.etat}
                </Text>
                <Text style={[s.texte, { flex: 1 }]}>
                  {n.nom} <Text style={s.sous}>({n.justes}/{n.total})</Text>
                </Text>
              </View>
            );
          })}
      </Carte>
    </View>
  );
}
