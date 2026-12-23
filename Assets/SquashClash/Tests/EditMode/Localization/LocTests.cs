using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Tests.Localization
{
    // English (spec 2026-12-11-ingles): the string table is complete in both languages, its placeholders agree, and every Spanish text is
    // the one the game showed before the table existed, so Spanish players see no change.
    public sealed class LocTests
    {
        // Copied from the literals in Core and Runtime as they were on feat/camino-a-lima (1a8b965), before the migration.
        private static readonly Dictionary<string,string> TodaysSpanish=new Dictionary<string,string>
        {
            {"player.you","Tú"},
            {"player.rival","Rival"},
            {"box.right","der."},
            {"box.left","izq."},
            {"cause.doubleBounce","doble bote"},
            {"cause.doubleBounceWith","doble bote ({0})"},
            {"cause.tin","tin"},
            {"cause.out","fuera"},
            {"cause.notUp","no llegó al frontis"},
            {"cause.launchFault","lanzamiento nulo"},
            {"cause.serviceFault","saque fallado"},
            {"cause.shotLimit","tope de golpes"},
            {"reception.air","temprano"},
            {"reception.late","tarde"},
            {"reception.unreachable","no llega"},
            {"reception.noSwing","sin golpe"},
            {"reception.systemFault","falla del sistema"},
            {"reception.notEvaluable","no evaluable"},
            {"reception.contact","contacto"},
            {"style.fondista","Fondista"},
            {"style.definidor","Definidor"},
            {"style.completo","Completo"},
            {"vs.you","TÚ"},
            {"vs.versus","vs"},
            {"vs.rival","RIVAL"},
            {"serve.hint","Toca el frontis: arriba globo, abajo drive"},
            {"referee.tin","¡Tin!"},
            {"referee.matchBall","Match ball"},
            {"level.easy","Fácil"},
            {"level.medium","Media"},
            {"level.hard","Difícil"},
            {"career.title","Camino a Los Ángeles"},
            {"career.champion","¡Campeón en Los Ángeles!"},
            {"career.state.won","Ganada"},
            {"career.state.open","Por jugar"},
            {"career.state.locked","Bloqueada"},
            {"career.lead","Etapa {0} de {1}. Gana el partido para abrir la siguiente."},
            {"career.stageWon","¡Etapa {0} superada! Se abre la etapa {1}: {2}."},
            {"career.lost","{0} · Etapa {1}: vuelve a intentarlo."},
            {"career.wonAgain","{0} · Etapa {1} ganada otra vez."},
            {"career.event.1","Liga del barrio"},
            {"career.event.2","Abierto de verano"},
            {"career.event.3","Copa del Biobío"},
            {"career.event.4","Copa de Chile"},
            {"career.event.5","Regional Metropolitano"},
            {"career.event.6","Abierto de Cuyo"},
            {"career.event.7","Copa del Plata"},
            {"career.event.8","Nacional"},
            {"career.event.9","Abierto del Puerto"},
            {"career.event.10","Clásico de Pasadena"},
            {"career.event.11","Copa del Muelle"},
            {"career.event.12","Abierto de California"},
            {"career.event.13","Octavos de final"},
            {"career.event.14","Cuartos de final"},
            {"career.event.15","Semifinal internacional"},
            {"career.event.16","Gran final"},
            {"summary.points","Tus puntos: {0}"},
            {"summary.long.one","1 largo"},
            {"summary.long.other","{0} largos"},
            {"summary.short.one","1 corto"},
            {"summary.short.other","{0} cortos"},
            {"summary.error.one","1 error del rival"},
            {"summary.error.other","{0} errores del rival"},
            {"highlight.perfects","Golpe del partido: {0} Perfectos"},
            {"highlight.boasts","Golpe del partido: {0} dos paredes ganadores"},
            {"highlight.volleys","Golpe del partido: {0} voleas"},
            {"drill.drive","Drive"},
            {"drill.volley","Volea"},
            {"drill.serve","Recepción"},
            {"grade.perfect","Perfecto"},
            {"grade.valid","Válido"},
            {"grade.early","¡Temprano!"},
            {"grade.late","¡Tarde!"},
            {"grade.noSwing","Sin golpe"},
            {"grade.afterBounce","Después del bote"},
            {"grade.others","Otros"},
            {"grade.split","Adelantado {0} · Atrasado {1}"},
            {"note.validEarly","Adelantado"},
            {"note.validLate","Atrasado"},
            {"note.unreachable","No llega"},
            {"note.notEvaluable","No evaluable"},
            {"note.systemFault","Fallo del sistema"},
            {"rule.amber","Anillo ámbar: toca y volea en el aire."},
            {"rule.white","Anillo blanco: espera el bote y golpea."},
            {"hint.serveWindow","Sacas tú: toca el frontis antes de que se acabe la barra. Si no tocas, sale un globo."},
            {"hint.serve","Cuando saques tú, toca el frontis durante la pausa: arriba sale un globo; abajo, un saque rápido."},
            {"hint.boast","Dos paredes: si tocas alto en la lateral, puede quedar larga."},
            {"hint.boastCross","Pared lateral cerca de ti: la pelota cruza al otro lado."},
            {"resume.tap","Toca para continuar"},
            {"menu.tagline","Apunta, carga y suelta."},
            {"menu.play","Jugar"},
            {"menu.drills","Entrena tu golpe"},
            {"menu.difficulty","Dificultad"},
            {"menu.difficultyLevel","Dificultad: {0}"},
            {"menu.howTo","¿Cómo se juega?"},
            {"menu.records","Récords"},
            {"menu.credits","Créditos"},
            {"menu.soundOn","Sonido: sí"},
            {"menu.soundOff","Sonido: no"},
            {"menu.musicOn","Música: sí"},
            {"menu.musicOff","Música: no"},
            {"menu.handLeft","Mano: zurdo"},
            {"menu.handRight","Mano: diestro"},
            {"common.back","Volver"},
            {"credits.typeface","Tipografía"},
            {"credits.font","Rubik, de Hubert & Fischer."},
            {"credits.license","Se usa con la licencia SIL Open Font License 1.1 (scripts.sil.org/OFL)."},
            {"credits.sound","Sonido y música"},
            {"credits.audio","Los efectos y la música se compusieron y generaron con código para Squash Titans en 2026, sin grabaciones, samples ni bibliotecas de sonido externas."},
            {"difficulty.lead","Elige el nivel del rival."},
            {"records.title","Tus récords"},
            {"records.longestRally","Rally más largo"},
            {"records.winStreak","Racha de victorias"},
            {"records.pointStreak","Racha de puntos"},
            {"records.winsByLevel","Victorias por nivel"},
            {"records.biggestMargin","Mayor diferencia en una victoria"},
            {"records.fastestWin","Victoria más rápida"},
            {"records.bestCurrent","Mejor {0} · Actual {1}"},
            {"records.best","Mejor {0}"},
            {"records.drillBest","{0} de {1}"},
            {"records.new","¡Nuevo récord! {0}"},
            {"records.line.longestRally","Rally más largo: {0}"},
            {"records.line.bestStreak","Mejor racha: {0}"},
            {"records.line.margin","Mayor diferencia: {0}"},
            {"records.line.fastestWin","Victoria más rápida: {0}"},
            {"records.line.pointStreak","Racha de puntos: {0}"},
            {"records.inARow","{0} seguidos"},
            {"unit.wins.one","1 victoria"},
            {"unit.wins.other","{0} victorias"},
            {"unit.points.one","1 punto"},
            {"unit.points.other","{0} puntos"},
            {"unit.perfects.one","1 Perfecto"},
            {"unit.perfects.other","{0} Perfectos"},
            {"unit.strokes.one","1 golpe"},
            {"unit.strokes.other","{0} golpes"},
            {"drills.lead","Elige una tanda."},
            {"drills.error","No se pudo empezar la tanda. Vuelve al menú e inténtalo otra vez."},
            {"drills.start","Empezar"},
            {"drills.exit","Salir"},
            {"drills.done","TANDA TERMINADA"},
            {"drills.repeat","Repetir"},
            {"drills.choose","Elegir otra tanda"},
            {"drills.playAgain","Volver a jugar"},
            {"drills.toMenu","Volver al menú"},
            {"drills.detail.serve","{0} saques del rival, globo y rápido, desde los dos cuadros. Espera el bote."},
            {"drills.detail.volley","{0} pelotas altas. Pégales antes del bote."},
            {"drills.detail.drive","{0} pelotas: desde la T, desde el fondo y adelante."},
            {"drills.played","{0} pelotas jugadas."},
            {"drills.record.new","¡Nuevo récord! {0}"},
            {"drills.record.best","Tu récord: {0}"},
            {"drills.cut","Tanda cortada"},
            {"drills.ball","Pelota {0} de {1}"},
            {"tutorial.step","{0} de {1}"},
            {"tutorial.title.aim","Apunta"},
            {"tutorial.title.pull","Carga y suelta"},
            {"tutorial.title.timing","Suelta a tiempo"},
            {"tutorial.title.volley","Volea"},
            {"tutorial.title.boast","Dos paredes"},
            {"tutorial.title.serve","Saque"},
            {"tutorial.body.aim","Apoya el dedo en la pared del frente, justo donde quieres mandar la pelota. Ese punto queda fijo mientras no levantes el dedo."},
            {"tutorial.body.pull","Sin levantar el dedo, tira hacia abajo: mientras más tiras, más fuerte sale el golpe. Suelta para pegar. Si te arrepientes, vuelve a subir el dedo hasta donde lo apoyaste y suelta: no pegas."},
            {"tutorial.body.timing","Cuando la pelota viene hacia ti aparece un triángulo donde le vas a pegar y un anillo que se achica. Suelta justo cuando el anillo calce dentro del triángulo. Tienes un solo intento por pelota."},
            {"tutorial.body.boast","Toca la pared lateral: la pelota pega ahí y luego en el frontis (frente). Tócala bajo: si no, pega alto y puede quedar larga. Una marca muestra más o menos dónde. No en el saque."},
            {"tutorial.body.serve","Empiezas sacando tú. Toca el frontis: arriba de la línea, globo; abajo, drive. Si no tocas, globo. Cada rally es un punto y saca quien lo gana. Partido a {0}, con {1} de ventaja."},
            {"tutorial.perfect","Perfecto: justo a tiempo. Destello dorado."},
            {"tutorial.valid","Válido: un poco antes o después. Destello blanco."},
            {"tutorial.failed","Fallido: demasiado antes o demasiado tarde. Sin destello: no le pegas."},
            {"tutorial.skip","Saltar"},
            {"tutorial.next","Siguiente"},
            {"tutorial.play","¡A jugar!"},
            {"tutorial.done","Listo"},
            {"pause.title","PAUSA"},
            {"pause.continue","Continuar"},
            {"pause.menu","Salir al menú"},
            {"hud.you","TÚ"},
            {"hud.rival","RIVAL"},
            {"hud.pause","Pausa"},
            {"hud.resume","Reanudar"},
            {"hud.next","Seguir"},
            {"hud.serveLob","Toca arriba: globo"},
            {"hud.serveDrive","Toca abajo: saque rápido"},
            {"banner.yourPoint","PUNTO PARA TI"},
            {"banner.rivalPoint","PUNTO RIVAL"},
            {"banner.noPoint","SIN PUNTO"},
            {"banner.serves","Saca {0} ({1})"},
            {"result.kicker","FIN DEL PARTIDO"},
            {"result.victory","VICTORIA"},
            {"result.defeat","DERROTA"},
            {"result.won","¡Ganaste el partido!"},
            {"result.lost","Partido para Rival"},
            {"result.lastPoint","Último punto: {0}"},
            {"result.duration","Duración: {0}"},
            {"result.longestRally","Rally más largo: {0}"},
            {"result.rematch","Revancha"},
            {"result.rematchScore","Revancha {0}–{1}"},
            {"result.menu","Volver al inicio"},
            {"result.menuShort","Inicio"},
            {"result.practiceReception","Practicar recepción"},
            {"result.practiceVolley","Practicar volea"},
            {"replay.best","Mejor punto"},
            {"replay.longest","Rally más largo"},
            {"replay.open","Ver repetición"},
            {"replay.slow","Cámara lenta"},
            {"replay.skip","Saltar"},
            {"replay.point","Punto {0} · {1}"},
            {"replay.title","REPETICIÓN · Punto {0} · {1}"},
            {"shot.p1Unavailable","First Shot no disponible con P1"},
            {"sling.cancel.card","✕ Cancelar {0}\nLímite {1} mm\ndesde donde fijaste\n{2}"},
            {"sling.cancel.inside","DENTRO: suelta"},
            {"sling.cancel.outside","FUERA: cruza el límite"},
        };
        private static readonly Regex Placeholder=new Regex(@"\{(\d+)\}");
        private static string[] Placeholders(string text)=>Placeholder.Matches(text).Cast<Match>().Select(m=>m.Value).Distinct().OrderBy(v=>v).ToArray();
        [Test] public void EveryKey_HasSpanishAndEnglish()
        {
            Assert.That(Loc.Keys.Count(),Is.GreaterThanOrEqualTo(TodaysSpanish.Count));
            foreach(var key in Loc.Keys)
            {
                Assert.That(Loc.Has(key,Language.Spanish),Is.True,"Spanish "+key);
                Assert.That(Loc.Has(key,Language.English),Is.True,"English "+key);
            }
        }
        [Test] public void NoValue_IsEmpty()
        {
            foreach(var key in Loc.Keys)
            {
                Assert.That(string.IsNullOrWhiteSpace(Loc.Get(key,Language.Spanish)),Is.False,"Spanish "+key);
                Assert.That(string.IsNullOrWhiteSpace(Loc.Get(key,Language.English)),Is.False,"English "+key);
            }
        }
        [Test] public void Placeholders_MatchAcrossLanguages_AndFormat()
        {
            foreach(var key in Loc.Keys)
            {
                string spanish=Loc.Get(key,Language.Spanish),english=Loc.Get(key,Language.English);
                Assert.That(Placeholders(english),Is.EqualTo(Placeholders(spanish)),key);
                int count=Placeholders(spanish).Length;var args=Enumerable.Range(0,count).Select(i=>(object)("x"+i)).ToArray();
                Assert.DoesNotThrow(()=>string.Format(spanish,args),"Spanish "+key);Assert.DoesNotThrow(()=>string.Format(english,args),"English "+key);
            }
        }
        [Test] public void Plurals_ComeInPairs()
        {
            var keys=new HashSet<string>(Loc.Keys);
            foreach(var key in keys)
            {
                if(key.EndsWith(".one"))Assert.That(keys.Contains(key.Substring(0,key.Length-4)+".other"),Is.True,key);
                if(key.EndsWith(".other"))Assert.That(keys.Contains(key.Substring(0,key.Length-6)+".one"),Is.True,key);
            }
        }
        [Test] public void Spanish_IsTodaysText()
        {
            foreach(var pair in TodaysSpanish)
            {
                Assert.That(Loc.Has(pair.Key),Is.True,"missing "+pair.Key);
                Assert.That(Loc.Get(pair.Key,Language.Spanish),Is.EqualTo(pair.Value),pair.Key);
            }
        }
        [Test] public void Spanish_IsTheDefault()
        {
            var previous=Loc.Current;
            try
            {
                Loc.Current=Language.Spanish;
                Assert.That(Loc.Get("menu.play"),Is.EqualTo("Jugar"));
                Assert.That(Loc.Format("tutorial.step",1,6),Is.EqualTo("1 de 6"));
                Assert.That(Loc.Count("unit.strokes",1),Is.EqualTo("1 golpe"));Assert.That(Loc.Count("unit.strokes",12),Is.EqualTo("12 golpes"));
            }
            finally{Loc.Current=previous;}
        }
        [Test] public void English_IsUsedWhenCurrent()
        {
            var previous=Loc.Current;
            try
            {
                Loc.Current=Language.English;
                Assert.That(Loc.Get("menu.play"),Is.EqualTo("Play"));
                Assert.That(Loc.Get("referee.tin"),Is.EqualTo("Tin!"));
                Assert.That(Loc.Format("tutorial.step",1,6),Is.EqualTo("1 of 6"));
                Assert.That(Loc.Count("unit.strokes",1),Is.EqualTo("1 shot"));Assert.That(Loc.Count("unit.strokes",0),Is.EqualTo("0 shots"));
            }
            finally{Loc.Current=previous;}
        }
        // Game Center (docs/release/2026-12-22-game-center.md): the records screen's entry to the system achievements screen.
        [Test] public void AchievementsEntry_ReadsInBothLanguages()
        {
            Assert.That(Loc.Get("records.achievements",Language.Spanish),Is.EqualTo("Logros"));
            Assert.That(Loc.Get("records.achievements",Language.English),Is.EqualTo("Achievements"));
        }
        // Review of #192 (item 6): Spanish_IsTheDefault sets Spanish before checking. This one reads the language as the app starts with it
        // (every test that changes Loc.Current puts it back), so it fails if the initial value is ever English.
        [Test] public void Spanish_IsTheInitialLanguage_WithoutSettingIt()
        {
            Assert.That(Loc.Current,Is.EqualTo(Language.Spanish));
            Assert.That(Loc.Get("menu.play"),Is.EqualTo("Jugar"));
        }
        // Review of #192 (item 5): the charge is a downward drag (SlingModel: the pull grows as the finger goes below where it locked),
        // so the English tutorial must say down, as «tira hacia abajo» does, not "back".
        [Test] public void English_TutorialPull_SaysDown()
        {
            Assert.That(Loc.Get("tutorial.body.pull",Language.English),Is.EqualTo(
                "Keep your finger on the screen and pull down: the further you pull, the harder the shot. Release to hit. Changed your mind? Slide back up to where you started and release: no shot."));
        }
        // Review of #192 (menu tagline): the English tagline must describe the real gesture (a downward drag), like the tutorial.
        [Test] public void English_MenuTagline_SaysPullDown()
        {
            Assert.That(Loc.Get("menu.tagline",Language.English),Is.EqualTo("Aim, pull down, release."));
        }
        // Review of #192: texts that were Spanish literals on configurable routes (P1 backend, S1-sling preset) now go through Loc.
        [Test] public void FormerLiterals_HaveEnglish()
        {
            Assert.That(Loc.Get("shot.p1Unavailable",Language.English),Is.EqualTo("First Shot unavailable with P1"));
            Assert.That(Loc.Get("sling.cancel.card",Language.English),Is.EqualTo("✕ Cancel {0}\nLimit {1} mm\nfrom where you locked\n{2}"));
            Assert.That(Loc.Get("sling.cancel.inside",Language.English),Is.EqualTo("INSIDE: release"));
            Assert.That(Loc.Get("sling.cancel.outside",Language.English),Is.EqualTo("OUTSIDE: cross the limit"));
        }
        [Test] public void ChallengeEntries_ReadInBothLanguages()
        {
            var expected=new[]
            {
                ("menu.challenge","Aceptar reto","Accept challenge"),
                ("challenge.title","Reto","Challenge"),
                ("result.challenge","Retar a un amigo","Challenge a friend"),
                ("challenge.copied","Copiado. Pégalo en WhatsApp","Copied. Paste it into WhatsApp"),
                ("challenge.play","Jugar el reto","Play the challenge"),
            };
            foreach(var (key,spanish,english) in expected)
            {
                Assert.That(Loc.Get(key,Language.Spanish),Is.EqualTo(spanish),key);
                Assert.That(Loc.Get(key,Language.English),Is.EqualTo(english),key);
            }
            foreach(var key in new[]{"challenge.lead","challenge.empty","challenge.invalid"})Assert.That(Loc.Has(key,Language.English),Is.True,key);
        }
        [Test] public void UnknownKey_ShowsItself()=>Assert.That(Loc.Get("no.such.key",Language.English),Is.EqualTo("no.such.key"));
        [TestCase("English",Language.English)][TestCase("Spanish",Language.Spanish)][TestCase("Portuguese",Language.Spanish)][TestCase("Unknown",Language.Spanish)][TestCase("",Language.Spanish)]
        public void DeviceLanguage_EnglishOnlyForEnglish(string system,Language expected)=>Assert.That(Loc.FromSystem(system),Is.EqualTo(expected));
    }
}
