// Fichier fabriqué par design/fabriquer.mjs depuis design/couleurs.json : ne pas modifier à la main.
export const PALETTES = {
  "clair": {
    "fond": "#F7F1E8",
    "carte": "#FFFFFF",
    "texte": "#1B1E2B",
    "doux": "#5B5E6E",
    "bord": "#E4DBCD",
    "accent": "#2E3A8C",
    "surAccent": "#FFFFFF",
    "accentClair": "#E4E7F7",
    "marque": "#A23F21",
    "marqueClair": "#F8E2D8",
    "ok": "#1D7347",
    "okClair": "#DCF0E3",
    "moyen": "#865600",
    "moyenClair": "#FAEED3",
    "alerte": "#B3261E",
    "alerteClair": "#FBE2DF"
  },
  "sombre": {
    "fond": "#12131C",
    "carte": "#1C1E2B",
    "texte": "#F3EEE6",
    "doux": "#A9ABBB",
    "bord": "#2E3142",
    "accent": "#A3ADF7",
    "surAccent": "#12131C",
    "accentClair": "#272C52",
    "marque": "#F28C66",
    "marqueClair": "#3B2219",
    "ok": "#74D6A0",
    "okClair": "#16301F",
    "moyen": "#F2C35E",
    "moyenClair": "#352910",
    "alerte": "#FF8F86",
    "alerteClair": "#3A1917"
  }
} as const;
export const LOGO = {"indigo":"#2E3A8C","terre":"#EC7A4E","sable":"#F7F1E8"} as const;
export type Palette = { [K in keyof (typeof PALETTES)['clair']]: string };
