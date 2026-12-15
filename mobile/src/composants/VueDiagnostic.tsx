// Affiche un diagnostic : causes probables, erreurs de raisonnement, état des notions.
// Utilisé par l'enseignant (détail d'une copie) et par l'élève (mes résultats).
import { Text, View } from 'react-native';

import type { Diagnostic, Etat } from '../coeur/diagnostic.ts';
import type { Evaluation } from '../coeur/evaluation.ts';
import { Carte, Sous, Titre, useUi } from '../ui.tsx';

export function VueDiagnostic({ ev, diag }: { ev: Evaluation; diag: Diagnostic }) {
  const { C, s } = useUi();
  const nom = (id: string) => ev.notions[id]?.nom ?? id;
  const couleur: Record<Etat, [string, string]> = {
    acquise: [C.vert, C.vertClaire],
    fragile: [C.moyen, C.moyenClaire],
    'non acquise': [C.alerte, C.alerteClaire],
    'non evaluee': [C.doux, C.fond],
  };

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
                  ? `« ${nom(c.symptome)} » est raté parce que « ${nom(c.cause)} » (${ev.notions[c.cause]?.classe}) n’est pas acquis.`
                  : `« ${nom(c.cause)} » n’est pas acquis.`}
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
            const [fg, bg] = couleur[n.etat];
            return (
              <View key={n.id} style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
                <Text
                  style={{
                    backgroundColor: bg,
                    color: fg,
                    borderRadius: 6,
                    paddingHorizontal: 6,
                    fontSize: 12,
                    fontWeight: '600',
                    minWidth: 86,
                    textAlign: 'center',
                  }}
                >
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
