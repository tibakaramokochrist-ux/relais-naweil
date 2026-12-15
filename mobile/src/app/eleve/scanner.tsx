// L'élève scanne le QR montré par l'enseignant. Tout le résultat est dans le QR :
// aucun réseau, aucun Bluetooth. Le diagnostic et le programme sont recalculés ici.
import { CameraView, useCameraPermissions } from 'expo-camera';
import { router } from 'expo-router';
import { useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';

import { diagnostiquer } from '../../coeur/diagnostic.ts';
import { corriger } from '../../coeur/evaluation.ts';
import { decoder } from '../../coeur/paquet.ts';
import { programmeDepuis } from '../../coeur/programme.ts';
import { EVALUATIONS } from '../../donnees/index.ts';
import { recevoir } from '../../stockage.ts';
import { Bouton, Carte, Page, Sous, Titre, useUi } from '../../ui.tsx';

export default function Scanner() {
  const [permission, demander] = useCameraPermissions();
  const [message, setMessage] = useState('Vise le QR code affiché par ton enseignant.');
  const occupe = useRef(false);
  const { s } = useUi();

  if (!permission) return <View style={s.ecran} />;
  if (!permission.granted) {
    return (
      <Page>
        <Carte>
          <Titre>Caméra</Titre>
          <Sous>La caméra sert seulement à lire le QR code. Aucune image n’est gardée.</Sous>
          <Bouton titre="Autoriser la caméra" onPress={demander} />
        </Carte>
      </Page>
    );
  }

  const lu = async (texte: string) => {
    if (occupe.current) return;
    occupe.current = true;
    const p = decoder(texte);
    const ev = p && EVALUATIONS[p.evaluation];
    if (!p || !ev) {
      setMessage(p ? 'Cette évaluation est inconnue : mets l’application à jour.' : 'Ce QR code n’est pas un résultat Relais.');
      setTimeout(() => (occupe.current = false), 1500);
      return;
    }
    const diag = diagnostiquer(ev, corriger(ev, p.numero, p.reponses, p.douteuses));
    await recevoir(p, programmeDepuis(diag, new Date(), `${p.evaluation}-`));
    router.back();
  };

  return (
    <View style={s.ecran}>
      <CameraView
        style={{ flex: 1 }}
        facing="back"
        barcodeScannerSettings={{ barcodeTypes: ['qr'] }}
        onBarcodeScanned={({ data }) => lu(data)}
      />
      <View style={StyleSheet.absoluteFill} pointerEvents="none">
        <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center' }}>
          <View style={styles.viseur} />
        </View>
        <View style={styles.bandeau}>
          <Text style={styles.bandeauTexte}>{message}</Text>
        </View>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  viseur: {
    width: 248,
    height: 248,
    borderRadius: 24,
    borderWidth: 3,
    borderColor: '#F2A93B',
  },
  bandeau: {
    backgroundColor: 'rgba(12, 18, 32, 0.88)',
    paddingHorizontal: 20,
    paddingVertical: 18,
  },
  bandeauTexte: {
    color: '#F7F1E3',
    fontSize: 15,
    lineHeight: 21,
    textAlign: 'center',
  },
});
