// L'élève scanne le code montré par son professeur. Tout le résultat est dans le code :
// aucun réseau. Le diagnostic, le choix du professeur et le programme sont refaits ici.
import { CameraView, useCameraPermissions } from 'expo-camera';
import { router } from 'expo-router';
import { useRef, useState } from 'react';
import { Alert, View } from 'react-native';

import { recevoir } from '../../coeur/eleve.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Ecran, Sous, Texte, Titre, useTheme } from '../../ui.tsx';

export default function Scanner() {
  const { s } = useTheme();
  const { etat, maj } = useEtat();
  const [permission, demander] = useCameraPermissions();
  const [message, setMessage] = useState('Vise le code affiché par ton professeur.');
  const occupe = useRef(false);

  if (!permission) return <View style={s.ecran} />;
  if (!permission.granted)
    return (
      <Ecran>
        <Carte>
          <Titre>Caméra</Titre>
          <Sous>La caméra sert seulement à lire le code. Aucune image n'est gardée.</Sous>
          <Bouton titre="Autoriser la caméra" onPress={demander} />
          <Bouton titre="Retour" discret onPress={() => router.back()} />
        </Carte>
      </Ecran>
    );

  const lu = (texte: string) => {
    if (occupe.current) return;
    occupe.current = true;
    const r = recevoir(etat.eleve, texte, new Date());
    if (!r) {
      setMessage('Ce code n’est pas un résultat Relais, ou le sujet est inconnu de cette application.');
      setTimeout(() => (occupe.current = false), 1500);
      return;
    }
    maj((e) => ({ ...e, eleve: { ...e.eleve, ...r.donnees } }));
    Alert.alert('Résultat reçu', `${r.bilan.note}/${r.bilan.sur}. ${r.ajoutees} séance(s) ajoutée(s) à ton programme.`);
    router.replace('/eleve/progres');
  };

  return (
    <View style={s.ecran}>
      <CameraView style={{ flex: 1 }} facing="back" barcodeScannerSettings={{ barcodeTypes: ['qr'] }} onBarcodeScanned={({ data }) => lu(data)} />
      <View style={{ padding: 16, gap: 10 }}>
        <Texte style={{ textAlign: 'center' }}>{message}</Texte>
        <Bouton titre="Retour" discret onPress={() => router.back()} />
      </View>
    </View>
  );
}
