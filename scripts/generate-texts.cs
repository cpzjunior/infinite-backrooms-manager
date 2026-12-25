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
    ("menu.subtitle", "Entity-proof audit", "Auditoria à prova de entidades", "Auditoría a prueba de entidades", "Revisione a prova di entità", "Entitätensichere Prüfung"),
    ("menu.career", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("menu.quickShift", "Quick shift", "Turno rápido", "Turno rápido", "Turno veloce", "Schnelle Schicht"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),

    // Options.
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.control", "Controls", "Controles", "Controles", "Comandi", "Steuerung"),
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
    ("control.keyboard", "Keyboard", "Teclado", "Teclado", "Tastiera", "Tastatur"),
    ("control.gamepad", "Gamepad", "Controle", "Mando", "Gamepad", "Gamepad"),
    ("control.disconnected", "{0} (not connected)", "{0} (desconectado)", "{0} (desconectado)", "{0} (non collegato)", "{0} (nicht verbunden)"),
    ("control.keyboard.help", "Arrows/WASD: walk  ·  E: use  ·  Q: stamp  ·  T: tape  ·  P: pause", "Setas/WASD: andar  ·  E: usar  ·  Q: carimbo  ·  T: fita  ·  P: pausa", "Flechas/WASD: andar  ·  E: usar  ·  Q: sello  ·  T: cinta  ·  P: pausa", "Frecce/WASD: cammina  ·  E: usa  ·  Q: timbro  ·  T: nastro  ·  P: pausa", "Pfeile/WASD: gehen  ·  E: benutzen  ·  Q: Stempel  ·  T: Klebeband  ·  P: Pause"),
    ("control.gamepad.help", "Stick: walk  ·  A: use  ·  X: stamp  ·  Y: tape  ·  Start: pause", "Analógico: andar  ·  A: usar  ·  X: carimbo  ·  Y: fita  ·  Start: pausa", "Stick: andar  ·  A: usar  ·  X: sello  ·  Y: cinta  ·  Start: pausa", "Levetta: cammina  ·  A: usa  ·  X: timbro  ·  Y: nastro  ·  Start: pausa", "Stick: gehen  ·  A: benutzen  ·  X: Stempel  ·  Y: Klebeband  ·  Start: Pause"),

    // Screenshot and video capture (F2, F3), and debug keys.
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("debug.hint", "F9: pass the shift  ·  F10: get fired", "F9: passar no turno  ·  F10: ser demitido", "F9: superar el turno  ·  F10: ser despedido", "F9: supera il turno  ·  F10: fatti licenziare", "F9: Schicht bestehen  ·  F10: gefeuert werden"),

    // Pause.
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("pause.quit", "Give up", "Desistir", "Rendirse", "Arrenditi", "Aufgeben"),

    // Career.
    ("career.title", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("career.needs", "Needs {0} stars", "Exige {0} estrelas", "Pide {0} estrellas", "Servono {0} stelle", "Braucht {0} Sterne"),
    ("career.needs.one", "Needs {0} star", "Exige {0} estrela", "Pide {0} estrella", "Serve {0} stella", "Braucht {0} Stern"),
    ("career.reset", "Reset career progress", "Apagar progresso da carreira", "Borrar progreso de la carrera", "Azzera la carriera", "Karriere zurücksetzen"),
    ("career.resetConfirm", "Press again to erase", "Pressione de novo para apagar", "Pulsa otra vez para borrar", "Premi di nuovo per cancellare", "Nochmal drücken zum Löschen"),
    ("career.reset.help", "Erases stars and records. Settings are kept.", "Apaga estrelas e recordes. As opções são mantidas.", "Borra estrellas y récords. Las opciones se conservan.", "Cancella stelle e record. Le opzioni restano.", "Löscht Sterne und Rekorde. Die Einstellungen bleiben."),
    ("career.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("career.help", "Each shift gives up to three stars: deliver the orders, fill the shelves, and pass the audit without a single discrepancy. Stars open new shifts.", "Cada turno dá até três estrelas: entregue os pedidos, encha as prateleiras e passe na auditoria sem nenhuma divergência. Estrelas abrem novos turnos.", "Cada turno da hasta tres estrellas: entrega los pedidos, llena los estantes y supera la auditoría sin una sola discrepancia. Las estrellas abren nuevos turnos.", "Ogni turno dà fino a tre stelle: consegna gli ordini, riempi gli scaffali e supera la revisione senza una sola discrepanza. Le stelle aprono nuovi turni.", "Jede Schicht gibt bis zu drei Sterne: Liefere die Bestellungen, fülle die Regale und bestehe die Prüfung ohne eine einzige Abweichung. Sterne öffnen neue Schichten."),
    ("career.locked.help", "Collect {0} stars to open this shift.", "Junte {0} estrelas para abrir este turno.", "Reúne {0} estrellas para abrir este turno.", "Raccogli {0} stelle per aprire questo turno.", "Sammle {0} Sterne, um diese Schicht zu öffnen."),
    ("career.locked.help.one", "Collect {0} star to open this shift.", "Junte {0} estrela para abrir este turno.", "Reúne {0} estrella para abrir este turno.", "Raccogli {0} stella per aprire questo turno.", "Sammle {0} Stern, um diese Schicht zu öffnen."),
    ("career.best", "Best score: {0}", "Melhor pontuação: {0}", "Mejor puntuación: {0}", "Miglior punteggio: {0}", "Bestwert: {0}"),

    // What the stars ask for.
    ("goal.orders", "Deliver {0} orders", "Entregar {0} pedidos", "Entregar {0} pedidos", "Consegnare {0} ordini", "{0} Bestellungen liefern"),
    ("goal.stock", "{0} objects on the right shelves", "{0} objetos nas prateleiras certas", "{0} objetos en los estantes correctos", "{0} oggetti sugli scaffali giusti", "{0} Objekte in den richtigen Regalen"),
    ("goal.clean", "Not a single discrepancy", "Nenhuma divergência", "Ninguna discrepancia", "Nessuna discrepanza", "Keine einzige Abweichung"),

    // Shifts: name, card, what is new, memo from management and remark of the auditors.
    ("shift.FirstDay", "First Day", "Primeiro dia", "Primer día", "Primo giorno", "Erster Tag"),
    ("shift.FirstDay.description", "Three shelves, honest signs and nobody around. Probably.", "Três prateleiras, placas honestas e ninguém por perto. Provavelmente.", "Tres estantes, señales honestas y nadie cerca. Probablemente.", "Tre scaffali, cartelli onesti e nessuno in giro. Probabilmente.", "Drei Regale, ehrliche Schilder und niemand in der Nähe. Vermutlich."),
    ("shift.FirstDay.help", "Leave through any door and look for objects. Bring them to the desk, write their category on the form and put them on that shelf. When an order arrives, take a matching object to the counter. The arrow in each room points to the storeroom.", "Saia por qualquer porta e procure objetos. Leve-os à mesa, escreva a categoria na ficha e guarde-os na prateleira certa. Quando chegar um pedido, leve um objeto daquela categoria ao balcão. A seta de cada sala aponta para o almoxarifado.", "Sal por cualquier puerta y busca objetos. Llévalos al escritorio, escribe su categoría en la ficha y ponlos en ese estante. Cuando llegue un pedido, lleva un objeto de esa categoría al mostrador. La flecha de cada sala apunta al almacén.", "Esci da una porta qualsiasi e cerca oggetti. Portali alla scrivania, scrivi la categoria sulla scheda e mettili su quello scaffale. Quando arriva un ordine, porta al banco un oggetto di quella categoria. La freccia in ogni stanza indica il magazzino.", "Geh durch eine beliebige Tür und such Objekte. Bring sie zum Schreibtisch, trag ihre Kategorie ein und stell sie ins passende Regal. Kommt eine Bestellung, bring ein passendes Objekt zum Tresen. Der Pfeil in jedem Raum zeigt zum Lager."),
    ("intro.FirstDay", "Welcome to the storeroom. The previous manager left in a hurry, through a wall. Your contract is permanent. We mean that literally.", "Bem-vindo ao almoxarifado. O gerente anterior saiu com pressa, por uma parede. Seu contrato é permanente. No sentido literal.", "Bienvenido al almacén. El encargado anterior se fue con prisa, por una pared. Tu contrato es permanente. Lo decimos en sentido literal.", "Benvenuto in magazzino. Il responsabile precedente è uscito di fretta, da un muro. Il tuo contratto è permanente. In senso letterale.", "Willkommen im Lager. Dein Vorgänger ging in Eile, und zwar durch eine Wand. Dein Vertrag ist unbefristet. Das meinen wir wörtlich."),
    ("outro.FirstDay", "The auditors found no serious errors. They looked disappointed.", "Os auditores não acharam erros graves. Pareciam decepcionados.", "Los auditores no hallaron errores graves. Parecían decepcionados.", "I revisori non hanno trovato errori gravi. Sembravano delusi.", "Die Prüfer fanden keine groben Fehler. Sie wirkten enttäuscht."),
    ("shift.HummingHall", "The Humming Hall", "O salão que zumbe", "El salón que zumba", "La sala che ronza", "Der summende Saal"),
    ("shift.HummingHall.description", "A fourth shelf, and objects two rooms away. Bring tape.", "Uma quarta prateleira e objetos a duas salas de distância. Leve fita.", "Un cuarto estante y objetos a dos salas de distancia. Lleva cinta.", "Un quarto scaffale e oggetti a due stanze di distanza. Porta il nastro.", "Ein viertes Regal und Objekte zwei Räume weit weg. Nimm Klebeband mit."),
    ("shift.HummingHall.help", "Some objects hum: they have a shelf of their own. Objects now appear up to two rooms away; the bar at the top shows the last one reported, by direction and distance. Tape leaves an arrow on the floor, pointing where you look.", "Alguns objetos zumbem: eles têm prateleira própria. Agora há objetos a até duas salas; a barra no alto mostra o último avistado, com direção e distância. A fita deixa no chão uma seta que aponta para onde você olha.", "Algunos objetos zumban: tienen su propio estante. Ahora hay objetos hasta a dos salas; la barra de arriba muestra el último avistado, con dirección y distancia. La cinta deja en el suelo una flecha que apunta hacia donde miras.", "Alcuni oggetti ronzano: hanno uno scaffale tutto loro. Ora ci sono oggetti fino a due stanze di distanza; la barra in alto mostra l'ultimo avvistato, con direzione e distanza. Il nastro lascia a terra una freccia nella direzione in cui guardi.", "Manche Objekte summen: Sie haben ein eigenes Regal. Objekte liegen nun bis zu zwei Räume entfernt; die Leiste oben zeigt das zuletzt gemeldete mit Richtung und Entfernung. Klebeband hinterlässt einen Pfeil in deiner Blickrichtung."),
    ("intro.HummingHall", "Staff report a constant hum in the corridors. Maintenance checked the lamps. The lamps are fine. The hum asked to be transferred to storage.", "Funcionários relatam um zumbido constante nos corredores. A manutenção checou as lâmpadas. Elas estão bem. O zumbido pediu transferência para o estoque.", "El personal informa de un zumbido constante en los pasillos. Mantenimiento revisó las lámparas. Están bien. El zumbido pidió el traslado al almacén.", "Il personale segnala un ronzio costante nei corridoi. La manutenzione ha controllato le lampade. Stanno bene. Il ronzio ha chiesto il trasferimento in magazzino.", "Das Personal meldet ein ständiges Summen in den Gängen. Die Technik hat die Lampen geprüft. Den Lampen geht es gut. Das Summen bat um Versetzung ins Lager."),
    ("outro.HummingHall", "The hum was filed. The silence is now being investigated.", "O zumbido foi arquivado. Agora investigam o silêncio.", "El zumbido fue archivado. Ahora investigan el silencio.", "Il ronzio è stato archiviato. Ora si indaga sul silenzio.", "Das Summen wurde abgelegt. Nun wird die Stille untersucht."),
    ("shift.LostAndFound", "Lost and Found", "Achados e perdidos", "Objetos perdidos", "Oggetti smarriti", "Fundbüro"),
    ("shift.LostAndFound.description", "The Borrower takes things. It always means to return them.", "O Emprestador leva coisas. Sempre com a intenção de devolver.", "El Prestamista se lleva cosas. Siempre piensa devolverlas.", "Il Prestatore prende le cose. Ha sempre intenzione di restituirle.", "Der Ausleiher nimmt Dinge mit. Er will sie immer zurückgeben."),
    ("shift.LostAndFound.help", "When the alarm sounds, somebody is in the storeroom. Stamp it with a big red DENIED before the red bar fills, or catch it while it carries something. If it escapes, follow the packing peanuts: the object is a room or two away.", "Quando o alarme tocar, há alguém no almoxarifado. Carimbe um belo INDEFERIDO antes que a barra vermelha encha, ou alcance-o enquanto carrega algo. Se ele fugir, siga os flocos de isopor: o objeto está a uma ou duas salas.", "Cuando suene la alarma, hay alguien en el almacén. Ponle un gran sello de DENEGADO antes de que se llene la barra roja, o atrápalo mientras carga algo. Si escapa, sigue las bolitas de embalaje: el objeto está a una o dos salas.", "Quando suona l'allarme, c'è qualcuno in magazzino. Timbralo con un bel RESPINTO prima che la barra rossa si riempia, o prendilo mentre trasporta qualcosa. Se scappa, segui le palline di polistirolo: l'oggetto è a una o due stanze.", "Beim Alarm ist jemand im Lager. Stemple ihm ein großes ABGELEHNT auf, bevor der rote Balken voll ist, oder fang ihn, solange er etwas trägt. Entkommt er, folge den Verpackungsflocken: Das Objekt liegt ein bis zwei Räume weiter."),
    ("intro.LostAndFound", "Something tall has been taking office supplies. It leaves thank-you notes, so Human Resources considers it a model employee. Stop it anyway.", "Algo alto tem levado material de escritório. Deixa bilhetes de agradecimento, então o RH o considera um funcionário exemplar. Impeça-o mesmo assim.", "Algo alto se lleva material de oficina. Deja notas de agradecimiento, así que Recursos Humanos lo considera un empleado modelo. Detenlo igualmente.", "Qualcosa di alto porta via la cancelleria. Lascia biglietti di ringraziamento, quindi le Risorse Umane lo ritengono un impiegato modello. Fermalo lo stesso.", "Etwas Großes nimmt Büromaterial mit. Es hinterlässt Dankeskarten, daher gilt es der Personalabteilung als vorbildlich. Halte es trotzdem auf."),
    ("outro.LostAndFound", "The Borrower appealed the decision. The appeal was borrowed.", "O Emprestador recorreu da decisão. O recurso foi emprestado.", "El Prestamista apeló la decisión. La apelación fue prestada.", "Il Prestatore ha fatto ricorso. Il ricorso è stato preso in prestito.", "Der Ausleiher legte Einspruch ein. Der Einspruch wurde ausgeliehen."),
    ("shift.NewManual", "Revised Manual", "Manual revisado", "Manual revisado", "Manuale rivisto", "Neues Handbuch"),
    ("shift.NewManual.description", "Objects with two symptoms. Only the order of the manual decides.", "Objetos com dois sintomas. Só a ordem do manual decide.", "Objetos con dos síntomas. Solo decide el orden del manual.", "Oggetti con due sintomi. Decide solo l'ordine del manuale.", "Objekte mit zwei Symptomen. Nur die Reihenfolge im Handbuch zählt."),
    ("shift.NewManual.help", "An object may breathe and drip at once. Read the manual on the form from top to bottom: the first line that applies is the category. The order changes every shift. A wrong label comes back from the counter, or ruins the audit.", "Um objeto pode respirar e pingar ao mesmo tempo. Leia o manual da ficha de cima para baixo: a primeira linha que valer é a categoria. A ordem muda a cada turno. Etiqueta errada volta do balcão ou estraga a auditoria.", "Un objeto puede respirar y gotear a la vez. Lee el manual de la ficha de arriba abajo: la primera línea que se cumpla es la categoría. El orden cambia en cada turno. Una etiqueta errónea vuelve del mostrador o arruina la auditoría.", "Un oggetto può respirare e gocciolare insieme. Leggi il manuale sulla scheda dall'alto in basso: la prima riga che vale è la categoria. L'ordine cambia a ogni turno. Un'etichetta sbagliata torna dal banco o rovina la revisione.", "Ein Objekt kann zugleich atmen und tropfen. Lies das Handbuch auf dem Formular von oben nach unten: Die erste Zeile, die zutrifft, ist die Kategorie. Die Reihenfolge wechselt jede Schicht. Falsche Etiketten kommen zurück oder ruinieren die Prüfung."),
    ("intro.NewManual", "The classification manual has been revised. The revision has been revised too. Please disregard this memo, which will be revised.", "O manual de classificação foi revisado. A revisão também foi revisada. Favor desconsiderar este memorando, que será revisado.", "El manual de clasificación ha sido revisado. La revisión también. Por favor, ignora este memorando, que será revisado.", "Il manuale di classificazione è stato rivisto. Anche la revisione è stata rivista. Si prega di ignorare questa nota, che sarà rivista.", "Das Handbuch wurde überarbeitet. Die Überarbeitung ebenfalls. Bitte ignoriere dieses Schreiben, es wird überarbeitet."),
    ("outro.NewManual", "Your labels were correct at the time of printing.", "Suas etiquetas estavam corretas na hora da impressão.", "Tus etiquetas eran correctas en el momento de imprimirlas.", "Le tue etichette erano corrette al momento della stampa.", "Deine Etiketten waren zum Zeitpunkt des Drucks korrekt."),
    ("shift.PowerSaving", "Power Saving", "Economia de energia", "Ahorro de energía", "Risparmio energetico", "Energiesparen"),
    ("shift.PowerSaving.description", "The lights go out on a schedule. Nobody has seen the schedule.", "As luzes se apagam conforme um cronograma. Ninguém viu o cronograma.", "Las luces se apagan según un horario. Nadie ha visto el horario.", "Le luci si spengono secondo un orario. Nessuno ha visto l'orario.", "Das Licht geht nach Plan aus. Den Plan hat niemand gesehen."),
    ("shift.PowerSaving.help", "During a blackout you only see what is close to your lantern. Objects glow a little and entities have bright eyes. If you are far away when it starts, the way back is easier with tape on the floor. The lights return after a few seconds.", "No apagão você só enxerga o que está perto da sua lanterna. Objetos brilham um pouco e entidades têm olhos claros. Se estiver longe quando começar, é mais fácil voltar com fita no chão. A luz volta em alguns segundos.", "En el apagón solo ves lo que está cerca de tu linterna. Los objetos brillan un poco y las entidades tienen ojos claros. Si estás lejos cuando empieza, es más fácil volver con cinta en el suelo. La luz vuelve en unos segundos.", "Durante il blackout vedi solo ciò che è vicino alla tua lanterna. Gli oggetti brillano un poco e le entità hanno occhi chiari. Se sei lontano quando inizia, tornare è più facile con il nastro a terra. La luce torna dopo qualche secondo.", "Bei Stromausfall siehst du nur, was nah an deiner Laterne ist. Objekte glimmen ein wenig, und Entitäten haben helle Augen. Bist du dann weit weg, hilft Klebeband am Boden auf dem Rückweg. Nach einigen Sekunden kommt das Licht zurück."),
    ("intro.PowerSaving", "To reduce costs, darkness will now be used for up to 14 seconds at a time. The darkness has been informed and is looking forward to it.", "Para reduzir custos, usaremos escuridão por até 14 segundos de cada vez. A escuridão foi avisada e está ansiosa para começar.", "Para reducir costes, se usará oscuridad hasta 14 segundos cada vez. La oscuridad ha sido informada y lo espera con ilusión.", "Per ridurre i costi useremo l'oscurità fino a 14 secondi alla volta. L'oscurità è stata avvisata e non vede l'ora.", "Um Kosten zu sparen, nutzen wir nun bis zu 14 Sekunden Dunkelheit am Stück. Die Dunkelheit wurde informiert und freut sich darauf."),
    ("outro.PowerSaving", "Energy savings: 4%. Employees missing in the dark: also 4%.", "Economia de energia: 4%. Funcionários sumidos no escuro: também 4%.", "Ahorro de energía: 4%. Empleados perdidos en la oscuridad: también 4%.", "Energia risparmiata: 4%. Impiegati dispersi nel buio: sempre 4%.", "Energie gespart: 4%. Im Dunkeln vermisstes Personal: auch 4%."),
    ("shift.TidyNeighbor", "The Tidy Neighbor", "O vizinho caprichoso", "El vecino ordenado", "Il vicino ordinato", "Ordentlicher Nachbar"),
    ("shift.TidyNeighbor.description", "The Rearranger puts everything where it looks better.", "O Arrumador põe tudo onde acha mais bonito.", "El Reordenador pone todo donde le parece más bonito.", "Il Riordinatore mette tutto dove sta meglio.", "Der Umräumer stellt alles dorthin, wo es hübscher aussieht."),
    ("shift.TidyNeighbor.help", "The Rearranger moves objects to the wrong shelf. They keep their label, so compare the tag with the color of the shelf. At a shelf, your hand always takes what does not belong there first. A misfiled object counts against you in the audit.", "O Arrumador leva objetos para a prateleira errada. A etiqueta continua neles: compare-a com a cor da prateleira. Em cada prateleira, sua mão pega primeiro o que não pertence a ela. Objeto fora do lugar conta contra você na auditoria.", "El Reordenador lleva objetos al estante equivocado. Conservan su etiqueta: compárala con el color del estante. En cada estante, tu mano toma primero lo que no pertenece allí. Un objeto fuera de sitio cuenta en tu contra en la auditoría.", "Il Riordinatore sposta gli oggetti sullo scaffale sbagliato. L'etichetta resta: confrontala con il colore dello scaffale. A ogni scaffale la tua mano prende prima ciò che è fuori posto. Un oggetto fuori posto pesa contro di te nella revisione.", "Der Umräumer stellt Objekte ins falsche Regal. Ihr Etikett bleibt: Vergleiche es mit der Farbe des Regals. Am Regal greift deine Hand zuerst nach dem, was nicht dorthin gehört. Falsch abgelegte Objekte zählen in der Prüfung gegen dich."),
    ("intro.TidyNeighbor", "A filing cabinet has started to reorganize the shelves by feeling. It holds a diploma in interior design and will not listen to reason.", "Um arquivo de aço começou a reorganizar as prateleiras por sentimento. Tem diploma em design de interiores e não ouve a razão.", "Un archivador ha empezado a reorganizar los estantes por sentimientos. Tiene un diploma en interiorismo y no atiende a razones.", "Uno schedario ha iniziato a riordinare gli scaffali a sentimento. Ha un diploma in design d'interni e non sente ragioni.", "Ein Aktenschrank ordnet die Regale neuerdings nach Gefühl. Er hat ein Diplom in Innenarchitektur und lässt nicht mit sich reden."),
    ("outro.TidyNeighbor", "The cabinet called your shelves \"a cry for help\". Management disagrees.", "O arquivo chamou suas prateleiras de \"um pedido de socorro\". A gerência discorda.", "El archivador llamó a tus estantes \"un grito de auxilio\". La gerencia discrepa.", "Lo schedario ha definito i tuoi scaffali \"un grido d'aiuto\". La direzione dissente.", "Der Schrank nannte deine Regale \"einen Hilferuf\". Die Leitung widerspricht."),
    ("shift.MovingWalls", "Moving Walls", "Paredes móveis", "Paredes móviles", "Pareti mobili", "Wandernde Wände"),
    ("shift.MovingWalls.description", "The corridors shift and some signs lie. Tape holds a room in place.", "Os corredores mudam e algumas placas mentem. A fita segura a sala no lugar.", "Los pasillos cambian y algunas señales mienten. La cinta fija la sala.", "I corridoi si spostano e alcuni cartelli mentono. Il nastro tiene ferma la stanza.", "Die Gänge verschieben sich, manche Schilder lügen. Klebeband hält einen Raum fest."),
    ("shift.MovingWalls.help", "Every few seconds walls and shortcuts change in every room nobody is looking at. A room with tape never changes. Some signs point the wrong way: trust your own arrows. From every room, one door always leads closer to the storeroom.", "De tempos em tempos, paredes e atalhos mudam em toda sala que ninguém está olhando. Sala com fita nunca muda. Algumas placas apontam errado: confie nas suas setas. Em toda sala, uma porta sempre leva para mais perto do almoxarifado.", "Cada pocos segundos cambian paredes y atajos en toda sala que nadie mira. Una sala con cinta nunca cambia. Algunas señales apuntan mal: confía en tus flechas. En cada sala, una puerta siempre lleva más cerca del almacén.", "Ogni tanto pareti e scorciatoie cambiano in ogni stanza che nessuno guarda. Una stanza con il nastro non cambia mai. Alcuni cartelli sbagliano: fidati delle tue frecce. In ogni stanza una porta porta sempre più vicino al magazzino.", "Regelmäßig ändern sich Wände und Abkürzungen in jedem Raum, den niemand ansieht. Räume mit Klebeband ändern sich nie. Manche Schilder zeigen falsch: Vertrau deinen Pfeilen. In jedem Raum führt eine Tür näher zum Lager."),
    ("intro.MovingWalls", "The building is being renovated. No contractor was hired. If you see a corridor moving, look at it firmly until it stops.", "O prédio está em reforma. Nenhuma empreiteira foi contratada. Se vir um corredor se mexendo, encare-o com firmeza até ele parar.", "El edificio está en obras. No se contrató a nadie. Si ves un pasillo moverse, míralo con firmeza hasta que pare.", "L'edificio è in ristrutturazione. Nessuna ditta è stata assunta. Se vedi un corridoio muoversi, fissalo con decisione finché si ferma.", "Das Gebäude wird renoviert. Es wurde keine Firma beauftragt. Siehst du einen Gang wandern, starr ihn an, bis er aufhört."),
    ("outro.MovingWalls", "The floor plan was updated. It is now a circle.", "A planta do prédio foi atualizada. Agora é um círculo.", "El plano del edificio fue actualizado. Ahora es un círculo.", "La pianta dell'edificio è stata aggiornata. Ora è un cerchio.", "Der Grundriss wurde aktualisiert. Er ist jetzt ein Kreis."),
    ("shift.LunchBreak", "Lunch Break", "Hora do almoço", "Hora del almuerzo", "Pausa pranzo", "Mittagspause"),
    ("shift.LunchBreak.description", "The Gnawer is hungry, and everything has corners.", "O Roedor está com fome, e tudo tem quinas.", "El Roedor tiene hambre, y todo tiene esquinas.", "Il Roditore ha fame, e tutto ha degli angoli.", "Der Nager hat Hunger, und alles hat Ecken."),
    ("shift.LunchBreak.help", "The Gnawer chews objects right on the shelf, slowly, one after another. A damaged object has a red crack: it cannot be delivered and counts as a discrepancy. Carry it to the desk to repair it with one piece of tape. Save some tape for this.", "O Roedor mastiga objetos na própria prateleira, devagar, um após o outro. Objeto danificado tem uma rachadura vermelha: não pode ser entregue e conta como divergência. Leve-o à mesa e conserte com um pedaço de fita. Guarde fita para isso.", "El Roedor mastica objetos en el propio estante, despacio, uno tras otro. Un objeto dañado tiene una grieta roja: no se puede entregar y cuenta como discrepancia. Llévalo al escritorio y repáralo con un trozo de cinta. Guarda cinta para esto.", "Il Roditore mastica gli oggetti sullo scaffale, piano, uno dopo l'altro. Un oggetto rovinato ha una crepa rossa: non si può consegnare e vale come discrepanza. Portalo alla scrivania e riparalo con un pezzo di nastro. Tienine da parte.", "Der Nager kaut die Objekte direkt im Regal an, langsam, eins nach dem anderen. Beschädigte haben einen roten Riss: Sie sind nicht lieferbar und zählen als Abweichung. Repariere sie am Schreibtisch mit einem Stück Klebeband. Heb dir welches auf."),
    ("intro.LunchBreak", "The cafeteria has been closed since it could not be found. Something in the corridors has made other arrangements for lunch.", "O refeitório fechou porque ninguém mais o encontrou. Algo nos corredores já se organizou para almoçar em outro lugar.", "La cafetería cerró porque nadie logró encontrarla. Algo en los pasillos ya se ha organizado para comer en otro sitio.", "La mensa è chiusa perché nessuno riesce a trovarla. Qualcosa nei corridoi si è già organizzato per il pranzo.", "Die Kantine ist geschlossen, da sie nicht mehr auffindbar ist. Etwas in den Gängen hat das Mittagessen anderweitig geregelt."),
    ("outro.LunchBreak", "The Gnawer left a review: \"crunchy, a bit dusty, four stars\".", "O Roedor deixou uma avaliação: \"crocante, meio empoeirado, quatro estrelas\".", "El Roedor dejó una reseña: \"crujiente, algo polvoriento, cuatro estrellas\".", "Il Roditore ha lasciato una recensione: \"croccante, un po' polveroso, quattro stelle\".", "Der Nager hinterließ eine Bewertung: \"knusprig, etwas staubig, vier Sterne\"."),
    ("shift.CarbonCopy", "Carbon Copy", "Cópia carbono", "Copia al carbón", "Carta carbone", "Durchschlag"),
    ("shift.CarbonCopy.description", "Objects that exist twice, and a shelf for them.", "Objetos que existem duas vezes, e uma prateleira para eles.", "Objetos que existen dos veces, y un estante para ellos.", "Oggetti che esistono due volte, e uno scaffale per loro.", "Objekte, die es zweimal gibt, und ein Regal dafür."),
    ("shift.CarbonCopy.help", "Objects that flicker between two places are paradoxical. Besides, copies appear on the shelves now and then: identical, but without a label. Take them to the desk and catalog them. Unregistered they are a discrepancy; registered, they are free stock.", "Objetos que tremulam entre dois lugares são paradoxais. Além disso, às vezes surgem cópias nas prateleiras: idênticas, mas sem etiqueta. Leve-as à mesa e catalogue. Sem registro, são divergência; registradas, são estoque de graça.", "Los objetos que parpadean entre dos lugares son paradójicos. Además, a veces aparecen copias en los estantes: idénticas, pero sin etiqueta. Llévalas al escritorio y catalógalas. Sin registro son una discrepancia; registradas, existencias gratis.", "Gli oggetti che oscillano tra due posti sono paradossali. Inoltre ogni tanto compaiono copie sugli scaffali: identiche, ma senza etichetta. Portale alla scrivania e catalogale. Non registrate sono una discrepanza; registrate, scorte gratis.", "Objekte, die zwischen zwei Orten flackern, sind paradox. Außerdem tauchen ab und zu Kopien in den Regalen auf: identisch, aber ohne Etikett. Katalogisiere sie am Schreibtisch. Ohne Eintrag sind sie eine Abweichung, mit Eintrag ein Geschenk."),
    ("intro.CarbonCopy", "Congratulations on your second anniversary with us, which is also your first. Please sign both copies of yourself.", "Parabéns pelo seu segundo aniversário na empresa, que também é o primeiro. Favor assinar as duas vias de você mesmo.", "Felicidades por tu segundo aniversario con nosotros, que también es el primero. Por favor, firma las dos copias de ti mismo.", "Congratulazioni per il tuo secondo anniversario con noi, che è anche il primo. Si prega di firmare entrambe le copie di te stesso.", "Glückwunsch zu deinem zweiten Dienstjubiläum, das zugleich dein erstes ist. Bitte unterschreibe beide Ausfertigungen von dir."),
    ("outro.CarbonCopy", "Two auditors came. It was the same auditor.", "Vieram dois auditores. Era o mesmo auditor.", "Vinieron dos auditores. Era el mismo auditor.", "Sono venuti due revisori. Era lo stesso revisore.", "Es kamen zwei Prüfer. Es war derselbe Prüfer."),
    ("shift.GrandAudit", "The Grand Audit", "A grande auditoria", "La gran auditoría", "La grande revisione", "Die große Prüfung"),
    ("shift.GrandAudit.description", "Everything at once. Management will be watching from somewhere.", "Tudo ao mesmo tempo. A gerência vai observar, de algum lugar.", "Todo a la vez. La gerencia observará desde algún lugar.", "Tutto insieme. La direzione osserverà, da qualche parte.", "Alles auf einmal. Die Leitung schaut von irgendwo aus zu."),
    ("shift.GrandAudit.help", "Five shelves, three kinds of visitors that may come in pairs, blackouts, moving walls, lying signs and copies. Stay close to the storeroom, stamp early and keep tape for repairs. In the last minute, forget new objects and put the shelves in order.", "Cinco prateleiras, três tipos de visitantes que podem vir em dupla, apagões, paredes móveis, placas mentirosas e cópias. Fique perto do almoxarifado, carimbe cedo e guarde fita para consertos. No último minuto, esqueça objetos novos e arrume as prateleiras.", "Cinco estantes, tres tipos de visitantes que pueden venir en pareja, apagones, paredes móviles, señales falsas y copias. Quédate cerca del almacén, sella pronto y guarda cinta para reparar. En el último minuto, olvida los objetos nuevos y ordena los estantes.", "Cinque scaffali, tre tipi di visitatori anche in coppia, blackout, pareti mobili, cartelli bugiardi e copie. Resta vicino al magazzino, timbra presto e tieni il nastro per le riparazioni. Nell'ultimo minuto lascia stare gli oggetti nuovi e riordina gli scaffali.", "Fünf Regale, drei Arten von Besuchern, auch zu zweit, Stromausfälle, wandernde Wände, falsche Schilder und Kopien. Bleib nah am Lager, stemple früh und heb Klebeband auf. In der letzten Minute zählen keine neuen Objekte mehr, nur Ordnung."),
    ("intro.GrandAudit", "The Grand Audit is today. It was also yesterday. Results will be announced last week. Good luck.", "A grande auditoria é hoje. Também foi ontem. Os resultados saem na semana passada. Boa sorte.", "La gran auditoría es hoy. También fue ayer. Los resultados se anunciarán la semana pasada. Buena suerte.", "La grande revisione è oggi. È stata anche ieri. I risultati usciranno la settimana scorsa. Buona fortuna.", "Die große Prüfung ist heute. Sie war auch gestern. Die Ergebnisse kommen letzte Woche. Viel Glück."),
    ("outro.GrandAudit", "You have been promoted to manager of the storeroom. Welcome to your first day.", "Você foi promovido a gerente do almoxarifado. Bem-vindo ao seu primeiro dia.", "Has sido ascendido a encargado del almacén. Bienvenido a tu primer día.", "Sei stato promosso a responsabile del magazzino. Benvenuto al tuo primo giorno.", "Du wurdest zum Lagerleiter befördert. Willkommen an deinem ersten Tag."),
    ("outro.quick", "Overtime was approved, then forgotten.", "As horas extras foram aprovadas e depois esquecidas.", "Las horas extra fueron aprobadas y luego olvidadas.", "Gli straordinari sono stati approvati, poi dimenticati.", "Die Überstunden wurden genehmigt und dann vergessen."),
    ("outro.failed", "Too few orders were delivered. The customers do not exist, but they are very disappointed.", "Poucos pedidos foram entregues. Os clientes não existem, mas estão muito decepcionados.", "Se entregaron muy pocos pedidos. Los clientes no existen, pero están muy decepcionados.", "Troppo pochi ordini consegnati. I clienti non esistono, ma sono molto delusi.", "Zu wenige Bestellungen geliefert. Die Kunden existieren nicht, sind aber sehr enttäuscht."),
    ("outro.fired", "You were fired for the third complaint. The exit is down the corridor. It has always been down the corridor.", "Você foi demitido na terceira reclamação. A saída fica no fim do corredor. Sempre ficou no fim do corredor.", "Te despidieron a la tercera queja. La salida está al fondo del pasillo. Siempre ha estado al fondo del pasillo.", "Sei stato licenziato al terzo reclamo. L'uscita è in fondo al corridoio. È sempre stata in fondo al corridoio.", "Nach der dritten Beschwerde wurdest du gefeuert. Der Ausgang ist am Ende des Gangs. Da war er schon immer."),

    // Memo screen.
    ("intro.shift", "Shift {0}", "Turno {0}", "Turno {0}", "Turno {0}", "Schicht {0}"),
    ("intro.memo", "INTERNAL MEMO", "MEMORANDO INTERNO", "MEMORANDO INTERNO", "NOTA INTERNA", "INTERNE MITTEILUNG"),
    ("intro.start", "Clock in", "Bater o ponto", "Fichar", "Timbra il cartellino", "Einstempeln"),
    ("intro.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    // Categories, symptoms (as lines of the manual) and objects.
    ("category.Ordinary", "Ordinary", "Comum", "Común", "Normale", "Normal"),
    ("category.Living", "Living", "Vivo", "Vivo", "Vivo", "Lebendig"),
    ("category.Damp", "Damp", "Úmido", "Húmedo", "Umido", "Feucht"),
    ("category.Humming", "Humming", "Zumbidor", "Zumbador", "Ronzante", "Summend"),
    ("category.Paradoxical", "Paradoxical", "Paradoxal", "Paradójico", "Paradossale", "Paradox"),
    ("symptom.Ordinary", "None of these: ordinary", "Nada disso: comum", "Nada de esto: común", "Niente di ciò: normale", "Nichts davon: normal"),
    ("symptom.Living", "It breathes: living", "Respira: vivo", "Respira: vivo", "Respira: vivo", "Es atmet: lebendig"),
    ("symptom.Damp", "It drips: damp", "Pinga: úmido", "Gotea: húmedo", "Gocciola: umido", "Es tropft: feucht"),
    ("symptom.Humming", "It hums: humming", "Zumbe: zumbidor", "Zumba: zumbador", "Ronza: ronzante", "Es summt: summend"),
    ("symptom.Paradoxical", "It flickers: paradoxical", "Tremula: paradoxal", "Parpadea: paradójico", "Oscilla: paradossale", "Es flackert: paradox"),
    ("object.Chair", "Office chair", "Cadeira", "Silla de oficina", "Sedia da ufficio", "Bürostuhl"),
    ("object.Lamp", "Desk lamp", "Luminária", "Lámpara", "Lampada", "Schreibtischlampe"),
    ("object.Phone", "Telephone", "Telefone", "Teléfono", "Telefono", "Telefon"),
    ("object.Clock", "Wall clock", "Relógio", "Reloj de pared", "Orologio", "Wanduhr"),
    ("object.Mug", "Coffee mug", "Caneca", "Taza de café", "Tazza", "Kaffeetasse"),
    ("object.Stapler", "Stapler", "Grampeador", "Grapadora", "Cucitrice", "Tacker"),
    ("object.Plant", "Potted plant", "Vaso de planta", "Planta", "Pianta in vaso", "Topfpflanze"),
    ("object.Door", "Very small door", "Porta minúscula", "Puerta diminuta", "Porta minuscola", "Winzige Tür"),
    ("form.title", "CATALOG FORM 27-B", "FICHA DE CATÁLOGO 27-B", "FICHA DE CATÁLOGO 27-B", "SCHEDA DI CATALOGO 27-B", "KATALOGFORMULAR 27-B"),
    ("form.manual", "Manual: the first line that applies", "Manual: vale a primeira linha certa", "Manual: vale la primera que se cumpla", "Manuale: vale la prima riga giusta", "Handbuch: Die erste passende Zeile gilt"),
    ("form.hint", "Left/right and use, or 1 to 5  ·  Esc: put it away", "Esquerda/direita e usar, ou 1 a 5  ·  Esc: fechar", "Izquierda/derecha y usar, o 1 a 5  ·  Esc: cerrar", "Sinistra/destra e usa, o da 1 a 5  ·  Esc: chiudi", "Links/rechts und benutzen, oder 1 bis 5  ·  Esc: weglegen"),

    // HUD: captions (short!), hints of the use button and reasons why it does nothing.
    ("hud.time", "Time", "Tempo", "Tiempo", "Tempo", "Zeit"),
    ("hud.delivered", "Delivered", "Entregues", "Entregas", "Consegne", "Geliefert"),
    ("hud.complaints", "Complaints", "Reclamações", "Quejas", "Reclami", "Beschwerden"),
    ("hud.hands", "Hands", "Mãos", "Manos", "Mani", "Hände"),
    ("hud.stamp", "Stamp", "Carimbo", "Sello", "Timbro", "Stempel"),
    ("hud.tape", "Tape", "Fita", "Cinta", "Nastro", "Klebeband"),
    ("hud.sighting", "Last seen", "Avistado", "Avistado", "Avvistato", "Gemeldet"),
    ("use.PickUp", "Pick up", "Pegar", "Recoger", "Raccogli", "Aufheben"),
    ("use.Catalog", "Catalog", "Catalogar", "Catalogar", "Cataloga", "Katalogisieren"),
    ("use.Repair", "Repair (1 tape)", "Consertar (1 fita)", "Reparar (1 cinta)", "Ripara (1 nastro)", "Reparieren (1 Klebeband)"),
    ("use.Store", "Store", "Guardar", "Guardar", "Riponi", "Einräumen"),
    ("use.Take", "Take", "Retirar", "Tomar", "Prendi", "Nehmen"),
    ("use.Deliver", "Deliver", "Entregar", "Entregar", "Consegna", "Liefern"),
    ("denied.HandsFull", "Your hands are full", "Mãos ocupadas", "Tienes las manos llenas", "Hai le mani piene", "Deine Hände sind voll"),
    ("denied.NeedsLabel", "Catalog it at the desk first", "Catalogue na mesa primeiro", "Primero catalógalo en el escritorio", "Prima catalogalo alla scrivania", "Erst am Schreibtisch katalogisieren"),
    ("denied.WrongShelf", "Its label belongs to another shelf", "A etiqueta é de outra prateleira", "Su etiqueta es de otro estante", "L'etichetta è di un altro scaffale", "Das Etikett gehört zu einem anderen Regal"),
    ("denied.ShelfFull", "This shelf is full", "Prateleira cheia", "Este estante está lleno", "Questo scaffale è pieno", "Dieses Regal ist voll"),
    ("denied.NoSuchOrder", "Nobody ordered this", "Ninguém pediu isto", "Nadie pidió esto", "Nessuno l'ha ordinato", "Das hat niemand bestellt"),
    ("denied.NeedsRepair", "Damaged: repair it at the desk", "Danificado: conserte na mesa", "Dañado: repáralo en el escritorio", "Rovinato: riparalo alla scrivania", "Beschädigt: am Schreibtisch reparieren"),
    ("denied.NoTape", "No tape left", "Acabou a fita", "No queda cinta", "Nastro finito", "Kein Klebeband mehr"),

    // Announcements during a shift.
    ("entity.Borrower", "The Borrower", "O Emprestador", "El Prestamista", "Il Prestatore", "Der Ausleiher"),
    ("entity.Rearranger", "The Rearranger", "O Arrumador", "El Reordenador", "Il Riordinatore", "Der Umräumer"),
    ("entity.Gnawer", "The Gnawer", "O Roedor", "El Roedor", "Il Roditore", "Der Nager"),
    ("side.North", "north", "norte", "norte", "nord", "Norden"),
    ("side.East", "east", "leste", "este", "est", "Osten"),
    ("side.South", "south", "sul", "sur", "sud", "Süden"),
    ("side.West", "west", "oeste", "oeste", "ovest", "Westen"),
    ("banner.arrived", "{0} is in the storeroom!", "{0} está no almoxarifado!", "¡{0} está en el almacén!", "{0} è in magazzino!", "{0} ist im Lager!"),
    ("banner.stolen", "Stolen! It left by the {0} door", "Roubo! Saiu pela porta {0}", "¡Robo! Salió por la puerta {0}", "Furto! È uscito dalla porta {0}", "Gestohlen! Es floh nach {0}"),
    ("banner.misplaced", "Something is on the wrong shelf", "Algo está na prateleira errada", "Algo está en el estante equivocado", "Qualcosa è sullo scaffale sbagliato", "Etwas steht im falschen Regal"),
    ("banner.gnawed", "An object was chewed", "Um objeto foi mastigado", "Un objeto fue mordisqueado", "Un oggetto è stato rosicchiato", "Ein Objekt wurde angenagt"),
    ("banner.recovered", "DENIED! It dropped the object", "INDEFERIDO! Largou o objeto", "¡DENEGADO! Soltó el objeto", "RESPINTO! Ha lasciato l'oggetto", "ABGELEHNT! Es ließ das Objekt fallen"),
    ("banner.stamped", "DENIED!", "INDEFERIDO!", "¡DENEGADO!", "RESPINTO!", "ABGELEHNT!"),
    ("banner.delivered", "Order delivered", "Pedido entregue", "Pedido entregado", "Ordine consegnato", "Bestellung geliefert"),
    ("banner.quota", "Quota reached! Now mind the shelves", "Meta atingida! Agora cuide das prateleiras", "¡Cuota cumplida! Ahora cuida los estantes", "Quota raggiunta! Ora pensa agli scaffali", "Soll erfüllt! Jetzt achte auf die Regale"),
    ("banner.returned", "Returned: the label was wrong", "Devolvido: a etiqueta estava errada", "Devuelto: la etiqueta era incorrecta", "Restituito: etichetta sbagliata", "Zurück: Das Etikett war falsch"),
    ("banner.complaint", "Order expired: a complaint", "Pedido vencido: uma reclamação", "Pedido vencido: una queja", "Ordine scaduto: un reclamo", "Bestellung verfallen: eine Beschwerde"),
    ("banner.blackout", "Blackout!", "Apagão!", "¡Apagón!", "Blackout!", "Stromausfall!"),
    ("banner.shifted", "The corridors have moved", "Os corredores mudaram", "Los pasillos han cambiado", "I corridoi si sono spostati", "Die Gänge haben sich verschoben"),
    ("banner.duplicated", "An impossible copy: {0}", "Uma cópia impossível: {0}", "Una copia imposible: {0}", "Una copia impossibile: {0}", "Eine unmögliche Kopie: {0}"),
    ("end.passed", "SHIFT COMPLETE", "TURNO CONCLUÍDO", "TURNO COMPLETADO", "TURNO COMPLETATO", "SCHICHT GESCHAFFT"),
    ("end.failed", "NOT ENOUGH ORDERS", "FALTARAM PEDIDOS", "FALTARON PEDIDOS", "ORDINI INSUFFICIENTI", "ZU WENIG GELIEFERT"),
    ("end.fired", "YOU ARE FIRED", "VOCÊ FOI DEMITIDO", "ESTÁS DESPEDIDO", "SEI LICENZIATO", "DU BIST GEFEUERT"),

    // Audit report.
    ("result.title", "AUDIT REPORT", "RELATÓRIO DE AUDITORIA", "INFORME DE AUDITORÍA", "RAPPORTO DI REVISIONE", "PRÜFBERICHT"),
    ("result.delivered", "Orders delivered", "Pedidos entregues", "Pedidos entregados", "Ordini consegnati", "Bestellungen geliefert"),
    ("result.complaints", "Complaints", "Reclamações", "Quejas", "Reclami", "Beschwerden"),
    ("result.correct", "Correctly stored", "Guardados corretamente", "Bien guardados", "Riposti correttamente", "Richtig gelagert"),
    ("result.misfiled", "On the wrong shelf", "Na prateleira errada", "En el estante equivocado", "Sullo scaffale sbagliato", "Im falschen Regal"),
    ("result.unregistered", "Without a label", "Sem etiqueta", "Sin etiqueta", "Senza etichetta", "Ohne Etikett"),
    ("result.damaged", "Damaged", "Danificados", "Dañados", "Rovinati", "Beschädigt"),
    ("result.missing", "Missing", "Ausentes", "Faltantes", "Mancanti", "Vermisst"),
    ("result.points", "Points", "Pontos", "Puntos", "Punti", "Punkte"),
    ("result.star.orders", "Orders delivered", "Pedidos entregues", "Pedidos entregados", "Ordini consegnati", "Geliefert"),
    ("result.star.stock", "Shelves stocked", "Estoque cheio", "Estantes llenos", "Scaffali pieni", "Regale gefüllt"),
    ("result.star.clean", "No discrepancies", "Sem divergências", "Sin discrepancias", "Nessuna discrepanza", "Keine Abweichung"),
    ("result.approved", "APPROVED", "APROVADO", "APROBADO", "APPROVATO", "GENEHMIGT"),
    ("result.rejected", "REJECTED", "REPROVADO", "RECHAZADO", "BOCCIATO", "ABGELEHNT"),
    ("result.newBest", "New best score!", "Novo recorde!", "¡Nuevo récord!", "Nuovo record!", "Neuer Rekord!"),
    ("result.unlocked", "Unlocked: {0}", "Liberado: {0}", "Desbloqueado: {0}", "Sbloccato: {0}", "Freigeschaltet: {0}"),
    ("result.quickNote", "Quick shifts give no stars.", "Turnos rápidos não dão estrelas.", "Los turnos rápidos no dan estrellas.", "I turni veloci non danno stelle.", "Schnelle Schichten geben keine Sterne."),
    ("result.next", "Next: {0}", "Próximo: {0}", "Siguiente: {0}", "Avanti: {0}", "Weiter: {0}"),
    ("result.retry", "Try again", "Tentar de novo", "Reintentar", "Riprova", "Nochmal"),
    ("result.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),

    // Quick shift.
    ("quick.title", "Quick shift", "Turno rápido", "Turno rápido", "Turno veloce", "Schnelle Schicht"),
    ("quick.minutes", "Minutes", "Minutos", "Minutos", "Minuti", "Minuten"),
    ("quick.categories", "Categories", "Categorias", "Categorías", "Categorie", "Kategorien"),
    ("quick.range", "Distance (rooms)", "Distância (salas)", "Distancia (salas)", "Distanza (stanze)", "Entfernung (Räume)"),
    ("quick.visitors", "Visitors", "Visitantes", "Visitantes", "Visitatori", "Besucher"),
    ("quick.tricky", "Two symptoms", "Dois sintomas", "Dos síntomas", "Due sintomi", "Zwei Symptome"),
    ("quick.phenomena", "Phenomena", "Fenômenos", "Fenómenos", "Fenomeni", "Phänomene"),
    ("quick.start", "Clock in", "Bater o ponto", "Fichar", "Timbra il cartellino", "Einstempeln"),
    ("quick.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("quick.minutes.help", "The goals grow with the length of the shift.", "As metas crescem com a duração do turno.", "Las metas crecen con la duración del turno.", "Gli obiettivi crescono con la durata del turno.", "Die Ziele wachsen mit der Länge der Schicht."),
    ("quick.categories.help", "How many shelves are in use.", "Quantas prateleiras estão em uso.", "Cuántos estantes están en uso.", "Quanti scaffali sono in uso.", "Wie viele Regale benutzt werden."),
    ("quick.range.help", "How far from the storeroom objects appear.", "A que distância do almoxarifado os objetos surgem.", "A qué distancia del almacén aparecen los objetos.", "A che distanza dal magazzino compaiono gli oggetti.", "Wie weit vom Lager entfernt Objekte auftauchen."),
    ("quick.visitors.help", "The Borrower, the Rearranger and the Gnawer. Crowded: two at a time, and faster.", "O Emprestador, o Arrumador e o Roedor. Lotado: dois de cada vez, e mais rápidos.", "El Prestamista, el Reordenador y el Roedor. Lleno: de dos en dos, y más rápidos.", "Il Prestatore, il Riordinatore e il Roditore. Affollato: due alla volta, e più veloci.", "Der Ausleiher, der Umräumer und der Nager. Überfüllt: zu zweit und schneller."),
    ("quick.tricky.help", "Misleading objects and a manual in a different order.", "Objetos enganosos e um manual em outra ordem.", "Objetos engañosos y un manual en otro orden.", "Oggetti ingannevoli e un manuale in un altro ordine.", "Irreführende Objekte und ein Handbuch in anderer Reihenfolge."),
    ("quick.phenomena.help", "Blackouts, moving corridors, lying signs and impossible copies.", "Apagões, corredores que mudam, placas mentirosas e cópias impossíveis.", "Apagones, pasillos que cambian, señales falsas y copias imposibles.", "Blackout, corridoi mobili, cartelli bugiardi e copie impossibili.", "Stromausfälle, wandernde Gänge, falsche Schilder und unmögliche Kopien."),
    ("quick.start.help", "Quick shifts give no stars.", "Turnos rápidos não dão estrelas.", "Los turnos rápidos no dan estrellas.", "I turni veloci non danno stelle.", "Schnelle Schichten geben keine Sterne."),
    ("quick.back.help", "Your choices are saved.", "Suas escolhas ficam salvas.", "Tus elecciones se guardan.", "Le tue scelte vengono salvate.", "Deine Auswahl wird gespeichert."),
    ("visitors.None", "None", "Nenhum", "Ninguno", "Nessuno", "Keine"),
    ("visitors.Few", "Few", "Poucos", "Pocos", "Pochi", "Wenige"),
    ("visitors.Normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("visitors.Crowded", "Crowded", "Lotado", "Lleno", "Affollato", "Überfüllt"),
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
