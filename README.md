# Adlany's Clean

Outil Windows de Reda Adlany pour nettoyer et ranger le PC (style Adlany's).

Onglets :
- **Clean** : cache Adobe, fichiers temporaires, cache Chrome/Edge, restes de Windows Update, rapports de crash.
- **Organize** : range les fichiers en vrac (Bureau, Téléchargements…) dans `D:\Rangement` par type, met les raccourcis d'apps en trop dans un dossier « Apps ». Rien n'est supprimé, et **Undo** remet tout en place.
- **Big files** : trouve les gros fichiers et les envoie à la Corbeille.
- **Startup** : les programmes qui démarrent avec Windows.

## Installer sur un nouveau PC
1. Bouton vert **Code** > **Download ZIP**.
2. Clic droit sur le zip > **Extraire tout**.
3. Double-clic sur **INSTALL.bat** (il construit l'app avec .NET Framework 4, déjà dans Windows).
4. L'app est dans le menu Démarrer : « Adlany's Clean ».

## Mettre à jour
Double-clic sur **UPDATE.bat**.

Si « Build failed » s'affiche, envoie le fichier `build-log.txt` à Claude.
