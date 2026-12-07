# VIP Time Track

Application WPF pour placer des personnalités sur une frise chronologique.

- Ajoutez une personnalité avec son prénom, son nom et ses dates de naissance et, si elle est connue, de décès. Choisissez le jour et le mois, puis saisissez l'année ; une année négative représente une date avant J.-C.
- Les anciennes fiches contenant seulement une année sont conservées et restent affichées avec cette précision.
- Zoomez avec les boutons `+` et `−`, ou avec `Ctrl` + molette. Les graduations s'adaptent du siècle à l'année.
- La frise s'arrête à aujourd'hui : aucune graduation future n'est affichée et les vies dépassant cette date sont tronquées.
- Choisissez Français, anglais, espagnol ou allemand dans le menu de langue ; ce choix est mémorisé.
- Faites défiler la frise horizontalement pour parcourir les époques.
- Les données sont sauvegardées automatiquement dans `personalities.json`, dans le répertoire de l'application.
- La langue sélectionnée est conservée dans `language.txt`, dans le même répertoire.
- La taille, la position et l'état de la fenêtre sont conservés dans `window-settings.json`, dans le même répertoire.
- Faites un clic droit sur une personnalité pour la retirer de la frise.
