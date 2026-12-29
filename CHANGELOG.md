# Historique des versions

## 1.1.0 - 2026-12-29

- Les films trop violents, sanglants ou à caractère sexuel ne sont plus proposés : 29 films sont retirés du catalogue et leurs titres n'apparaissent plus dans les nuages de mots. Les points et la cote déjà gagnés avec eux restent.
- Le profil enfant est supprimé. Un profil enfant devient un profil normal ; ses anciennes parties restent dans ses scores mais ne comptent pas dans sa cote.
- Les images d'un film absent du catalogue ne sont plus mises dans les applications.

## 1.0.4 - 2026-12-28

- Un son accompagne le passage à l'image suivante.

## 1.0.3 - 2026-12-28

- Nouveaux sons : les clochettes et les petits clics du début reviennent, l'orchestre est gardé pour les séries, le temps écoulé et le bilan.
- Sur l'accueil, toucher la carte du profil choisi ouvre les réglages.
- "À propos" se trouve maintenant uniquement dans les réglages.

## 1.0.2 - 2026-12-28

- Fermer complètement l'application pendant une image ne protège plus la cote : l'image compte comme passée au lancement suivant.

## 1.0.1 - 2026-12-28

- Nouveaux sons repris de Cinelo : piano pour les mots, cordes pour un film trouvé, orchestre pour une série et pour le bilan, battement de cœur sur les dix dernières secondes, son à part pour le temps écoulé.
- Le chrono continue de tourner quand on quitte le jeu pour une autre application ou que l'appareil se met en veille.

## 1.0.0 - 2026-12-28

- Première version préparée pour TestFlight, avec une tâche GitHub qui fabrique, signe et envoie l'application iPhone.
- iPhone et Android : les images du jeu peuvent être au format WebP, environ deux fois plus léger.
- iPhone : la demande d'accès à l'appareil photo s'affiche en français, anglais, espagnol, portugais, allemand et italien.

## 0.5.7 - 2026-12-28

- Essai sur PC avec presque tout le catalogue de films en images. Les images ne sont pas dans le dépôt.

## 0.5.6 - 2026-12-28

- Android : le logo reste affiché au lancement jusqu'à l'ouverture du jeu, au lieu d'un écran vide pendant environ trois secondes.
- Script qui fabrique le paquet signé pour Google Play.

## 0.5.5 - 2026-12-28

- iPhone : la lueur rouge du fond ne s'affiche plus comme une bande verticale.

## 0.5.4 - 2026-12-28

- iPhone : un appui trop rapide ne peut plus accepter ni refuser la reprise d'une copie iCloud au moment où elle s'affiche.
- Scores : "1 films sur 20" devient "1 sur 20 films".

## 0.5.3 - 2026-12-28

- iPhone : la reprise d'une copie iCloud n'est plus proposée au milieu d'une partie, mais dès qu'on en sort.

## 0.5.2 - 2026-12-28

- iPhone : la copie iCloud peut être effacée depuis les réglages. La sauvegarde s'arrête alors sur l'appareil, et se réactive quand on veut.
- iPhone : la copie iCloud est entièrement chiffrée, avec une clé gardée dans le trousseau iCloud. Sans cette clé, le jeu démarre normalement et dit que la copie est illisible.
- iPhone : sans iCloud, avec iCloud plein ou après un changement de compte, le jeu garde les scores sur l'appareil et ne bloque pas.
- Serveur : un code de liaison qui n'a pas servi est effacé dans la minute qui suit son expiration.

## 0.5.1 - 2026-12-28

- Le serveur de synchronisation est en service : "Relier un appareil" apparaît dans les réglages.

## 0.5.0 - 2026-12-28

- Le PC et le téléphone peuvent partager les mêmes profils et les mêmes scores : on les relie avec un QR code ou un code de huit caractères, et tout se suit ensuite tout seul. Sans réseau, on continue à jouer et le reste part plus tard.
- Tout est chiffré avant de quitter l'appareil : le serveur ne peut rien lire. Rien n'est envoyé tant qu'aucun appareil n'est relié, et la copie du serveur s'efface depuis les réglages.
- Cette liaison n'apparaît dans l'application que lorsqu'un serveur de synchronisation est configuré.
- iPhone : les profils et les scores seront gardés dans iCloud pour les retrouver après une réinstallation.

## 0.4.0 - 2026-12-28

- Nouvelle cote, pour mesurer le niveau et non le temps passé à jouer. Elle part de 1000, monte et descend selon la difficulté des films, et chaque film ne compte que la première fois. Pas de cote pour les profils enfant.
- Le bouton Passer montre ce que la cote risque de perdre. Quitter pendant un film qui compte revient à le passer.
- Les points de la partie ne changent pas. Les films déjà joués comptent dans la cote.

## 0.3.0 - 2026-12-28

- Nuages de mots mieux équilibrés : entre 12 et 19 mots en général, un peu moins pour les enfants. Fini les nuages de deux ou trois mots.
- Réponses acceptées plus largement : les petits mots oubliés ou en trop ("le", "la", "l'", "dans", "sur"...) ne comptent plus comme une erreur, et un titre court ou un sous-titre suffit ("Star Wars" ou "La Menace fantôme").
- Nouveaux points : 100, 200 ou 300 selon la difficulté, un bonus de rapidité, puis un multiplicateur de série. On n'en perd plus jamais. Les anciennes parties sont converties.
- Le bouton Valider montre les points à gagner, et la fiche du film explique le calcul.
- Android : les profils et les scores reviennent après une réinstallation si la sauvegarde du téléphone est activée.

## 0.2.0 - 2026-12-28

- Windows : MooltyZap cherche les mises à jour au lancement et propose de les installer. Les profils et les scores sont gardés. Un réglage permet de ne pas chercher.
- Windows : la version est affichée dans le titre de la fenêtre.
- Première version de l'application Android. L'application iPhone est en préparation.

## 0.1.0 - 2026-12-28

- Première version Windows : une image, un nuage de mots, dix films par partie, trois essais et trente secondes par film.
- Six langues, des films choisis selon le pays du joueur, plusieurs profils et un profil enfant.
- Installateur et versions portables.
