namespace RobRunBooster;

/// <summary>Traductions de l'interface. Les textes d'origine (clés) sont en français ; l'anglais est la langue par défaut.</summary>
public static class Loc
{
    public static readonly (string Code, string Name)[] Languages =
    {
        ("en", "English"), ("fr", "Français"), ("es", "Español"), ("de", "Deutsch"), ("it", "Italiano"), ("pt", "Português")
    };

    public static string Current = "en";

    private static readonly string[] Order = { "en", "es", "de", "it", "pt" };

    private static readonly Dictionary<string, string[]> Table = new()
    {
        ["Aucun jeu détecté"] = new[] { "No game detected", "Ningún juego detectado", "Kein Spiel erkannt", "Nessun gioco rilevato", "Nenhum jogo detetado" },
        ["Jeu détecté : "] = new[] { "Game detected: ", "Juego detectado: ", "Spiel erkannt: ", "Gioco rilevato: ", "Jogo detetado: " },
        ["Tableau de bord"] = new[] { "Dashboard", "Panel", "Übersicht", "Pannello", "Painel" },
        ["Mes jeux"] = new[] { "My games", "Mis juegos", "Meine Spiele", "I miei giochi", "Os meus jogos" },
        ["Boost FPS"] = new[] { "FPS Boost", "Boost de FPS", "FPS-Boost", "Boost FPS", "Boost de FPS" },
        ["Couleurs"] = new[] { "Colors", "Colores", "Farben", "Colori", "Cores" },
        ["Résolution"] = new[] { "Resolution", "Resolución", "Auflösung", "Risoluzione", "Resolução" },
        ["Crosshair"] = new[] { "Crosshair", "Mira", "Fadenkreuz", "Mirino", "Mira" },
        ["Réglages"] = new[] { "Settings", "Ajustes", "Einstellungen", "Impostazioni", "Definições" },
        ["aucun"] = new[] { "none", "ninguno", "keine", "nessuno", "nenhum" },
        ["Langue"] = new[] { "Language", "Idioma", "Sprache", "Lingua", "Idioma" },
        ["Langue de l'interface"] = new[] { "Interface language", "Idioma de la interfaz", "Sprache der Oberfläche", "Lingua dell'interfaccia", "Idioma da interface" },
        ["Équilibré"] = new[] { "Balanced", "Equilibrado", "Ausgewogen", "Bilanciato", "Equilibrado" },
        ["Qualité"] = new[] { "Quality", "Calidad", "Qualität", "Qualità", "Qualidade" },
        ["Booster les FPS"] = new[] { "Boost FPS", "Aumentar FPS", "FPS boosten", "Aumenta gli FPS", "Aumentar FPS" },
        ["Choisis un profil puis clique sur « Booster les FPS »."] = new[] { "Pick a profile, then click “Boost FPS”.", "Elige un perfil y pulsa «Aumentar FPS».", "Wähle ein Profil und klicke auf „FPS boosten“.", "Scegli un profilo e fai clic su «Aumenta gli FPS».", "Escolhe um perfil e clica em «Aumentar FPS»." },
        ["Lance ton jeu, clique sur « Actualiser », sélectionne-le dans la liste de droite, puis clique sur « Ajouter à mes jeux »."] = new[] { "Launch your game, click “Refresh”, select it in the right-hand list, then click “Add to my games”.", "Abre tu juego, pulsa «Actualizar», selecciónalo en la lista de la derecha y pulsa «Añadir a mis juegos».", "Starte dein Spiel, klicke auf „Aktualisieren“, wähle es in der rechten Liste aus und klicke auf „Zu meinen Spielen hinzufügen“.", "Avvia il gioco, fai clic su «Aggiorna», selezionalo nell'elenco a destra e poi su «Aggiungi ai miei giochi».", "Abre o teu jogo, clica em «Atualizar», seleciona-o na lista da direita e clica em «Adicionar aos meus jogos»." },
        ["Retirer de la liste"] = new[] { "Remove from list", "Quitar de la lista", "Aus Liste entfernen", "Rimuovi dall'elenco", "Remover da lista" },
        ["Programmes ouverts"] = new[] { "Open programs", "Programas abiertos", "Geöffnete Programme", "Programmi aperti", "Programas abertos" },
        ["Actualiser"] = new[] { "Refresh", "Actualizar", "Aktualisieren", "Aggiorna", "Atualizar" },
        ["Ajouter à mes jeux"] = new[] { "Add to my games", "Añadir a mis juegos", "Zu meinen Spielen hinzufügen", "Aggiungi ai miei giochi", "Adicionar aos meus jogos" },
        ["Aucun jeu sélectionné : ajoute-en un dans « Mes jeux »."] = new[] { "No game selected: add one in “My games”.", "Ningún juego seleccionado: añade uno en «Mis juegos».", "Kein Spiel ausgewählt: Füge unter „Meine Spiele“ eines hinzu.", "Nessun gioco selezionato: aggiungine uno in «I miei giochi».", "Nenhum jogo selecionado: adiciona um em «Os meus jogos»." },
        ["Jeu sélectionné : "] = new[] { "Selected game: ", "Juego seleccionado: ", "Ausgewähltes Spiel: ", "Gioco selezionato: ", "Jogo selecionado: " },
        ["Profil de performance"] = new[] { "Performance profile", "Perfil de rendimiento", "Leistungsprofil", "Profilo prestazioni", "Perfil de desempenho" },
        ["Choisis le niveau d'optimisation"] = new[] { "Choose the optimization level", "Elige el nivel de optimización", "Wähle die Optimierungsstufe", "Scegli il livello di ottimizzazione", "Escolhe o nível de otimização" },
        ["Mode d'alimentation"] = new[] { "Power mode", "Modo de energía", "Energiemodus", "Modalità di alimentazione", "Modo de energia" },
        ["Active le mode performances élevées"] = new[] { "Turns on the high-performance mode", "Activa el modo de alto rendimiento", "Aktiviert den Hochleistungsmodus", "Attiva la modalità prestazioni elevate", "Ativa o modo de alto desempenho" },
        ["Priorité du jeu"] = new[] { "Game priority", "Prioridad del juego", "Spielpriorität", "Priorità del gioco", "Prioridade do jogo" },
        ["Donne plus de puissance au processus du jeu. Indisponible en mode sécurisé (Réglages)."] = new[] { "Gives the game process more power. Unavailable in safe mode (Settings).", "Da más potencia al proceso del juego. No disponible en modo seguro (Ajustes).", "Gibt dem Spielprozess mehr Leistung. Im sicheren Modus nicht verfügbar (Einstellungen).", "Dà più potenza al processo del gioco. Non disponibile in modalità sicura (Impostazioni).", "Dá mais potência ao processo do jogo. Indisponível no modo seguro (Definições)." },
        ["Fermer les applications inutiles"] = new[] { "Close unnecessary apps", "Cerrar aplicaciones innecesarias", "Unnötige Apps schließen", "Chiudi le app non necessarie", "Fechar aplicações desnecessárias" },
        ["Liste modifiable dans Réglages"] = new[] { "List editable in Settings", "Lista editable en Ajustes", "Liste in den Einstellungen änderbar", "Elenco modificabile in Impostazioni", "Lista editável em Definições" },
        ["Lancer l'optimisation"] = new[] { "Run the optimization", "Iniciar la optimización", "Optimierung starten", "Avvia l'ottimizzazione", "Iniciar a otimização" },
        ["Choisis tes options puis clique sur le bouton."] = new[] { "Choose your options, then click the button.", "Elige tus opciones y pulsa el botón.", "Wähle deine Optionen und klicke auf die Schaltfläche.", "Scegli le opzioni e premi il pulsante.", "Escolhe as opções e clica no botão." },
        ["Avertissement : beaucoup de jeux en ligne ont un anti-triche qui peut sanctionner un crosshair, des couleurs modifiées ou une action sur le processus du jeu. Vérifie les règles de chaque jeu."] = new[] { "Warning: many online games have an anti-cheat that can punish a crosshair, modified colors or an action on the game process. Check each game’s rules.", "Aviso: muchos juegos en línea tienen un antitrampas que puede sancionar una mira, colores modificados o una acción sobre el proceso del juego. Consulta las normas de cada juego.", "Warnung: Viele Online-Spiele haben einen Anti-Cheat, der ein Fadenkreuz, geänderte Farben oder Eingriffe in den Spielprozess bestrafen kann. Prüfe die Regeln jedes Spiels.", "Attenzione: molti giochi online hanno un anti-cheat che può sanzionare un mirino, colori modificati o un'azione sul processo del gioco. Controlla le regole di ogni gioco.", "Aviso: muitos jogos online têm um anti-batota que pode penalizar uma mira, cores alteradas ou uma ação sobre o processo do jogo. Verifica as regras de cada jogo." },
        ["Désactiver le mode sécurisé"] = new[] { "Turn off safe mode", "Desactivar el modo seguro", "Sicheren Modus deaktivieren", "Disattiva la modalità sicura", "Desativar o modo seguro" },
        ["Mode sécurisé activé : ces réglages sont verrouillés pour éviter un bannissement par l'anti-triche."] = new[] { "Safe mode is on: these settings are locked to avoid an anti-cheat ban.", "Modo seguro activado: estos ajustes están bloqueados para evitar un baneo del antitrampas.", "Sicherer Modus aktiv: Diese Einstellungen sind gesperrt, um einen Anti-Cheat-Bann zu vermeiden.", "Modalità sicura attiva: queste impostazioni sono bloccate per evitare un ban dell'anti-cheat.", "Modo seguro ativo: estas definições estão bloqueadas para evitar um banimento do anti-batota." },
        ["Saturation"] = new[] { "Saturation", "Saturación", "Sättigung", "Saturazione", "Saturação" },
        ["Intensité des couleurs"] = new[] { "Color intensity", "Intensidad de los colores", "Intensität der Farben", "Intensità dei colori", "Intensidade das cores" },
        ["Gamma"] = new[] { "Gamma", "Gamma", "Gamma", "Gamma", "Gama" },
        ["Éclaircit ou assombrit les tons moyens"] = new[] { "Lightens or darkens midtones", "Aclara u oscurece los tonos medios", "Hellt Mitteltöne auf oder dunkelt sie ab", "Schiarisce o scurisce i mezzitoni", "Clareia ou escurece os tons médios" },
        ["Luminosité"] = new[] { "Brightness", "Brillo", "Helligkeit", "Luminosità", "Brilho" },
        ["Luminosité globale de l'écran"] = new[] { "Overall screen brightness", "Brillo global de la pantalla", "Gesamthelligkeit des Bildschirms", "Luminosità generale dello schermo", "Brilho geral do ecrã" },
        ["Contraste"] = new[] { "Contrast", "Contraste", "Kontrast", "Contrasto", "Contraste" },
        ["Écart entre les clairs et les foncés"] = new[] { "Gap between lights and darks", "Diferencia entre claros y oscuros", "Abstand zwischen Hell und Dunkel", "Differenza tra chiari e scuri", "Diferença entre claros e escuros" },
        ["Réinitialiser les couleurs"] = new[] { "Reset colors", "Restablecer los colores", "Farben zurücksetzen", "Reimposta i colori", "Repor as cores" },
        ["Revient aux réglages d'origine"] = new[] { "Goes back to the original settings", "Vuelve a los ajustes originales", "Setzt auf die Originaleinstellungen zurück", "Torna alle impostazioni originali", "Volta às definições originais" },
        ["Réinitialiser"] = new[] { "Reset", "Restablecer", "Zurücksetzen", "Reimposta", "Repor" },
        ["Marche avec le jeu en mode fenêtré sans bordure. Les couleurs reviennent à la normale quand tu fermes l'application."] = new[] { "Works with the game in borderless windowed mode. Colors go back to normal when you close the app.", "Funciona con el juego en modo ventana sin bordes. Los colores vuelven a la normalidad al cerrar la aplicación.", "Funktioniert mit dem Spiel im randlosen Fenstermodus. Die Farben werden beim Schließen der App zurückgesetzt.", "Funziona con il gioco in modalità finestra senza bordi. I colori tornano normali alla chiusura dell'app.", "Funciona com o jogo em modo janela sem margens. As cores voltam ao normal quando fechas a aplicação." },
        ["Windows a refusé un des réglages (valeur trop extrême ?)."] = new[] { "Windows refused one of the settings (value too extreme?).", "Windows rechazó uno de los ajustes (¿valor demasiado extremo?).", "Windows hat eine Einstellung abgelehnt (Wert zu extrem?).", "Windows ha rifiutato una delle impostazioni (valore troppo estremo?).", "O Windows recusou uma das definições (valor demasiado extremo?)." },
        ["Annuler"] = new[] { "Cancel", "Cancelar", "Abbrechen", "Annulla", "Cancelar" },
        ["Garder"] = new[] { "Keep", "Conservar", "Behalten", "Mantieni", "Manter" },
        ["Résolution actuelle"] = new[] { "Current resolution", "Resolución actual", "Aktuelle Auflösung", "Risoluzione attuale", "Resolução atual" },
        ["Écran principal"] = new[] { "Main display", "Pantalla principal", "Hauptbildschirm", "Schermo principale", "Ecrã principal" },
        ["Modes disponibles"] = new[] { "Available modes", "Modos disponibles", "Verfügbare Modi", "Modalità disponibili", "Modos disponíveis" },
        ["Appliquer"] = new[] { "Apply", "Aplicar", "Anwenden", "Applica", "Aplicar" },
        ["Rétablir la résolution d'origine"] = new[] { "Restore the original resolution", "Restaurar la resolución original", "Ursprüngliche Auflösung wiederherstellen", "Ripristina la risoluzione originale", "Repor a resolução original" },
        ["Seuls les modes pris en charge par ton écran sont proposés."] = new[] { "Only modes supported by your display are listed.", "Solo se muestran los modos compatibles con tu pantalla.", "Es werden nur Modi angezeigt, die dein Bildschirm unterstützt.", "Sono mostrate solo le modalità supportate dal tuo schermo.", "Só são mostrados os modos suportados pelo teu ecrã." },
        ["Windows a refusé ce mode : "] = new[] { "Windows refused this mode: ", "Windows rechazó este modo: ", "Windows hat diesen Modus abgelehnt: ", "Windows ha rifiutato questa modalità: ", "O Windows recusou este modo: " },
        ["Résolution changée. Garder ce réglage ? Retour automatique dans {0} s."] = new[] { "Resolution changed. Keep this setting? Automatic revert in {0} s.", "Resolución cambiada. ¿Conservar este ajuste? Se revertirá automáticamente en {0} s.", "Auflösung geändert. Einstellung behalten? Automatisches Zurücksetzen in {0} s.", "Risoluzione cambiata. Mantenere questa impostazione? Ripristino automatico tra {0} s.", "Resolução alterada. Manter esta definição? Reversão automática em {0} s." },
        ["Aperçu agrandi : en jeu, le crosshair paraît plus petit."] = new[] { "Enlarged preview: in game, the crosshair looks smaller.", "Vista ampliada: en el juego, la mira se ve más pequeña.", "Vergrößerte Vorschau: Im Spiel wirkt das Fadenkreuz kleiner.", "Anteprima ingrandita: in gioco il mirino appare più piccolo.", "Pré-visualização ampliada: no jogo, a mira parece mais pequena." },
        ["Afficher à l'écran"] = new[] { "Show on screen", "Mostrar en pantalla", "Auf dem Bildschirm anzeigen", "Mostra sullo schermo", "Mostrar no ecrã" },
        ["Au centre, les clics passent à travers"] = new[] { "In the center, clicks pass through", "En el centro, los clics lo atraviesan", "In der Mitte, Klicks gehen hindurch", "Al centro, i clic lo attraversano", "Ao centro, os cliques atravessam-na" },
        ["Forme"] = new[] { "Shape", "Forma", "Form", "Forma", "Forma" },
        ["Croix"] = new[] { "Cross", "Cruz", "Kreuz", "Croce", "Cruz" },
        ["Point"] = new[] { "Dot", "Punto", "Punkt", "Punto", "Ponto" },
        ["Cercle"] = new[] { "Circle", "Círculo", "Kreis", "Cerchio", "Círculo" },
        ["Carré"] = new[] { "Square", "Cuadrado", "Quadrat", "Quadrato", "Quadrado" },
        ["Chevron"] = new[] { "Chevron", "Chevrón", "Winkel", "Chevron", "Chevron" },
        ["Style en T"] = new[] { "T style", "Estilo en T", "T-Stil", "Stile a T", "Estilo em T" },
        ["Retire la branche du haut (croix)"] = new[] { "Removes the top arm (cross)", "Quita el brazo superior (cruz)", "Entfernt den oberen Arm (Kreuz)", "Rimuove il braccio superiore (croce)", "Remove o braço superior (cruz)" },
        ["Dimensions"] = new[] { "Dimensions", "Dimensiones", "Abmessungen", "Dimensioni", "Dimensões" },
        ["Longueur"] = new[] { "Length", "Longitud", "Länge", "Lunghezza", "Comprimento" },
        ["Écart au centre"] = new[] { "Center gap", "Separación del centro", "Abstand zur Mitte", "Distanza dal centro", "Espaço ao centro" },
        ["Épaisseur"] = new[] { "Thickness", "Grosor", "Dicke", "Spessore", "Espessura" },
        ["Contour et point central"] = new[] { "Outline and center dot", "Contorno y punto central", "Kontur und Mittelpunkt", "Contorno e punto centrale", "Contorno e ponto central" },
        ["Contour"] = new[] { "Outline", "Contorno", "Kontur", "Contorno", "Contorno" },
        ["Point central"] = new[] { "Center dot", "Punto central", "Mittelpunkt", "Punto centrale", "Ponto central" },
        ["Couleur et transparence"] = new[] { "Color and transparency", "Color y transparencia", "Farbe und Transparenz", "Colore e trasparenza", "Cor e transparência" },
        ["Couleur"] = new[] { "Color", "Color", "Farbe", "Colore", "Cor" },
        ["Vert"] = new[] { "Green", "Verde", "Grün", "Verde", "Verde" },
        ["Rouge"] = new[] { "Red", "Rojo", "Rot", "Rosso", "Vermelho" },
        ["Cyan"] = new[] { "Cyan", "Cian", "Cyan", "Ciano", "Ciano" },
        ["Blanc"] = new[] { "White", "Blanco", "Weiß", "Bianco", "Branco" },
        ["Jaune"] = new[] { "Yellow", "Amarillo", "Gelb", "Giallo", "Amarelo" },
        ["Rose"] = new[] { "Pink", "Rosa", "Rosa", "Rosa", "Rosa" },
        ["Orange"] = new[] { "Orange", "Naranja", "Orange", "Arancione", "Laranja" },
        ["Bleu"] = new[] { "Blue", "Azul", "Blau", "Blu", "Azul" },
        ["Opacité"] = new[] { "Opacity", "Opacidad", "Deckkraft", "Opacità", "Opacidade" },
        ["Position"] = new[] { "Position", "Posición", "Position", "Posizione", "Posição" },
        ["Décalage horizontal"] = new[] { "Horizontal offset", "Desplazamiento horizontal", "Horizontaler Versatz", "Spostamento orizzontale", "Deslocamento horizontal" },
        ["Décalage vertical"] = new[] { "Vertical offset", "Desplazamiento vertical", "Vertikaler Versatz", "Spostamento verticale", "Deslocamento vertical" },
        ["Aperçu"] = new[] { "Preview", "Vista previa", "Vorschau", "Anteprima", "Pré-visualização" },
        ["Fond de l'aperçu"] = new[] { "Preview background", "Fondo de la vista previa", "Vorschau-Hintergrund", "Sfondo dell'anteprima", "Fundo da pré-visualização" },
        ["Désert"] = new[] { "Desert", "Desierto", "Wüste", "Deserto", "Deserto" },
        ["Nuit"] = new[] { "Night", "Noche", "Nacht", "Notte", "Noite" },
        ["Gris"] = new[] { "Gray", "Gris", "Grau", "Grigio", "Cinzento" },
        ["Utiliser une capture de mon jeu…"] = new[] { "Use a screenshot of my game…", "Usar una captura de mi juego…", "Screenshot meines Spiels verwenden…", "Usa uno screenshot del mio gioco…", "Usar uma captura do meu jogo…" },
        ["Choisis une capture d'écran de ton jeu pour voir le crosshair dans les vraies conditions."] = new[] { "Pick a screenshot of your game to see the crosshair in real conditions.", "Elige una captura de tu juego para ver la mira en condiciones reales.", "Wähle einen Screenshot deines Spiels, um das Fadenkreuz unter realen Bedingungen zu sehen.", "Scegli uno screenshot del tuo gioco per vedere il mirino in condizioni reali.", "Escolhe uma captura do teu jogo para ver a mira em condições reais." },
        ["Choisis une capture d'écran de ton jeu"] = new[] { "Choose a screenshot of your game", "Elige una captura de pantalla de tu juego", "Wähle einen Screenshot deines Spiels", "Scegli uno screenshot del tuo gioco", "Escolhe uma captura de ecrã do teu jogo" },
        ["Impossible de charger cette image."] = new[] { "Unable to load this image.", "No se pudo cargar esta imagen.", "Dieses Bild konnte nicht geladen werden.", "Impossibile caricare questa immagine.", "Não foi possível carregar esta imagem." },
        ["Réinitialiser le crosshair"] = new[] { "Reset the crosshair", "Restablecer la mira", "Fadenkreuz zurücksetzen", "Reimposta il mirino", "Repor a mira" },
        ["Mode sécurisé"] = new[] { "Safe mode", "Modo seguro", "Sicherer Modus", "Modalità sicura", "Modo seguro" },
        ["Désactive le crosshair, les réglages de couleurs et la priorité du jeu, que certains anti-triche sanctionnent."] = new[] { "Turns off the crosshair, color settings and game priority, which some anti-cheats punish.", "Desactiva la mira, los ajustes de color y la prioridad del juego, que algunos antitrampas sancionan.", "Deaktiviert Fadenkreuz, Farbeinstellungen und Spielpriorität, die manche Anti-Cheats bestrafen.", "Disattiva mirino, impostazioni colore e priorità del gioco, che alcuni anti-cheat sanzionano.", "Desativa a mira, as definições de cor e a prioridade do jogo, que alguns anti-batota penalizam." },
        ["Applications à fermer"] = new[] { "Apps to close", "Aplicaciones a cerrar", "Zu schließende Apps", "App da chiudere", "Aplicações a fechar" },
        ["Séparées par des virgules, utilisées par « Fermer les applications inutiles »."] = new[] { "Separated by commas, used by “Close unnecessary apps”.", "Separadas por comas, usadas por «Cerrar aplicaciones innecesarias».", "Durch Kommas getrennt, verwendet von „Unnötige Apps schließen“.", "Separate da virgole, usate da «Chiudi le app non necessarie».", "Separadas por vírgulas, usadas por «Fechar aplicações desnecessárias»." },
        ["Ces applications vont être fermées :"] = new[] { "These apps will be closed:", "Se cerrarán estas aplicaciones:", "Diese Apps werden geschlossen:", "Queste app verranno chiuse:", "Estas aplicações vão ser fechadas:" },
        ["Continuer ?"] = new[] { "Continue?", "¿Continuar?", "Fortfahren?", "Continuare?", "Continuar?" },
        ["Certains anti-triche sanctionnent un crosshair, des couleurs modifiées ou une action sur le processus du jeu. Désactiver le mode sécurisé ?"] = new[] { "Some anti-cheats punish a crosshair, modified colors or an action on the game process. Turn off safe mode?", "Algunos antitrampas sancionan una mira, colores modificados o una acción sobre el proceso del juego. ¿Desactivar el modo seguro?", "Manche Anti-Cheats bestrafen ein Fadenkreuz, geänderte Farben oder Eingriffe in den Spielprozess. Sicheren Modus deaktivieren?", "Alcuni anti-cheat sanzionano un mirino, colori modificati o un'azione sul processo del gioco. Disattivare la modalità sicura?", "Alguns anti-batota penalizam uma mira, cores alteradas ou uma ação sobre o processo do jogo. Desativar o modo seguro?" },
        ["Processeur"] = new[] { "Processor", "Procesador", "Prozessor", "Processore", "Processador" },
        ["Mémoire RAM"] = new[] { "Memory (RAM)", "Memoria RAM", "Arbeitsspeicher (RAM)", "Memoria RAM", "Memória RAM" },
        ["Disque"] = new[] { "Disk", "Disco", "Datenträger", "Disco", "Disco" },
        ["Réseau"] = new[] { "Network", "Red", "Netzwerk", "Rete", "Rede" },
        ["Système"] = new[] { "System", "Sistema", "System", "Sistema", "Sistema" },
        ["Utilisation"] = new[] { "Usage", "Uso", "Auslastung", "Utilizzo", "Utilização" },
        ["Mémoire partagée"] = new[] { "Shared memory", "Memoria compartida", "Gemeinsamer Speicher", "Memoria condivisa", "Memória partilhada" },
        ["Pilote"] = new[] { "Driver", "Controlador", "Treiber", "Driver", "Controlador" },
        ["Fréquence"] = new[] { "Frequency", "Frecuencia", "Takt", "Frequenza", "Frequência" },
        ["Cœurs logiques"] = new[] { "Logical cores", "Núcleos lógicos", "Logische Kerne", "Core logici", "Núcleos lógicos" },
        ["Fréquence de base"] = new[] { "Base frequency", "Frecuencia base", "Basistakt", "Frequenza base", "Frequência base" },
        ["Utilisée"] = new[] { "Used", "Usada", "Belegt", "Usata", "Utilizada" },
        ["Disponible"] = new[] { "Available", "Disponible", "Verfügbar", "Disponibile", "Disponível" },
        ["Total"] = new[] { "Total", "Total", "Gesamt", "Totale", "Total" },
        ["Mémoire validée"] = new[] { "Committed memory", "Memoria confirmada", "Zugesicherter Speicher", "Memoria impegnata", "Memória consolidada" },
        ["Activité"] = new[] { "Activity", "Actividad", "Aktivität", "Attività", "Atividade" },
        ["Lecture"] = new[] { "Read", "Lectura", "Lesen", "Lettura", "Leitura" },
        ["Écriture"] = new[] { "Write", "Escritura", "Schreiben", "Scrittura", "Escrita" },
        ["Espace utilisé"] = new[] { "Space used", "Espacio usado", "Belegter Speicher", "Spazio utilizzato", "Espaço utilizado" },
        ["Perte de paquets"] = new[] { "Packet loss", "Pérdida de paquetes", "Paketverlust", "Perdita di pacchetti", "Perda de pacotes" },
        ["Téléchargement"] = new[] { "Download", "Descarga", "Download", "Download", "Transferência" },
        ["Envoi"] = new[] { "Upload", "Subida", "Upload", "Upload", "Envio" },
        ["Processus actifs"] = new[] { "Active processes", "Procesos activos", "Aktive Prozesse", "Processi attivi", "Processos ativos" },
        ["Fermables"] = new[] { "Closable", "Cerrables", "Schließbar", "Chiudibili", "Fecháveis" },
        ["Mode jeu"] = new[] { "Game mode", "Modo juego", "Spielmodus", "Modalità gioco", "Modo de jogo" },
        ["Activé"] = new[] { "On", "Activado", "Ein", "Attivo", "Ativado" },
        ["Désactivé"] = new[] { "Off", "Desactivado", "Aus", "Disattivato", "Desativado" },
        ["Performances élevées"] = new[] { "High performance", "Alto rendimiento", "Höchstleistung", "Prestazioni elevate", "Alto desempenho" },
        ["Économie d'énergie"] = new[] { "Power saver", "Economía de energía", "Energiesparmodus", "Risparmio energia", "Poupança de energia" },
        ["Performances maximales"] = new[] { "Ultimate performance", "Máximo rendimiento", "Maximale Leistung", "Prestazioni massime", "Desempenho máximo" },
        ["Personnalisé"] = new[] { "Custom", "Personalizado", "Benutzerdefiniert", "Personalizzato", "Personalizado" },
        ["Alimentation : performances élevées"] = new[] { "Power: high performance", "Energía: alto rendimiento", "Energie: Höchstleistung", "Alimentazione: prestazioni elevate", "Energia: alto desempenho" },
        ["Alimentation : changement impossible"] = new[] { "Power: unable to change", "Energía: no se pudo cambiar", "Energie: Änderung nicht möglich", "Alimentazione: impossibile modificare", "Energia: não foi possível alterar" },
        ["{0} processus fermé(s)"] = new[] { "{0} process(es) closed", "{0} proceso(s) cerrado(s)", "{0} Prozess(e) beendet", "{0} processo/i chiuso/i", "{0} processo(s) fechado(s)" },
        ["Aucune option activée : active au moins un interrupteur."] = new[] { "No option enabled: turn on at least one switch.", "Ninguna opción activada: activa al menos un interruptor.", "Keine Option aktiv: Aktiviere mindestens einen Schalter.", "Nessuna opzione attiva: attiva almeno un interruttore.", "Nenhuma opção ativada: ativa pelo menos um interruptor." },
        ["Jeu : indique son nom dans Réglages"] = new[] { "Game: set its name in Settings", "Juego: indica su nombre en Ajustes", "Spiel: Gib den Namen in den Einstellungen an", "Gioco: indica il nome in Impostazioni", "Jogo: indica o nome em Definições" },
        ["Jeu non lancé : lance-le puis reclique sur Boost"] = new[] { "Game not running: launch it, then click Boost again", "Juego no iniciado: ábrelo y vuelve a pulsar Boost", "Spiel läuft nicht: Starte es und klicke erneut auf Boost", "Gioco non avviato: avvialo e premi di nuovo Boost", "Jogo não iniciado: abre-o e clica de novo em Boost" },
        ["Priorité du jeu : haute ({0})"] = new[] { "Game priority: high ({0})", "Prioridad del juego: alta ({0})", "Spielpriorität: hoch ({0})", "Priorità del gioco: alta ({0})", "Prioridade do jogo: alta ({0})" },
    };

    public static bool Has(string fr) => Table.ContainsKey(fr);

    /// <summary>Traduit un texte français dans la langue choisie (renvoie le texte tel quel s'il est inconnu).</summary>
    public static string T(string fr)
    {
        if (Current == "fr" || fr == null) return fr;
        if (Table.TryGetValue(fr, out var arr))
        {
            int i = Array.IndexOf(Order, Current);
            if (i >= 0 && i < arr.Length && arr[i].Length > 0) return arr[i];
        }
        return fr;
    }

    /// <summary>Traduit une valeur affichée (mot connu + unités Go/Mo en GB/MB hors français).</summary>
    public static string V(string value)
    {
        var t = T(value);
        if (Current != "fr") t = t.Replace(" Go", " GB").Replace(" Mo/s", " MB/s");
        return t;
    }
}
