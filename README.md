# VIP Time Track

![Exemple de l’application](sample_2026-12-07_18-27-39.png)

Application WPF pour placer des personnalités sur une frise chronologique.

- Ajoutez une personnalité avec son prénom, son nom et ses dates de naissance et, si elle est connue, de décès. Choisissez le jour et le mois, puis saisissez l'année ; une année négative représente une date avant J.-C.
- Les anciennes fiches contenant seulement une année sont conservées et restent affichées avec cette précision.
- Zoomez avec les boutons `+` et `−`, ou avec `Ctrl` + molette. Les graduations s'adaptent du siècle à l'année.
- La frise s'arrête à aujourd'hui : aucune graduation future n'est affichée et les vies dépassant cette date sont tronquées.
- Choisissez Français, anglais, espagnol ou allemand dans le menu de langue ; ce choix est mémorisé.
- Recherchez une personnalité dans Wikipédia : les dates et le domaine proposés peuvent être vérifiés et corrigés avant l'enregistrement.
- Importez et exportez les personnalités au format JSON ; l'import ajoute les nouvelles fiches et ignore les doublons.
- Pour voir un exemple, importez `great_personalities.json`, disponible à la racine du dépôt.
- Effacez toute la frise avec le bouton prévu à cet effet, après confirmation.
- Faites défiler la frise horizontalement pour parcourir les époques.
- Les données sont sauvegardées automatiquement dans `personalities.json`, dans le répertoire de l'application.
- La langue sélectionnée est conservée dans `language.txt`, dans le même répertoire.
- La taille, la position et l'état de la fenêtre sont conservés dans `window-settings.json`, dans le même répertoire.
- Faites un clic droit sur une personnalité pour modifier ses informations ou la retirer de la frise.

## English

A WPF application for placing notable people on a timeline.

- Add a person with their first name, last name, birth date, and optional death date. Choose the day and month, then enter the year; use a negative year for dates BC.
- Existing records containing only a year are preserved and displayed with year-only precision.
- Zoom with the `+` and `−` buttons or `Ctrl` + mouse wheel. Tick marks adjust from centuries down to individual years.
- The timeline ends today: no future ticks are shown, and lifespans extending beyond today are clipped.
- Choose French, English, Spanish, or German from the language menu; your choice is remembered.
- Search for a person on Wikipedia; suggested dates and field can be reviewed and corrected before saving.
- Import and export people as JSON; imports add new entries and skip duplicates.
- To see an example, import `great_personalities.json` from the repository root.
- Clear the entire timeline with the dedicated button after confirmation.
- Scroll horizontally to explore different periods.
- People are saved automatically in `personalities.json` in the application directory.
- The selected language is stored in `language.txt` in the same directory.
- The window size, position, and state are stored in `window-settings.json` in the same directory.
- Right-click a person to edit their information or remove them from the timeline.

## Español

Aplicación WPF para situar a personas destacadas en una línea de tiempo.

- Añade una persona con su nombre, apellido y fechas de nacimiento y, si se conoce, de fallecimiento. Selecciona el día y el mes, e introduce el año; usa un año negativo para las fechas a. C.
- Se conservan los registros antiguos que solo contienen el año y se muestran con esa precisión.
- Amplía o reduce la escala con los botones `+` y `−` o con `Ctrl` + la rueda del ratón. Las marcas se ajustan desde siglos hasta años.
- La línea de tiempo termina hoy: no se muestran marcas futuras y los periodos que continúan después de hoy se recortan.
- Elige francés, inglés, español o alemán en el menú de idioma; la selección se guarda.
- Busca a una persona en Wikipedia; puedes revisar y corregir las fechas y el ámbito sugeridos antes de guardarlos.
- Importa y exporta personas en formato JSON; la importación añade los registros nuevos e ignora los duplicados.
- Para ver un ejemplo, importa `great_personalities.json`, disponible en la raíz del repositorio.
- Vacía toda la línea de tiempo con el botón correspondiente, previa confirmación.
- Desplázate horizontalmente para explorar distintas épocas.
- Las personas se guardan automáticamente en `personalities.json`, en el directorio de la aplicación.
- El idioma seleccionado se guarda en `language.txt`, en el mismo directorio.
- El tamaño, la posición y el estado de la ventana se guardan en `window-settings.json`, en el mismo directorio.
- Haz clic con el botón derecho en una persona para editar su información o eliminarla de la línea de tiempo.

## Deutsch

Eine WPF-Anwendung, um bekannte Persönlichkeiten auf einer Zeitleiste einzuordnen.

- Fügen Sie eine Person mit Vorname, Nachname, Geburtsdatum und optionalem Todesdatum hinzu. Wählen Sie Tag und Monat aus und geben Sie das Jahr ein; für Daten v. Chr. verwenden Sie ein negatives Jahr.
- Ältere Einträge, die nur ein Jahr enthalten, bleiben erhalten und werden weiterhin mit dieser Genauigkeit angezeigt.
- Mit den Schaltflächen `+` und `−` oder `Strg` + Mausrad können Sie die Ansicht vergrößern oder verkleinern. Die Skala passt sich von Jahrhunderten bis zu einzelnen Jahren an.
- Die Zeitleiste endet heute: Es werden keine zukünftigen Markierungen angezeigt und darüber hinausgehende Lebenszeiträume werden abgeschnitten.
- Wählen Sie im Sprachmenü Französisch, Englisch, Spanisch oder Deutsch aus; die Auswahl wird gespeichert.
- Suchen Sie nach einer Person auf Wikipedia; vorgeschlagene Daten und Fachgebiet können vor dem Speichern geprüft und korrigiert werden.
- Importieren und exportieren Sie Persönlichkeiten im JSON-Format; beim Import werden neue Einträge hinzugefügt und Duplikate übersprungen.
- Um ein Beispiel zu sehen, importieren Sie `great_personalities.json` aus dem Stammverzeichnis des Repositorys.
- Leeren Sie die gesamte Zeitleiste über die entsprechende Schaltfläche nach einer Bestätigung.
- Scrollen Sie horizontal, um verschiedene Epochen zu erkunden.
- Persönlichkeiten werden automatisch in `personalities.json` im Anwendungsverzeichnis gespeichert.
- Die ausgewählte Sprache wird in `language.txt` im selben Verzeichnis gespeichert.
- Größe, Position und Zustand des Fensters werden in `window-settings.json` im selben Verzeichnis gespeichert.
- Klicken Sie mit der rechten Maustaste auf eine Person, um ihre Angaben zu bearbeiten oder sie von der Zeitleiste zu entfernen.
