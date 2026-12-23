using System.Collections.Generic;
namespace SquashClash.Core.Localization
{
    // The texts themselves, one key per line in both languages. Spanish is the game's text as it was before English (spec 2026-12-11-ingles).
    internal static class LocStrings
    {
        internal static readonly Dictionary<string,string> Spanish=new Dictionary<string,string>(),English=new Dictionary<string,string>();
        private static void T(string key,string spanish,string english){Spanish.Add(key,spanish);English.Add(key,english);}
        static LocStrings()
        {
            T("credits.display","Barlow Condensed","Barlow Condensed");
            const string displayCopyright = "Copyright 2017 The Barlow Project Authors (https://github.com/jpt/barlow)";
            T("credits.displayCopyright",displayCopyright,displayCopyright);
            T("menu.player","Tu jugador","Your player");
            T("picker.title","Elige a tu jugador","Choose your player");
            T("picker.confirm","Elegir","Select");
            T("picker.strength","Fortaleza","Strength");
            T("picker.weakness","Debilidad","Weakness");
            T("picker.motion","Escala de 0 a 100. Todos suman lo mismo; la línea tenue es Completo. Drive y Revés suman 100.","Scale of 0 to 100. All add up to the same total; the faint line is the All-rounder. Forehand and Backhand add up to 100.");
            T("trait.speed","Velocidad","Speed");
            T("trait.endurance","Resistencia","Stamina");
            T("trait.power","Potencia","Power");
            T("trait.control","Control","Control");
            T("trait.volley","Volea","Volley");
            T("trait.positioning","Colocación","Positioning");
            T("trait.forehand","Drive","Forehand");
            T("trait.backhand","Revés","Backhand");
            T("picker.all-round.name","Completo","All-rounder");
            T("picker.all-round.style","Alterna ataque y defensa.","Switch between attack and defence.");
            T("picker.all-round.plus","Sin puntos débiles: rinde igual en todo.","No weak spot: even in everything.");
            T("picker.all-round.minus","Un especialista le gana en su terreno.","A specialist beats it on its own ground.");
            T("picker.retriever.name","Fondista","Retriever");
            T("picker.retriever.style","Alarga el punto desde el fondo.","Keep the rally going from the back.");
            T("picker.retriever.plus","Corre más rápido y casi no se cansa.","Runs faster and barely tires.");
            T("picker.retriever.minus","Pega más suave y le cuesta llegar a la volea.","Hits softer and struggles to reach the volley.");
            T("picker.finisher.name","Definidor","Attacker");
            T("picker.finisher.style","Ataca la pelota antes del bote.","Take the ball before the bounce.");
            T("picker.finisher.plus","Pega más fuerte, sobre todo de drive, con buen control, y llega a más voleas.","Hits harder, especially off the forehand, with good control, and reaches more volleys.");
            T("picker.finisher.minus","Se cansa antes, vuelve lento a la T y su revés es más flojo que su drive.","Tires sooner, is slow getting back to the T and the backhand is weaker than the forehand.");
            T("picker.tactician.name","Estratega","Tactician");
            T("picker.tactician.style","Abre la cancha y varía el largo.","Open up the court and vary the length.");
            T("picker.tactician.plus","Falla menos mal parado y su revés es mejor que su drive.","Misses less off balance and the backhand is better than the forehand.");
            T("picker.tactician.minus","Se cansa antes que Completo, pega más suave y su drive es más flojo que su revés.","Tires sooner than the All-rounder, hits softer and the forehand is weaker than the backhand.");
            // Core: players, sides and point causes (RallyText)
            T("player.you","Tú","You");
            T("player.rival","Rival","Rival");
            T("box.right","der.","right");
            T("box.left","izq.","left");
            T("cause.doubleBounce","doble bote","double bounce");
            T("cause.doubleBounceWith","doble bote ({0})","double bounce ({0})");
            T("cause.tin","tin","tin");
            T("cause.out","fuera","out");
            T("cause.notUp","no llegó al frontis","not up");
            T("cause.launchFault","lanzamiento nulo","void feed");
            T("cause.serviceFault","saque fallado","fault");
            T("cause.shotLimit","tope de golpes","shot limit");
            T("reception.air","temprano","early");
            T("reception.late","tarde","late");
            T("reception.unreachable","no llega","too far");
            T("reception.noSwing","sin golpe","no swing");
            T("reception.systemFault","falla del sistema","system fault");
            T("reception.notEvaluable","no evaluable","not judged");
            T("reception.contact","contacto","contact");
            T("style.fondista","Fondista","Retriever");
            T("style.definidor","Definidor","Attacker");
            T("style.completo","Completo","All-round");
            T("vs.you","TÚ","YOU");
            T("vs.versus","vs","vs");
            T("vs.rival","RIVAL","RIVAL");
            T("serve.hint","Toca el frontis: arriba globo, abajo drive","Tap the front wall: high for a lob, low for a drive");
            // Core: referee
            T("referee.tin","¡Tin!","Tin!");
            T("referee.matchBall","Match ball","Match ball");
            // Core: levels
            T("level.easy","Fácil","Easy");
            T("level.medium","Media","Medium");
            T("level.hard","Difícil","Hard");
            // Core: Camino a Los Ángeles (no year and no event brand: trademarks)
            T("career.title","Camino a Los Ángeles","Road to Los Angeles");
            T("career.chapter.1","Chile","Chile");
            T("career.chapter.2","Sudamérica","South America");
            T("career.chapter.3","California","California");
            T("career.chapter.4","Los Ángeles","Los Angeles");
            T("career.boss","Jefe de capítulo","Chapter boss");
            T("career.miniBoss","Subjefe","Mini-boss");
            T("career.series","Sets {0}–{1}","Games {0}–{1}");
            T("career.final","Gran final · Al mejor de tres","Grand final · Best of three");
            T("career.quote.3","Si me das la T, te hago correr.","Give me the T and I’ll make you run.");
            T("career.quote.4","Déjame la T, chico","Leave me the T, kid");
            T("career.quote.7","A la primera, ataco.","One chance is all I need.");
            T("career.quote.8","Ese globo se queda corto.","That lob won’t reach\nthe back wall.");
            T("career.quote.11","En el muelle mando yo.","On this pier, I rule.");
            T("career.quote.12","Antes de Los Ángeles,\nestoy yo.","Before Los Angeles,\nthere’s me.");
            T("career.quote.15","Llego a todas.","I get to every ball.");
            T("career.quote.16","Esta noche,\ncada rincón es mío.","Tonight,\nevery corner is mine.");
            T("career.skip","Toca para saltar","Tap to skip");
            T("career.cup","Copa de Los Ángeles","Los Angeles Cup");
            T("career.stars","{0} de {1} estrellas","{0} of {1} stars");
            T("career.champion","¡Campeón en Los Ángeles!","Champion in Los Angeles!");
            T("career.state.won","Ganada","Won");
            T("career.state.open","Por jugar","To play");
            T("career.state.locked","Bloqueada","Locked");
            T("career.lead","Etapa {0} de {1}. Gana el partido para abrir la siguiente.","Stage {0} of {1}. Win the match to unlock the next one.");
            T("career.lead.final","Etapa {0} de {1}. Gana la final para ser campeón en Los Ángeles.","Stage {0} of {1}. Win the final to become champion in Los Angeles.");
            T("career.stageWon","¡Etapa {0} superada! Se abre la etapa {1}: {2}.","Stage {0} cleared! Stage {1} unlocked: {2}.");
            T("career.lost","{0} · Etapa {1}: vuelve a intentarlo.","{0} · Stage {1}: try again.");
            T("career.wonAgain","{0} · Etapa {1} ganada otra vez.","{0} · Stage {1} won again.");
            T("career.next","Siguiente etapa","Next stage");
            T("career.restart","Empezar de nuevo","Start over");
            T("career.restart.confirm","¿Borrar tu avance del camino?","Erase your progress on the road?");
            T("career.restart.yes","Sí, empezar de nuevo","Yes, start over");
            T("career.restart.no","Cancelar","Cancel");
            T("career.event.1","Liga del barrio","Neighborhood League");
            T("career.event.2","Abierto de verano","Summer Open");
            T("career.event.3","Copa del Biobío","Biobío Cup");
            T("career.event.4","Copa de Chile","Chile Cup");
            T("career.event.5","Regional Metropolitano","Metropolitan Regional");
            T("career.event.6","Abierto de Cuyo","Cuyo Open");
            T("career.event.7","Copa del Plata","Plata Cup");
            T("career.event.8","Nacional","Nationals");
            T("career.event.9","Abierto del Puerto","Harbor Open");
            T("career.event.10","Clásico de Pasadena","Pasadena Classic");
            T("career.event.11","Copa del Muelle","Pier Cup");
            T("career.event.12","Abierto de California","California Open");
            T("career.event.13","Octavos de final","Round of 16");
            T("career.event.14","Cuartos de final","Quarterfinals");
            T("career.event.15","Semifinal internacional","International Semifinal");
            T("career.event.16","Gran final","Grand Final");
            // The rival line on the next stage's plate (spec 2026-12-15-linea-rival-etapa, section 6), plus the three new mini-bosses.
            T("career.scout.1","Espera lejos de la T: juega corto.","Waits deep behind the T: play short.");
            T("career.scout.2","En la T suele atacar tus cortos: juega largo.","On the T, short balls invite attack: go deep.");
            T("career.scout.3","Juega corto cuando se quede atrás.","Play short when he hangs back.");
            T("career.scout.4","De todo un poco: mantenlo detrás de la T.","A bit of everything: keep him behind the T.");
            T("career.scout.5","Busca la volea: juégale globos altos al fondo.","Looks for the volley: lob him high and deep.");
            T("career.scout.6","Lee tus largos y se va atrás: juega corto.","Reads your deep game, drops back: go short.");
            T("career.scout.7","Evita dejarle la pelota a media pista.","Keep the ball out of midcourt.");
            T("career.scout.8","Delante de la T suele atacar: tenlo al fondo.","In front of the T he tends to attack: go deep.");
            T("career.scout.9","Remata lo corto: juega pegado a la pared.","Punishes short balls: hug the side wall.");
            T("career.scout.10","Corre todo atrás: cánsalo con dejadas.","Chases everything deep: tire him with drops.");
            T("career.scout.11","Volea en cuanto puede: pásale globos altos.","Volleys whenever he can: lob over him.");
            T("career.scout.12","Sin punto débil: varía alto, bajo y largo.","No clear weakness: mix high, low and deep.");
            T("career.scout.13","Paciente atrás: ábrele la cancha con cortos.","Patient at the back: open him up with drops.");
            T("career.scout.14","El que más arriesga: juega siempre largo.","Takes the most risks: keep your shots deep.");
            T("career.scout.15","Sácalo del fondo con una dejada.","Draw him forward with a drop.");
            T("career.scout.16","Más adelantado, más ataca: juega alto y largo.","Further up, he attacks more: lob him deep.");
            // Core: result card lines
            T("summary.points","Tus puntos: {0}","Your points: {0}");
            T("summary.long.one","1 largo","1 deep");
            T("summary.long.other","{0} largos","{0} deep");
            T("summary.short.one","1 corto","1 short");
            T("summary.short.other","{0} cortos","{0} short");
            T("summary.error.one","1 error del rival","1 rival error");
            T("summary.error.other","{0} errores del rival","{0} rival errors");
            T("sides.label","Por lado:","By side:");
            T("sides.share","{0} {1} %","{0} {1}%");
            T("highlight.perfects","Golpe del partido: {0} Perfectos","Shot of the match: {0} Perfects");
            T("highlight.boasts","Golpe del partido: {0} dos paredes ganadores","Shot of the match: {0} boast winners");
            T("highlight.volleys","Golpe del partido: {0} voleas","Shot of the match: {0} volleys");
            // Core: drills and stroke grades
            T("drill.drive","Drive","Drive");
            T("drill.volley","Volea","Volley");
            T("drill.serve","Recepción","Return");
            T("grade.perfect","Perfecto","Perfect");
            T("grade.valid","Válido","Good");
            T("grade.early","¡Temprano!","Too early!");
            T("grade.late","¡Tarde!","Too late!");
            T("grade.noSwing","Sin golpe","No swing");
            T("grade.afterBounce","Después del bote","After the bounce");
            T("grade.others","Otros","Other");
            T("grade.split","Adelantado {0} · Atrasado {1}","Early {0} · Late {1}");
            // Runtime: stroke note
            T("note.validEarly","Adelantado","A bit early");
            T("note.validLate","Atrasado","A bit late");
            T("note.unreachable","No llega","Too far");
            T("note.notEvaluable","No evaluable","Not judged");
            T("note.systemFault","Fallo del sistema","System fault");
            // Runtime: reception rule
            T("rule.amber","Anillo ámbar: toca y volea en el aire.","Amber ring: tap and volley it in the air.");
            T("rule.white","Anillo blanco: espera el bote y golpea.","White ring: wait for the bounce, then hit.");
            // Runtime: first-match hints
            T("hint.serveWindow","Sacas tú: toca el frontis antes de que se acabe la barra. Si no tocas, sale un globo.","Your serve: tap the front wall before the bar runs out. No tap means a lob.");
            T("hint.serve","Cuando saques tú, toca el frontis durante la pausa: arriba sale un globo; abajo, un saque rápido.","When it's your serve, tap the front wall during the pause: high for a lob, low for a drive.");
            T("hint.boast","Dos paredes: si tocas alto en la lateral, puede quedar larga.","Boast: tap high on the side wall and it may go long.");
            T("hint.boastCross","Pared lateral cerca de ti: la pelota cruza al otro lado.","Side wall near you: the ball crosses to the other side.");
            // Runtime: system pause
            T("resume.tap","Toca para continuar","Tap to continue");
            // Runtime: menu
            T("menu.tagline","Apunta, carga y suelta.","Aim, pull down, release.");
            T("menu.play","Jugar","Play");
            T("menu.drills","Entrena tu golpe","Train your shot");
            T("menu.difficulty","Dificultad","Difficulty");
            T("menu.difficultyLevel","Dificultad: {0}","Difficulty: {0}");
            T("menu.howTo","¿Cómo se juega?","How to play");
            T("menu.records","Récords","Records");
            T("menu.credits","Créditos","Credits");
            T("menu.soundOn","Sonido: sí","Sound: on");
            T("menu.soundOff","Sonido: no","Sound: off");
            T("menu.musicOn","Música: sí","Music: on");
            T("menu.musicOff","Música: no","Music: off");
            T("menu.handLeft","Mano: zurdo","Hand: left");
            T("menu.handRight","Mano: diestro","Hand: right");
            T("common.back","Volver","Back");
            // Runtime: credits
            T("credits.typeface","Tipografía","Typeface");
            T("credits.font","Rubik, de Hubert & Fischer.","Rubik, by Hubert & Fischer.");
            T("credits.license","Se usa con la licencia SIL Open Font License 1.1 (scripts.sil.org/OFL).","Used under the SIL Open Font License 1.1 (scripts.sil.org/OFL).");
            T("credits.licenseIncluded","La licencia completa está incluida en la app.","The full license is included in the app.");
            T("credits.sound","Sonido y música","Sound and music");
            T("credits.audio","Los efectos y la música se compusieron y generaron con código para " + GameBrand.Title + " en 2026, sin grabaciones, samples ni bibliotecas de sonido externas.","The sound effects and music were composed and generated in code for " + GameBrand.Title + " in 2026, with no recordings, samples or external sound libraries.");
            // The font's legal notice is verbatim in both languages.
            T("credits.copyright","Copyright (c) 2015 by Hubert & Fischer. All rights reserved. Hebrew characters (c) 2016 by Meir Sadan.","Copyright (c) 2015 by Hubert & Fischer. All rights reserved. Hebrew characters (c) 2016 by Meir Sadan.");
            // Runtime: difficulty
            T("difficulty.lead","Elige el nivel del rival.","Choose your rival's level.");
            // Runtime: records
            T("records.title","Tus récords","Your records");
            T("records.longestRally","Rally más largo","Longest rally");
            T("records.winStreak","Racha de victorias","Win streak");
            T("records.pointStreak","Racha de puntos","Point streak");
            T("records.winsByLevel","Victorias por nivel","Wins by level");
            T("records.biggestMargin","Mayor diferencia en una victoria","Biggest winning margin");
            T("records.fastestWin","Victoria más rápida","Fastest win");
            T("records.bestCurrent","Mejor {0} · Actual {1}","Best {0} · Current {1}");
            T("records.best","Mejor {0}","Best {0}");
            T("records.drillBest","{0} de {1}","{0} of {1}");
            T("records.new","¡Nuevo récord! {0}","New record! {0}");
            T("records.line.longestRally","Rally más largo: {0}","Longest rally: {0}");
            T("records.line.bestStreak","Mejor racha: {0}","Best streak: {0}");
            T("records.line.margin","Mayor diferencia: {0}","Biggest margin: {0}");
            T("records.line.fastestWin","Victoria más rápida: {0}","Fastest win: {0}");
            T("records.line.pointStreak","Racha de puntos: {0}","Point streak: {0}");
            T("records.inARow","{0} seguidos","{0} in a row");
            T("unit.wins.one","1 victoria","1 win");
            T("unit.wins.other","{0} victorias","{0} wins");
            T("unit.points.one","1 punto","1 point");
            T("unit.points.other","{0} puntos","{0} points");
            T("unit.perfects.one","1 Perfecto","1 Perfect");
            T("unit.perfects.other","{0} Perfectos","{0} Perfects");
            T("unit.strokes.one","1 golpe","1 shot");
            T("unit.strokes.other","{0} golpes","{0} shots");
            // Runtime: drills
            T("drills.lead","Elige una tanda.","Choose a drill.");
            T("drills.error","No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez.","The drill couldn't start. Go back to the menu and try again.");
            T("drills.start","Empezar","Start");
            T("drills.exit","Salir","Exit");
            T("drills.done","TANDA TERMINADA","DRILL COMPLETE");
            T("drills.repeat","Repetir","Repeat");
            T("drills.choose","Elegir otra tanda","Choose another drill");
            T("drills.playAgain","Volver a jugar","Play again");
            T("drills.toMenu","Volver al menú","Back to menu");
            T("drills.detail.serve","{0} saques del rival, globo y rápido, desde los dos cuadros. Espera el bote.","{0} rival serves, lob and drive, from both boxes. Let them bounce.");
            T("drills.detail.volley","{0} pelotas altas. Pégales antes del bote.","{0} high balls. Hit them before the bounce.");
            T("drills.detail.drive","{0} pelotas: desde la T, desde el fondo y adelante.","{0} balls: from the T, from the back and up front.");
            T("drills.played","{0} pelotas jugadas.","{0} balls played.");
            T("drills.record.new","¡Nuevo récord! {0}","New record! {0}");
            T("drills.record.best","Tu récord: {0}","Your record: {0}");
            T("drills.cut","Tanda cortada","Drill stopped");
            T("drills.ball","Pelota {0} de {1}","Ball {0} of {1}");
            T("drill.academy-drop","Dejada","Drop shot");
            T("drill.academy-lob","Globo","Lob");
            T("drill.academy-straight","Paralela","Straight drive");
            T("drill.academy-cross","Cruzado","Crosscourt");
            T("academy.title","Academia de golpes","Stroke academy");
            T("academy.lead","Ocho pelotas por golpe. Pega a tiempo y déjala en la zona marcada.","Eight balls per stroke. Hit on time and land it in the marked zone.");
            T("academy.choose","Elegir otro golpe","Choose another stroke");
            T("academy.detail.drop","Que muera cerca del frontis.","Let it die near the front wall.");
            T("academy.detail.lob","Alta y al fondo de la cancha.","High and to the back of the court.");
            T("academy.detail.straight","Pegada a la pared, atrás.","Tight to the wall, deep.");
            T("academy.detail.cross","Atrás, en el otro lado.","Deep, on the other side.");
            T("academy.hint.drop","Bajo y suave","Low and soft");
            T("academy.hint.lob","Alto y al fondo","High and deep");
            T("academy.hint.straight","Fuerte y por tu pared","Hard, along your wall");
            T("academy.hint.cross","Fuerte y al otro lado","Hard, to the other side");
            T("academy.landing.zone","¡En la zona!","In the zone!");
            T("academy.landing.short","Corta","Short");
            T("academy.landing.long","Larga","Too long");
            T("academy.landing.low","Muy baja en el frontis","Too low on the front wall");
            T("academy.landing.high","Muy alta en el frontis","Too high on the front wall");
            T("academy.landing.wide","Muy al centro","Too central");
            T("academy.landing.fault","Mala","Not good");
            T("academy.row.inTime","A tiempo","In time");
            T("academy.row.inZone","En la zona","In the zone");
            T("academy.count","{0} de {1}","{0} of {1}");
            T("academy.stars.one","{0} estrella","{0} star");
            T("academy.stars.other","{0} estrellas","{0} stars");
            T("academy.record.new","¡Nueva marca! {0}","New best! {0}");
            T("academy.record.best","Tu marca: {0}","Your best: {0}");
            T("academy.goal.first","Primera estrella: {0} golpes a tiempo.","First star: {0} strokes in time.");
            T("academy.goal.second","Segunda estrella: {0} en la zona.","Second star: {0} in the zone.");
            T("academy.goal.third","Tercera estrella: {0} en la zona.","Third star: {0} in the zone.");
            T("academy.goal.done","Las tres estrellas. ¡Golpe dominado!","All three stars. Stroke mastered!");
            T("academy.tip.early.one","Soltaste antes de tiempo 1 vez. Espera a que el anillo calce dentro del triángulo.","You released too early once. Wait until the ring fits inside the triangle.");
            T("academy.tip.early.other","Soltaste antes de tiempo {0} veces. Espera a que el anillo calce dentro del triángulo.","You released too early {0} times. Wait until the ring fits inside the triangle.");
            T("academy.tip.late.one","Soltaste tarde 1 vez. Estira antes y suelta apenas calce el anillo.","You released late once. Pull sooner and release as soon as the ring fits.");
            T("academy.tip.late.other","Soltaste tarde {0} veces. Estira antes y suelta apenas calce el anillo.","You released late {0} times. Pull sooner and release as soon as the ring fits.");
            T("academy.tip.none.one","No alcanzaste a pegarle 1 vez. Apoya el dedo apenas salga la pelota.","You didn't hit the ball once. Put your finger down as soon as it comes out.");
            T("academy.tip.none.other","No alcanzaste a pegarle {0} veces. Apoya el dedo apenas salga la pelota.","You didn't hit the ball {0} times. Put your finger down as soon as it comes out.");
            T("academy.tip.drop","Para la dejada: apunta a la franja baja del frontis y estira poco.","For the drop: aim at the low band of the front wall and pull just a little.");
            T("academy.tip.lob","Para el globo: apunta a la franja alta del frontis y estira bastante.","For the lob: aim at the high band of the front wall and pull well back.");
            T("academy.tip.straight","Para la paralela: apunta cerca de la pared por donde viene la pelota y estira fuerte.","For the straight drive: aim near the wall on the ball's side and pull hard.");
            T("academy.tip.cross","Para el cruzado: apunta al lado contrario del frontis y estira fuerte.","For the crosscourt: aim at the opposite side of the front wall and pull hard.");
            // Runtime: tutorial
            T("tutorial.step","{0} de {1}","{0} of {1}");
            T("tutorial.title.aim","Apunta","Aim");
            T("tutorial.title.pull","Carga y suelta","Pull and release");
            T("tutorial.title.timing","Suelta a tiempo","Release on time");
            T("tutorial.title.volley","Volea","Volley");
            T("tutorial.title.boast","Dos paredes","Boast");
            T("tutorial.title.serve","Saque","Serve");
            T("tutorial.body.aim","Apoya el dedo en la pared del frente, justo donde quieres mandar la pelota. Ese punto queda fijo mientras no levantes el dedo.","Put your finger on the front wall, right where you want the ball to go. That spot stays fixed until you lift your finger.");
            T("tutorial.body.pull","Sin levantar el dedo, tira hacia abajo: mientras más tiras, más fuerte sale el golpe. Suelta para pegar. Si te arrepientes, vuelve a subir el dedo hasta donde lo apoyaste y suelta: no pegas.","Keep your finger on the screen and pull down: the further you pull, the harder the shot. Release to hit. Changed your mind? Slide back up to where you started and release: no shot.");
            T("tutorial.body.timing","Cuando la pelota viene hacia ti aparece un triángulo donde le vas a pegar y un anillo que se achica. Suelta justo cuando el anillo calce dentro del triángulo. Tienes un solo intento por pelota.","When the ball comes to you, a triangle shows where you'll hit it and a ring starts to shrink. Release just as the ring fits inside the triangle. One try per ball.");
            T("tutorial.body.boast","Toca la pared lateral: la pelota pega ahí y luego en el frontis (frente). Tócala bajo: si no, pega alto y puede quedar larga. Una marca muestra más o menos dónde. No en el saque.","Tap the side wall: the ball hits it, then the front wall. Tap low: otherwise it hits high and may go long. A mark shows roughly where. Not on the serve.");
            const string serveEs="Empiezas sacando tú. Toca el frontis: arriba de la línea, globo; abajo, drive. Si no tocas, globo. Cada rally es un punto y saca quien lo gana.";
            const string serveEn="You serve first. Tap the front wall: above the line for a lob, below for a drive. No tap means a lob. Every rally is a point and the winner serves.";
            T("tutorial.body.serve",serveEs+" Partido a {0}, con {1} de ventaja.",serveEn+" First to {0}, win by {1}.");
            T("tutorial.body.serveBestOfThree",serveEs+" Mejor de 3 games a {0}, con {1} de ventaja por game.",serveEn+" Best of 3 games to {0}, win each game by {1}.");
            T("tutorial.perfect","Perfecto: justo a tiempo. Destello dorado.","Perfect: right on time. Gold flash.");
            T("tutorial.valid","Válido: un poco antes o después. Destello blanco.","Good: a little early or late. White flash.");
            T("tutorial.failed","Fallido: demasiado antes o demasiado tarde. Sin destello: no le pegas.","Missed: far too early or too late. No flash: no shot.");
            T("tutorial.skip","Saltar","Skip");
            T("tutorial.next","Siguiente","Next");
            T("tutorial.play","¡A jugar!","Let's play!");
            T("tutorial.done","Listo","Done");
            T("guidedRally.start", "Práctica guiada", "Guided practice");
            T("guidedRally.replay", "Repetir tutorial", "Replay tutorial");
            T("guidedRally.aim", "Toca la pared del frente donde quieres mandar la pelota.", "Touch the front wall where you want the ball to go.");
            T("guidedRally.pull", "Sin levantar el dedo, deslízalo hacia abajo para cargar el golpe.", "Keep your finger down and pull down to build power.");
            T("guidedRally.waitForRing", "Mantén el dedo apoyado hasta que el anillo calce dentro del triángulo.", "Keep your finger down until the ring fits inside the triangle.");
            T("guidedRally.releaseNow", "¡Suelta ahora!", "Release now!");
            T("guidedRally.tryAgain", "Vuelve a tocar la pared del frente y mantén el dedo apoyado hasta que te avisemos.", "Touch the front wall again and keep your finger down until you see the cue.");
            T("guidedRally.watchShot", "Mira el golpe.", "Watch the shot.");
            T("guidedRally.releaseLive", "Suelta cuando el anillo calce dentro del triángulo.", "Release when the ring fits inside the triangle.");
            T("guidedRally.held", "Soltaste un poco antes. Te ayudamos.", "You released a little early. We helped.");
            T("guidedRally.normalAttempt", "Sin ayuda. Intento {0} de {1}.", "No assist. Attempt {0} of {1}.");
            T("guidedRally.nextBall", "Inténtalo con la siguiente pelota.", "Try with the next ball.");
            T("guidedRally.done", "Práctica guiada completa", "Guided practice complete");
            T("guidedRally.summaryPerfect", "Perfectos: {0} de {1}", "Perfect shots: {0} of {1}");
            T("guidedRally.again", "Otra vez", "Play again");
            T("guidedRally.goToMatch", "Ir al partido", "Go to match");
            T("guidedRally.back", "Volver", "Back");
            T("guidedRally.unavailable", "No pudimos preparar la pelota.", "We couldn't set up the ball.");
            T("guidedRally.retry", "Reintentar", "Try again");
            T("hint.stamina", "Esta es tu barra de energía. Si baja lo suficiente, corres más despacio.", "This is your stamina bar. If it drops low enough, you run slower.");
            // Boss notices (spec 2026-12-22-jefes-personalidad, §4.3). {0}: the rival's first name, or the count or advice on the result card.
            T("persona.santi.hot","{0} va en racha y se adueña de la T","{0} is on a run and owns the T");
            T("persona.santi.cooled","Le cortaste la racha a {0}","You broke {0}’s run");
            T("persona.cote.reckless","{0} va al todo o nada","{0} is going for broke");
            T("persona.nate.reading","{0} te está leyendo: varía","{0} is reading you: mix it up");
            T("persona.nate.lost","{0} ya no te lee","{0} can’t read you anymore");
            T("persona.lucho.attacking","{0} cambia de plan: sale al ataque","{0} switches plans: he’s on the attack");
            T("persona.lucho.decider","{0} se juega todo en este juego","{0} puts it all on this game");
            T("persona.lucho.clutch","Bola de juego: {0} no arriesga","Game ball: {0} plays it safe");
            T("persona.weak.deep","¡Ahí le duele! Al fondo","That’s the weak spot! Deep");
            T("persona.weak.reader","¡Ahí le duele! No supo leerte","That’s the weak spot! He couldn’t read you");
            T("persona.result.deep","Le ganaste al fondo: {0} puntos","You beat him deep: {0} points");
            T("persona.result.unread","No pudo leerte: {0} puntos","He couldn’t read you: {0} points");
            T("persona.result.rematch","Para la revancha: {0}","For the rematch: {0}");
            // Runtime: pause card
            T("pause.title","PAUSA","PAUSED");
            T("pause.continue","Continuar","Resume");
            T("pause.menu","Salir al menú","Quit to menu");
            // Runtime: match HUD
            T("hud.you","TÚ","YOU");
            T("hud.rival","RIVAL","RIVAL");
            T("hud.pause","Pausa","Pause");
            T("hud.resume","Reanudar","Resume");
            T("hud.next","Seguir","Next");
            T("hud.serveLob","Toca arriba: globo","Tap high: lob");
            T("hud.serveDrive","Toca abajo: saque rápido","Tap low: drive serve");
            T("banner.yourPoint","PUNTO PARA TI","YOUR POINT");
            T("banner.yourGame","GAME PARA TI","YOUR GAME");
            T("banner.rivalGame","GAME PARA EL RIVAL","RIVAL WINS THE GAME");
            T("hud.games","Games: {0}–{1}","Games: {0}–{1}");
            T("banner.rivalPoint","PUNTO RIVAL","RIVAL'S POINT");
            T("banner.noPoint","SIN PUNTO","NO POINT");
            T("banner.serves","Saca {0} ({1})","{0} to serve ({1})");
            // Runtime: result card
            T("result.kicker","FIN DEL PARTIDO","MATCH OVER");
            T("result.victory","VICTORIA","VICTORY");
            T("result.defeat","DERROTA","DEFEAT");
            T("result.won","¡Ganaste el partido!","You won the match!");
            T("result.lost","Partido para Rival","Rival wins the match");
            T("result.lastPoint","Último punto: {0}","Last point: {0}");
            T("result.duration","Duración: {0}","Time: {0}");
            T("result.longestRally","Rally más largo: {0}","Longest rally: {0}");
            T("result.rematch","Revancha","Rematch");
            T("result.rematchScore","Revancha {0}–{1}","Rematch {0}–{1}");
            T("result.menu","Volver al inicio","Main menu");
            T("result.menuShort","Inicio","Menu");
            T("result.games","Games: {0}","Games: {0}");
            T("result.shareCard","Compartir","Share");
            T("result.shareRival","Rival: {0} · {1}","Rival: {0} · {1}");
            T("result.shareUnavailable","No se pudo abrir la hoja para compartir.","Could not open the share sheet.");
            T("result.practiceReception","Practicar recepción","Practice returns");
            T("result.practiceVolley","Practicar volea","Practice volleys");
            // Core and Runtime: «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md). {0}–{1}: the challenger's score; {2}: style; {3}: level; {4}: code.
            T("challenge.text.won",
                "Te reto en " + GameBrand.Title + ": le gané {0}–{1} al {2} ({3}). Código: {4}",
                "I challenge you in " + GameBrand.Title + ": I beat the {2} {0}–{1} ({3}). Code: {4}");
            T("challenge.text.lost",
                "Te reto en " + GameBrand.Title + ": perdí {0}–{1} con el {2} ({3}). ¿Lo haces mejor? Código: {4}",
                "I challenge you in " + GameBrand.Title + ": I lost {0}–{1} to the {2} ({3}). Can you do better? Code: {4}");
            // {0}–{1}: the friend who sent the code; {2}–{3}: the player who took it.
            T("challenge.result.won","Tu amigo: {0}–{1}. Tú: {2}–{3}. ¡Ganaste el reto!","Your friend: {0}–{1}. You: {2}–{3}. You won the challenge!");
            T("challenge.result.lost","Tu amigo: {0}–{1}. Tú: {2}–{3}. Perdiste el reto.","Your friend: {0}–{1}. You: {2}–{3}. You lost the challenge.");
            T("challenge.result.tied","Tu amigo: {0}–{1}. Tú: {2}–{3}. Empate en el reto.","Your friend: {0}–{1}. You: {2}–{3}. The challenge is a tie.");
            // «Devolver el reto» (spec 2026-12-15-devolver-reto, §3.4). {0}–{1}: the friend; {2}–{3}: the player sending it back; {4}: style; {5}: level; {6}: code.
            T("result.challengeReturn","Devolver el reto","Challenge back");
            T("challenge.return.won",
                "Te devuelvo el reto en " + GameBrand.Title + " contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Te gané; te toca a ti. Código: {6}",
                "I'm sending you a new challenge in " + GameBrand.Title + " against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. I beat your score; your turn. Code: {6}");
            T("challenge.return.lost",
                "Te devuelvo el reto en " + GameBrand.Title + " contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Me ganaste; juguemos otra. Código: {6}",
                "I'm sending you a new challenge in " + GameBrand.Title + " against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. You beat me; let's go again. Code: {6}");
            T("challenge.return.tied",
                "Te devuelvo el reto en " + GameBrand.Title + " contra el {4} ({5}). Tú: {0}–{1}. Yo: {2}–{3}. Empatamos; ¿puedes desempatar? Código: {6}",
                "I'm sending you a new challenge in " + GameBrand.Title + " against the {4} ({5}). You: {0}–{1}. Me: {2}–{3}. We tied. Can you break the tie? Code: {6}");
            T("menu.challenge","Aceptar reto","Accept challenge");
            T("challenge.title","Reto","Challenge");
            T("result.challenge","Retar a un amigo","Challenge a friend");
            T("challenge.copied","Copiado. Pégalo en WhatsApp","Copied. Paste it into WhatsApp");
            T("challenge.lead","Pega el código o el mensaje que te mandaron.","Paste the code, or the whole message you got.");
            T("challenge.play","Jugar el reto","Play the challenge");
            T("challenge.empty","Primero pega o escribe el código.","Paste or type the code first.");
            T("challenge.invalid","Código inválido. Revisa el código del mensaje.","Invalid code. Check the code in the message.");
            T("daily.title","Desafío diario","Daily challenge");
            T("daily.rival","Rival: {0} · {1}","Rival: {0} · {1}");
            T("daily.rules","Un game a 7, con dos puntos de diferencia.","One game to 7, win by two.");
            T("daily.play","Jugar el desafío","Play daily challenge");
            T("daily.result","Desafío diario · {0}","Daily challenge · {0}");
            // Runtime: «Ajustes» (docs/reviews/2026-12-11-ajustes.md). The menu entry, the vibration switch and the language. Español and English
            // name each language in its own words, in both tables.
            T("menu.settings","Ajustes","Settings");
            T("settings.switches","Sonido y juego","Sound and gameplay");
            T("settings.assistedOn","Golpe asistido: sí","Shot assist: on");
            T("settings.assistedOff","Golpe asistido: no","Shot assist: off");
            // Rhythm guide of the shot assist (spec 2026-12-20-assisted-rhythm-guide.md): the steps, the one-line diagnosis between points,
            // the Settings note and the graduation offer on the result card.
            T("settings.assistedNote","Te marca cuándo apuntar, cargar y soltar","Shows you when to aim, charge and release");
            T("rhythm.aim","Apunta","Aim");
            T("rhythm.waitBounce","Espera el bote","Wait for the bounce");
            T("rhythm.charge","Carga","Charge");
            T("rhythm.release","¡Suelta!","Release!");
            T("rhythm.missEarly","Soltaste antes","You released early");
            T("rhythm.missLate","Soltaste tarde","You released late");
            T("rhythm.missCharge","Faltó cargar","You didn't charge");
            T("result.assistInvite","Ya dominas el ritmo. ¿Pruebas sin ayuda?","You've got the rhythm. Try without help?");
            T("result.assistOff","Jugar sin ayuda","Play without help");
            T("settings.vibrationOn","Vibración: sí","Vibration: on");
            T("settings.vibrationOff","Vibración: no","Vibration: off");
            T("settings.court","Cancha: {0}","Court: {0}");
            T("settings.feedback","Enviar comentarios","Send feedback");
            T("settings.feedbackSubject","Comentarios sobre Squash Titans","Squash Titans feedback");
            T("settings.feedbackBody","Hola,\n\nQuiero compartir mis comentarios sobre Squash Titans:\n\n",
                "Hi,\n\nI'd like to share my feedback about Squash Titans:\n\n");
            T("matchSetup.title","Prepara el partido","Match setup");
            T("matchSetup.court","Cancha","Court");
            T("matchSetup.format","Formato","Format");
            T("matchSetup.seven","A 7","To 7");
            T("matchSetup.eleven","A 11","To 11");
            T("matchSetup.bestOfThree","Mejor de 3","Best of 3");
            T("matchSetup.showOn","Mostrar antes de jugar: sí","Show before playing: on");
            T("matchSetup.showOff","Mostrar antes de jugar: no","Show before playing: off");
            T("matchSetup.skip","Saltar","Skip");
            T("court.theme.barrio","Club del barrio","Neighborhood club");
            T("court.theme.cobre","Cobre","Copper");
            T("court.theme.noche","Noche en Los Ángeles","Night in Los Angeles");
            T("court.theme.show","Show Court","Show Court");
            T("settings.language","Idioma","Language");
            T("settings.language.auto","Automático (iPhone)","Automatic (iPhone)");
            T("settings.language.spanish","Español","Español");
            T("settings.language.english","English","English");
            T("settings.language.note","Automático usa el idioma del iPhone.","Automatic uses your iPhone's language.");
            T("store.privacy","Privacidad","Privacy");
            T("store.support","Soporte","Support");
            T("store.openingInSafari","Abriendo en Safari…","Opening in Safari…");
            // Runtime: replay
            T("replay.best","Mejor punto","Best point");
            T("replay.longest","Rally más largo","Longest rally");
            T("replay.open","Ver repetición","Watch replay");
            T("replay.slow","Cámara lenta","Slow motion");
            T("replay.skip","Saltar","Skip");
            T("replay.point","Punto {0} · {1}","Point {0} · {1}");
            T("replay.camera.backGlass","Vidrio trasero","Back glass");
            T("replay.camera.glassCorner","Esquina de vidrio","Glass corner");
            T("replay.camera.courtLevel","A ras de cancha","Court level");
            // RAL-212 (spec 2026-12-21-best-point-vertical-share, 4.4 and 5.3): the vertical clip of the best point.
            T("clip.share","Compartir video","Share video");
            T("clip.creating","Creando video","Creating video");
            T("clip.cancel","Cancelar","Cancel");
            T("clip.copy","Copiar texto","Copy text");
            T("clip.copied","Copiado","Copied");
            T("clip.back","Volver","Back");
            T("clip.best","MEJOR PUNTO","BEST POINT");
            T("clip.longest","RALLY MÁS LARGO","LONGEST RALLY");
            T("clip.caption.best","Mi mejor punto en " + GameBrand.Title + ": {0}. " + GameBrand.Handle,"My best point in " + GameBrand.Title + ": {0}. " + GameBrand.Handle);
            T("clip.caption.longest","Mi rally más largo en " + GameBrand.Title + ": {0}. " + GameBrand.Handle,"My longest rally in " + GameBrand.Title + ": {0}. " + GameBrand.Handle);
            T("clip.error.disk","No hay espacio en el iPhone para crear el video. Libera espacio y vuelve a intentarlo.","Not enough space on your iPhone to create the video. Free up space and try again.");
            T("clip.error.interrupted","El video se interrumpió. Vuelve a intentarlo sin salir de la app.","The video was interrupted. Try again without leaving the app.");
            T("clip.error.general","No se pudo crear el video. Vuelve a intentarlo.","The video could not be created. Try again.");
            T("shot.p1Unavailable","First Shot no disponible con P1","First Shot unavailable with P1");
            T("sling.cancel.card","✕ Cancelar {0}\nLímite {1} mm\ndesde donde fijaste\n{2}","✕ Cancel {0}\nLimit {1} mm\nfrom where you locked\n{2}");
            T("sling.cancel.inside","DENTRO: suelta","INSIDE: release");
            T("sling.cancel.outside","FUERA: cruza el límite","OUTSIDE: cross the limit");
            T("replay.title","REPETICIÓN · Punto {0} · {1}","REPLAY · Point {0} · {1}");
        }
    }
}
