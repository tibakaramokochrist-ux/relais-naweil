// https://docs.expo.dev/guides/using-eslint/
const { defineConfig } = require('eslint/config');
const expoConfig = require('eslint-config-expo/flat');

module.exports = defineConfig([
  expoConfig,
  {
    ignores: ['dist/*', 'android/*', 'ios/*'],
  },
  {
    // Les textes sont en français : l'apostrophe (« l'élève ») est normale dans un <Text> de React Native.
    // La règle vient du HTML, où elle évite une confusion qui n'existe pas ici.
    rules: { 'react/no-unescaped-entities': 'off' },
  },
]);
