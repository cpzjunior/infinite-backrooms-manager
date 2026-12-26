#:property PublishAot=false
// Generates src/InfiniteBackroomsManager/Content/Lang/{en,pt-BR,es,it,de}.json from the table below.
// Every text lives in one place with all five languages side by side, so a key can never be
// added to one language and forgotten in another. Run from the repository root:
//
//     dotnet run scripts/generate-texts.cs
//
// Rules (checked by the tests): Latin-1 characters only (the fonts have nothing else), and
// placeholders {0}, {1}... must match across languages.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

var codes = new[] { "en", "pt-BR", "es", "it", "de" };

// Key, English, Portuguese (Brazil), Spanish, Italian, German.
var texts = new (string Key, string En, string Pt, string Es, string It, string De)[]
{
    // Main menu.
    ("language.choose", "Choose your language", "Escolha seu idioma", "Elige tu idioma", "Scegli la tua lingua", "Wähle deine Sprache"),
    ("menu.subtitle", "Survive the shift", "Sobreviva ao expediente", "Sobrevive a la jornada", "Sopravvivi al turno", "Überlebe die Schicht"),
    ("menu.career", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("menu.quickShift", "Quick shift", "Turno rápido", "Turno rápido", "Turno veloce", "Schnelle Schicht"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("quit.confirm", "Quit the game?", "Sair do jogo?", "¿Salir del juego?", "Uscire dal gioco?", "Spiel beenden?"),
    ("quit.yes", "Yes, quit", "Sim, sair", "Sí, salir", "Sì, esci", "Ja, beenden"),
    ("quit.no", "Cancel", "Cancelar", "Cancelar", "Annulla", "Abbrechen"),
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),
    ("menu.hint.touch", "Tap: select  ·  Tap again or OK: confirm", "Toque: selecionar  ·  Toque de novo ou OK: confirmar", "Toque: seleccionar  ·  Otro toque u OK: confirmar", "Tocco: seleziona  ·  Altro tocco o OK: conferma", "Tippen: auswählen  ·  Nochmal oder OK: bestätigen"),

    // Options.
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.display", "Display", "Tela", "Pantalla", "Schermo", "Anzeige"),
    ("options.theme", "Theme", "Tema", "Tema", "Tema", "Farbschema"),
    ("options.visualEffects", "Motion effects", "Efeitos de movimento", "Efectos de movimiento", "Effetti di movimento", "Bewegungseffekte"),
    ("options.visualEffects.help", "Screen shake and particles. Turn them off if motion bothers you.", "Tremor de tela e partículas. Desligue se o movimento incomodar.", "Temblor de pantalla y partículas. Desactívalos si el movimiento te molesta.", "Tremolio dello schermo e particelle. Disattivali se il movimento ti disturba.", "Bildschirmwackeln und Partikel. Schalte sie aus, wenn Bewegung dich stört."),
    ("options.on", "On", "Ligado", "Sí", "Sì", "An"),
    ("options.off", "Off", "Desligado", "No", "No", "Aus"),
    ("options.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("display.windowed", "Window", "Janela", "Ventana", "Finestra", "Fenster"),
    ("display.fullscreen", "Fullscreen", "Tela cheia", "Pantalla completa", "Schermo intero", "Vollbild"),
    ("theme.Fluorescent", "Fluorescent", "Fluorescente", "Fluorescente", "Fluorescente", "Neonlicht"),
    ("theme.RetroGreen", "Retro green", "Verde retrô", "Verde retro", "Verde retrò", "Retro-Grün"),
    ("theme.Sunset", "Sunset", "Pôr do sol", "Atardecer", "Tramonto", "Sonnenuntergang"),
    ("theme.Paper", "Paper", "Papel", "Papel", "Carta", "Papier"),

    // Screenshot and video capture (F2, F3), and debug keys.
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("saves.temporary", "Saves are in a temporary folder and may be lost", "Os saves estão em uma pasta temporária e podem se perder", "Las partidas están en una carpeta temporal y pueden perderse", "I salvataggi sono in una cartella temporanea e possono andare persi", "Spielstände liegen in einem temporären Ordner und können verloren gehen"),

    // Pause.
    ("debug.hint", "F9: win the minigame  ·  F10: lose it", "F9: vencer o minijogo  ·  F10: perder", "F9: ganar el minijuego  ·  F10: perder", "F9: vinci il minigioco  ·  F10: perdi", "F9: Minispiel gewinnen  ·  F10: verlieren"),
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.quit", "Give up", "Desistir", "Rendirse", "Arrenditi", "Aufgeben"),

    // Minigames: name, the only instruction, why it was won and why it was lost.
    ("mini.Invasion", "INVASION", "INVASÃO", "INVASIÓN", "INVASIONE", "INVASION"),
    ("mini.Invasion.help", "Do not let them take the mug!", "Não deixe levarem a caneca!", "¡No dejes que se lleven la taza!", "Non lasciare che prendano la tazza!", "Sie dürfen die Tasse nicht kriegen!"),
    ("mini.Invasion.won", "The mug says thank you.", "A caneca agradece.", "La taza da las gracias.", "La tazza ringrazia.", "Die Tasse sagt danke."),
    ("mini.Invasion.lost", "They took the mug.", "Levaram a caneca.", "Se llevaron la taza.", "Hanno preso la tazza.", "Die Tasse ist weg."),
    ("mini.Hallway", "HALLWAY", "CORREDOR", "PASILLO", "CORRIDOIO", "GANG"),
    ("mini.Hallway.help", "Get what is at the end. Then run!", "Pegue o que está no fim. Depois corra!", "Toma lo que hay al final. ¡Luego corre!", "Prendi quello in fondo. Poi corri!", "Hol, was am Ende liegt. Dann lauf!"),
    ("mini.Hallway.won", "The dark is disappointed.", "A escuridão ficou decepcionada.", "La oscuridad está decepcionada.", "Il buio è deluso.", "Die Dunkelheit ist enttäuscht."),
    ("mini.Hallway.lost", "The dark was faster.", "A escuridão foi mais rápida.", "La oscuridad fue más rápida.", "Il buio è stato più veloce.", "Die Dunkelheit war schneller."),
    ("mini.Impostor", "IMPOSTOR", "IMPOSTOR", "IMPOSTOR", "IMPOSTORE", "HOCHSTAPLER"),
    ("mini.Impostor.help", "One of these is alive. Watch from afar, then stamp it!", "Um destes está vivo. Observe de longe e carimbe!", "Uno de estos está vivo. ¡Observa de lejos y séllalo!", "Uno di questi è vivo. Osserva da lontano e timbralo!", "Eins davon lebt. Beobachte es von fern und stemple!"),
    ("mini.Impostor.won", "Three impostors fired.", "Três impostores demitidos.", "Tres impostores despedidos.", "Tre impostori licenziati.", "Drei Hochstapler gefeuert."),
    ("mini.Impostor.lost", "They are still pretending.", "Eles continuam fingindo.", "Siguen fingiendo.", "Stanno ancora fingendo.", "Sie tun immer noch so."),
    ("mini.Blackout", "BLACKOUT", "APAGÃO", "APAGÓN", "BLACKOUT", "STROMAUSFALL"),
    ("mini.Blackout.help", "What you light cannot move. Hold out!", "O que você ilumina não se mexe. Aguente!", "Lo que iluminas no se mueve. ¡Aguanta!", "Quello che illumini non si muove. Resisti!", "Was du anleuchtest, steht still. Halte durch!"),
    ("mini.Blackout.won", "The light bill has been paid.", "A conta de luz foi paga.", "Se pagó la factura de la luz.", "La bolletta è stata pagata.", "Die Stromrechnung ist bezahlt."),
    ("mini.Blackout.lost", "Something tapped your shoulder.", "Alguém tocou no seu ombro.", "Algo te tocó el hombro.", "Qualcosa ti ha toccato la spalla.", "Etwas hat dir auf die Schulter getippt."),
    ("mini.Phone", "TELEPHONE", "TELEFONE", "TELÉFONO", "TELEFONO", "TELEFON"),
    ("mini.Phone.help", "Answer the phone that has no teeth!", "Atenda o telefone que não tem dentes!", "¡Contesta el teléfono que no tiene dientes!", "Rispondi al telefono che non ha denti!", "Geh an das Telefon ohne Zähne!"),
    ("mini.Phone.won", "They were all wrong numbers.", "Era tudo engano.", "Todos se equivocaron de número.", "Avevano tutti sbagliato numero.", "Alle hatten sich verwählt."),
    ("mini.Phone.lost", "Your call is important to us.", "Sua ligação é muito importante para nós.", "Su llamada es muy importante para nosotros.", "La sua chiamata è importante per noi.", "Ihr Anruf ist uns wichtig."),
    ("mini.Chairs", "CHAIRS", "CADEIRAS", "SILLAS", "SEDIE", "STÜHLE"),
    ("mini.Chairs.help", "Dodge! Make them crash into each other!", "Desvie! Faça uma bater na outra!", "¡Esquiva! ¡Haz que choquen entre sí!", "Schiva! Falle scontrare tra loro!", "Weich aus! Lass sie zusammenstoßen!"),
    ("mini.Chairs.won", "From now on everybody stands.", "De agora em diante, todos em pé.", "A partir de ahora, todos de pie.", "Da oggi si lavora in piedi.", "Ab heute wird im Stehen gearbeitet."),
    ("mini.Chairs.lost", "Please take a seat.", "Queira se sentar.", "Tome asiento, por favor.", "Si accomodi, prego.", "Bitte nehmen Sie Platz."),
    ("mini.Elevator", "ELEVATOR", "ELEVADOR", "ASCENSOR", "ASCENSORE", "AUFZUG"),
    ("mini.Elevator.help", "Stamp whoever is not human!", "Carimbe quem não é humano!", "¡Sella a quien no sea humano!", "Timbra chi non è umano!", "Stemple alle, die keine Menschen sind!"),
    ("mini.Elevator.won", "Only people got in. Probably.", "Só entraram pessoas. Provavelmente.", "Solo entraron personas. Probablemente.", "Sono entrate solo persone. Forse.", "Es kamen nur Menschen rein. Vermutlich."),
    ("mini.Elevator.lost", "Accounting has new employees.", "A contabilidade tem novos funcionários.", "Contabilidad tiene nuevos empleados.", "La contabilità ha nuovi impiegati.", "Die Buchhaltung hat neue Mitarbeiter."),
    ("mini.Copier", "BOSS: THE COPIER", "CHEFÃO: A COPIADORA", "JEFE: LA COPIADORA", "BOSS: LA FOTOCOPIATRICE", "BOSS: DER KOPIERER"),
    ("mini.Copier.help", "Do not lose sight of the real one. Stamp it!", "Não perca a verdadeira de vista. Carimbe!", "No pierdas de vista a la verdadera. ¡Séllala!", "Non perdere di vista quella vera. Timbrala!", "Behalte den echten im Auge. Stemple ihn!"),
    ("mini.Copier.won", "Paper jam. Forever.", "Atolamento de papel. Para sempre.", "Atasco de papel. Para siempre.", "Carta inceppata. Per sempre.", "Papierstau. Für immer."),
    ("mini.Fire", "FIRE", "INCÊNDIO", "INCENDIO", "INCENDIO", "FEUER"),
    ("mini.Fire.help", "Stamp the flames before they spread!", "Carimbe as chamas antes que se espalhem!", "¡Sella las llamas antes de que se extiendan!", "Timbra le fiamme prima che si diffondano!", "Stemple die Flammen, bevor sie sich ausbreiten!"),
    ("mini.Fire.won", "The firemen are here. They brought marshmallows.", "Os bombeiros chegaram. Trouxeram marshmallow.", "Llegaron los bomberos. Trajeron malvaviscos.", "I pompieri sono qui. Con i marshmallow.", "Die Feuerwehr ist da. Mit Marshmallows."),
    ("mini.Fire.lost", "The archive is now fully digital.", "O arquivo agora é totalmente digital.", "El archivo ya es totalmente digital.", "Ora l'archivio è del tutto digitale.", "Das Archiv ist jetzt komplett digital."),
    ("mini.Maze", "MAZE", "LABIRINTO", "LABERINTO", "LABIRINTO", "LABYRINTH"),
    ("mini.Maze.help", "Find the green door. The walls move!", "Ache a porta verde. As paredes mudam!", "Busca la puerta verde. ¡Las paredes cambian!", "Trova la porta verde. I muri si spostano!", "Finde die grüne Tür. Die Wände wandern!"),
    ("mini.Maze.won", "You found the exit. It leads back inside.", "Você achou a saída. Ela leva para dentro.", "Encontraste la salida. Lleva adentro.", "Hai trovato l'uscita. Porta dentro.", "Du hast den Ausgang gefunden. Er führt hinein."),
    ("mini.Maze.lost", "You live here now.", "Agora você mora aqui.", "Ahora vives aquí.", "Adesso abiti qui.", "Du wohnst jetzt hier."),
    ("mini.Meeting", "ENDLESS MEETING", "REUNIÃO INFINITA", "REUNIÓN INFINITA", "RIUNIONE INFINITA", "ENDLOSES MEETING"),
    ("mini.Meeting.help", "Dodge the words until the meeting ends!", "Desvie das palavras até a reunião acabar!", "¡Esquiva las palabras hasta el final!", "Schiva le parole fino alla fine!", "Weich den Wörtern aus, bis es vorbei ist!"),
    ("mini.Meeting.won", "It could have been an e-mail.", "Podia ter sido um e-mail.", "Podría haber sido un correo.", "Bastava un'e-mail.", "Eine E-Mail hätte gereicht."),
    ("mini.Meeting.lost", "You volunteered for a project.", "Você se ofereceu para um projeto.", "Te ofreciste para un proyecto.", "Ti sei offerto per un progetto.", "Du hast dich für ein Projekt gemeldet."),
    ("mini.Demon", "BOSS: THE DEMON", "CHEFÃO: O DEMÔNIO", "JEFE: EL DEMONIO", "BOSS: IL DEMONE", "BOSS: DER DÄMON"),
    ("mini.Demon.help", "Steal his mug. If he sees you move, you burn!", "Roube a caneca. Se ele vir você andar, queima!", "Róbale la taza. ¡Si te ve moverte, ardes!", "Ruba la tazza. Se ti vede muovere, bruci!", "Klau seine Tasse. Sieht er dich gehen, brennst du!"),
    ("mini.Demon.won", "He will need another mug. And a hug.", "Ele vai precisar de outra caneca. E de um abraço.", "Necesitará otra taza. Y un abrazo.", "Gli serve un'altra tazza. E un abbraccio.", "Er braucht eine neue Tasse. Und eine Umarmung."),
    ("mini.Demon.lost", "Well done. Literally.", "Você ficou bem passado.", "Quedaste bien hecho.", "Sei ben cotto.", "Du bist gut durch."),
    ("mini.Copier.lost", "You have been copied.", "Você foi copiado.", "Te han copiado.", "Sei stato copiato.", "Du wurdest kopiert."),
    ("mini.word.0", "SYNERGY", "SINERGIA", "SINERGIA", "SINERGIA", "SYNERGIE"),
    ("mini.word.1", "ALIGNMENT", "ALINHAR", "ALINEAR", "ALLINEARE", "ABSTIMMEN"),
    ("mini.word.2", "KPI", "KPI", "KPI", "KPI", "KPI"),
    ("mini.word.3", "DEADLINE", "PRAZO", "PLAZO", "SCADENZA", "DEADLINE"),
    ("mini.word.4", "BRAINSTORM", "BRAINSTORM", "BRAINSTORM", "BRAINSTORM", "BRAINSTORM"),
    ("mini.word.5", "FEEDBACK", "FEEDBACK", "FEEDBACK", "FEEDBACK", "FEEDBACK"),
    ("mini.word.6", "MINDSET", "MINDSET", "MINDSET", "MINDSET", "MINDSET"),
    ("mini.word.7", "PIPELINE", "PIPELINE", "PIPELINE", "PIPELINE", "PIPELINE"),
    ("mini.word.8", "ROADMAP", "ROADMAP", "ROADMAP", "ROADMAP", "ROADMAP"),
    ("mini.word.9", "WORKSHOP", "WORKSHOP", "WORKSHOP", "WORKSHOP", "WORKSHOP"),
    ("mini.word.10", "LEVERAGE", "ALAVANCAR", "POTENCIAR", "SFRUTTARE", "SKALIEREN"),
    ("mini.word.11", "QUESTIONS?", "DÚVIDAS?", "¿DUDAS?", "DOMANDE?", "FRAGEN?"),
    ("mini.next", "Next shift", "Próximo expediente", "Siguiente jornada", "Prossimo turno", "Nächste Schicht"),
    ("mini.controls", "Walk: arrows or WASD  ·  Stamp: E or Space", "Andar: setas ou WASD  ·  Carimbar: E ou Espaço", "Andar: flechas o WASD  ·  Sellar: E o Espacio", "Cammina: frecce o WASD  ·  Timbra: E o Spazio", "Gehen: Pfeile oder WASD  ·  Stempeln: E oder Leertaste"),
    ("mini.controls.touch", "Walk: left thumb  ·  Stamp: tap the right side", "Andar: polegar esquerdo  ·  Carimbar: toque no lado direito", "Andar: pulgar izquierdo  ·  Sellar: toca el lado derecho", "Cammina: pollice sinistro  ·  Timbra: tocca il lato destro", "Gehen: linker Daumen  ·  Stempeln: rechte Seite antippen"),
    ("mini.run", "RUN!", "CORRA!", "¡CORRE!", "CORRI!", "LAUF!"),
    ("mini.warnings", "Warnings", "Advertências", "Advertencias", "Richiami", "Verwarnungen"),
    ("mini.lost", "WARNING!", "ADVERTÊNCIA!", "¡ADVERTENCIA!", "RICHIAMO!", "VERWARNUNG!"),
    ("mini.won", "APPROVED!", "APROVADO!", "¡APROBADO!", "APPROVATO!", "GENEHMIGT!"),
    ("mini.penalty", "Innocent! -{0} s", "Inocente! -{0} s", "¡Inocente! -{0} s", "Innocente! -{0} s", "Unschuldig! -{0} s"),
    ("mini.result", "Minigames won: {0} of {1}", "Minijogos vencidos: {0} de {1}", "Minijuegos ganados: {0} de {1}", "Minigiochi vinti: {0} di {1}", "Gewonnene Minispiele: {0} von {1}"),
    ("mini.end.perfect", "Not a single mistake. Management suspects you are not human.", "Nenhum erro. A gerência suspeita que você não é humano.", "Ni un error. La gerencia sospecha que no eres humano.", "Nessun errore. La direzione sospetta che tu non sia umano.", "Kein einziger Fehler. Die Leitung hält dich nicht für menschlich."),
    ("mini.end.passed", "You survived the day. Tomorrow is the same day.", "Você sobreviveu ao expediente. Amanhã é o mesmo dia.", "Sobreviviste a la jornada. Mañana es el mismo día.", "Sei sopravvissuto alla giornata. Domani è lo stesso giorno.", "Du hast den Tag überstanden. Morgen ist derselbe Tag."),
    ("mini.end.rejected", "Zero of everything. At least it is consistent.", "Zero em tudo. Pelo menos é coerente.", "Cero en todo. Al menos es coherente.", "Zero su tutto. Almeno è coerente.", "Null in allem. Immerhin konsequent."),
    ("mini.end.fired", "Three warnings. Please return your forehead stamp.", "Três advertências. Favor devolver o carimbo de testa.", "Tres advertencias. Devuelve el sello de frentes, por favor.", "Tre richiami. Si prega di restituire il timbro da fronte.", "Drei Verwarnungen. Bitte gib den Stirnstempel zurück."),
    ("mini.again", "Again", "De novo", "Otra vez", "Ancora", "Nochmal"),

    // Career.
    ("career.title", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("career.reset", "Reset career progress", "Apagar progresso da carreira", "Borrar progreso de la carrera", "Azzera la carriera", "Karriere zurücksetzen"),
    ("career.resetConfirm", "Press again to erase", "Pressione de novo para apagar", "Pulsa otra vez para borrar", "Premi di nuovo per cancellare", "Nochmal drücken zum Löschen"),
    ("career.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    ("end.fired", "YOU ARE FIRED", "VOCÊ FOI DEMITIDO", "ESTÁS DESPEDIDO", "SEI LICENZIATO", "DU BIST GEFEUERT"),

    // Audit report.
    ("result.title", "AUDIT REPORT", "RELATÓRIO DE AUDITORIA", "INFORME DE AUDITORÍA", "RAPPORTO DI REVISIONE", "PRÜFBERICHT"),
    ("result.approved", "APPROVED", "APROVADO", "APROBADO", "APPROVATO", "GENEHMIGT"),
    ("result.rejected", "REJECTED", "REPROVADO", "RECHAZADO", "BOCCIATO", "ABGELEHNT"),
    ("result.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    ("career.locked", "Pass the previous shift to open this one.", "Passe no expediente anterior para abrir este.", "Supera la jornada anterior para abrir esta.", "Supera il turno precedente per aprire questo.", "Bestehe die vorige Schicht, um diese zu öffnen."),
    ("career.stars", "No warnings: 3 stars. One: 2. Two: 1.", "Sem advertências: 3 estrelas. Uma: 2. Duas: 1.", "Sin advertencias: 3 estrellas. Una: 2. Dos: 1.", "Nessun richiamo: 3 stelle. Uno: 2. Due: 1.", "Keine Verwarnung: 3 Sterne. Eine: 2. Zwei: 1."),
    ("career.help", "Eight short shifts. Each one ends with a boss.", "Oito expedientes curtos. Todos terminam com um chefão.", "Ocho jornadas cortas. Todas terminan con un jefe.", "Otto turni brevi. Ognuno finisce con un boss.", "Acht kurze Schichten. Jede endet mit einem Boss."),
    ("career.reset.help", "Erases all stars. Settings are kept.", "Apaga todas as estrelas. As opções são mantidas.", "Borra todas las estrellas. Las opciones se conservan.", "Cancella tutte le stelle. Le opzioni restano.", "Löscht alle Sterne. Die Optionen bleiben."),

    // Shifts of the career: name and what the notice board says.
    ("shift.FirstDay", "First Day", "Primeiro dia", "Primer día", "Primo giorno", "Erster Tag"),
    ("shift.FirstDay.help", "Your only duty is to guard a mug.", "Sua única função é vigiar uma caneca.", "Tu única tarea es vigilar una taza.", "Il tuo unico compito è sorvegliare una tazza.", "Deine einzige Aufgabe: eine Tasse bewachen."),
    ("shift.CallCenter", "Call Center", "Central de atendimento", "Centro de llamadas", "Call center", "Callcenter"),
    ("shift.CallCenter.help", "Somebody is calling from inside the building.", "Alguém está ligando de dentro do prédio.", "Alguien llama desde dentro del edificio.", "Qualcuno chiama da dentro l'edificio.", "Jemand ruft aus dem Gebäude an."),
    ("shift.NewHires", "New Hires", "Novos contratados", "Nuevos empleados", "Nuovi assunti", "Neue Kollegen"),
    ("shift.NewHires.help", "Human Resources forgot to check for humans.", "O RH esqueceu de conferir quem é humano.", "Recursos Humanos olvidó revisar si eran humanos.", "Le Risorse Umane non hanno controllato se erano umani.", "Die Personalabteilung hat nicht geprüft, wer ein Mensch ist."),
    ("shift.Furniture", "Angry Furniture", "Móveis revoltados", "Muebles furiosos", "Mobili furiosi", "Wütende Möbel"),
    ("shift.Furniture.help", "The chairs read their contract.", "As cadeiras leram o contrato.", "Las sillas leyeron su contrato.", "Le sedie hanno letto il contratto.", "Die Stühle haben ihren Vertrag gelesen."),
    ("shift.FireDrill", "Fire Drill", "Treino de incêndio", "Simulacro de incendio", "Prova antincendio", "Brandschutzübung"),
    ("shift.FireDrill.help", "It is only a drill. The fire does not know.", "É só um treino. O fogo não sabe disso.", "Es solo un simulacro. El fuego no lo sabe.", "È solo una prova. Il fuoco non lo sa.", "Nur eine Übung. Das Feuer weiß es nicht."),
    ("shift.Renovation", "Renovation", "Prédio em reforma", "Edificio en obras", "Lavori in corso", "Umbau"),
    ("shift.Renovation.help", "The building is renovating itself.", "O prédio está se reformando sozinho.", "El edificio se reforma solo.", "L'edificio si ristruttura da solo.", "Das Gebäude baut sich selbst um."),
    ("shift.MeetingDay", "Meeting Day", "Dia de reunião", "Día de reunión", "Giorno di riunioni", "Meeting-Tag"),
    ("shift.MeetingDay.help", "Agenda: the agenda.", "Pauta: a pauta.", "Orden del día: el orden del día.", "Ordine del giorno: l'ordine del giorno.", "Tagesordnung: die Tagesordnung."),
    ("shift.GrandAudit", "The Grand Audit", "A grande auditoria", "La gran auditoría", "La grande revisione", "Die große Prüfung"),
    ("shift.GrandAudit.help", "Two bosses. Neither of them read your report.", "Dois chefões. Nenhum leu o seu relatório.", "Dos jefes. Ninguno leyó tu informe.", "Due boss. Nessuno ha letto il tuo rapporto.", "Zwei Bosse. Keiner hat deinen Bericht gelesen."),

    // Quick shift.
    ("quick.title", "Quick shift", "Turno rápido", "Turno rápido", "Turno veloce", "Schnelle Schicht"),
    ("quick.minigame", "Minigame", "Minijogo", "Minijuego", "Minigioco", "Minispiel"),
    ("quick.draw", "Random", "Sorteio", "Al azar", "A caso", "Zufall"),
    ("quick.draw.help", "Nothing repeats until you have seen them all.", "Nada se repete até você ver todos.", "Nada se repite hasta que los veas todos.", "Nessuna ripetizione finché non li vedi tutti.", "Nichts wiederholt sich, bis du alle gesehen hast."),
    ("quick.count", "How many", "Quantos", "Cuántos", "Quanti", "Wie viele"),
    ("quick.count.help", "Only for a random shift.", "Só vale para o sorteio.", "Solo para el turno al azar.", "Solo per il turno a caso.", "Nur bei Zufall."),
    ("quick.level", "Difficulty", "Dificuldade", "Dificultad", "Difficoltà", "Schwierigkeit"),
    ("quick.level.normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("quick.level.hard", "Hard", "Difícil", "Difícil", "Difficile", "Schwer"),
    ("quick.boss", "Boss", "Chefão", "Jefe", "Boss", "Boss"),
    ("quick.boss.help", "Ends the shift with the copier or the demon.", "Fecha o turno com a copiadora ou o demônio.", "Cierra el turno con la copiadora o el demonio.", "Chiude il turno con la fotocopiatrice o il demone.", "Am Ende wartet der Kopierer oder der Dämon."),
    ("quick.start", "Clock in", "Bater o ponto", "Fichar", "Timbra il cartellino", "Einstempeln"),
    ("quick.start.help", "Quick shifts give no stars.", "Turnos rápidos não dão estrelas.", "Los turnos rápidos no dan estrellas.", "I turni veloci non danno stelle.", "Schnelle Schichten geben keine Sterne."),
    ("quick.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
};

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "InfiniteBackroomsManager", "Content", "Lang");
Directory.CreateDirectory(folder);

var seen = new HashSet<string>();
foreach (var entry in texts)
{
    if (!seen.Add(entry.Key))
    {
        throw new InvalidOperationException($"Duplicate key: {entry.Key}");
    }
}

// Keep accents readable in the files instead of \u00e9 escapes.
var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
for (var language = 0; language < codes.Length; language++)
{
    var table = new Dictionary<string, string>();
    foreach (var entry in texts)
    {
        table[entry.Key] = language switch
        {
            0 => entry.En,
            1 => entry.Pt,
            2 => entry.Es,
            3 => entry.It,
            _ => entry.De,
        };
    }

    var path = Path.Combine(folder, $"{codes[language]}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(table, options) + "\n");
    Console.WriteLine($"{path}: {table.Count} texts");
}
