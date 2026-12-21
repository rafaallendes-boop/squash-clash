using System;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
namespace SquashClash.Core.Tests.Localization
{
    // English (spec 2026-12-11-ingles): the texts Core builds for the player read in English when Loc.Current is English. Spanish stays
    // covered by each class's own tests, which run in the default language.
    public sealed class CoreEnglishTests
    {
        private static void InEnglish(Action check)
        {
            var previous=Loc.Current;
            try{Loc.Current=Language.English;check();}
            finally{Loc.Current=previous;}
        }
        [Test] public void RallyText_PlayersSidesAndCauses()=>InEnglish(()=>
        {
            Assert.That(RallyText.Player(PlayerId.Human),Is.EqualTo("You"));Assert.That(RallyText.Player(PlayerId.Rival),Is.EqualTo("Rival"));
            Assert.That(RallyText.Box(ServiceBox.Right),Is.EqualTo("right"));Assert.That(RallyText.Box(ServiceBox.Left),Is.EqualTo("left"));
            Assert.That(RallyText.Cause(PointEndCause.Tin,null),Is.EqualTo("tin"));
            Assert.That(RallyText.Cause(PointEndCause.NotUp,null),Is.EqualTo("not up"));
            Assert.That(RallyText.Cause(PointEndCause.DoubleBounce,null),Is.EqualTo("double bounce"));
            Assert.That(RallyText.Cause(PointEndCause.DoubleBounce,ReceptionResult.Late),Is.EqualTo("double bounce (late)"));
            Assert.That(RallyText.Cause(PointEndCause.Out,null),Is.EqualTo("out"));
        });
        [Test] public void RallyText_VsPlateAndServeHint()=>InEnglish(()=>
        {
            Assert.That(RallyText.VsYou,Is.EqualTo("YOU"));Assert.That(RallyText.VsVersus,Is.EqualTo("vs"));Assert.That(RallyText.VsRival,Is.EqualTo("RIVAL"));
            Assert.That(RallyText.VsStyle(RivalStyleId.Completo),Is.EqualTo("All-round"));
            Assert.That(RallyText.ServeHint,Is.EqualTo("Tap the front wall: high for a lob, low for a drive"));
        });
        [Test] public void RivalStyle_DisplayNameIsEnglish_ButTheNameKeptForMetricsIsNot()=>InEnglish(()=>
        {
            Assert.That(RivalStyle.DisplayName(RivalStyleId.Fondista),Is.EqualTo("Retriever"));
            Assert.That(RivalStyle.DisplayName(RivalStyleId.Definidor),Is.EqualTo("Attacker"));
            Assert.That(RivalStyle.DisplayName(RivalStyleId.Completo),Is.EqualTo("All-round"));
            Assert.That(RivalStyle.Name(RivalStyleId.Definidor),Is.EqualTo("Definidor"));
        });
        [Test] public void RivalStyle_DisplayNameInSpanish_IsTheName()
        {
            foreach(RivalStyleId id in Enum.GetValues(typeof(RivalStyleId)))Assert.That(RivalStyle.DisplayName(id),Is.EqualTo(RivalStyle.Name(id)));
        }
        [Test] public void Referee_CallsTinAndMatchBall()=>InEnglish(()=>
        {
            Assert.That(RefereeCall.Tin,Is.EqualTo("Tin!"));Assert.That(RefereeCall.MatchBall,Is.EqualTo("Match ball"));
            var score=new MatchScore(7,2,PlayerId.Human);for(int i=0;i<6;i++)score.PointWon(PlayerId.Human);
            Assert.That(RefereeCall.Call(score,true),Is.EqualTo("Tin! · Match ball · 6–0"));
        });
        [Test] public void Career_TitleRowsLeadAndResults()=>InEnglish(()=>
        {
            Assert.That(CareerLadder.Title,Is.EqualTo("Road to Los Angeles"));Assert.That(CareerLadder.ChampionText,Is.EqualTo("Champion in Los Angeles!"));
            Assert.That(CareerLadder.Stages[0].Event,Is.EqualTo("Neighborhood League"));Assert.That(CareerLadder.Stages[15].Event,Is.EqualTo("Grand Final"));
            Assert.That(CareerLadder.Stages[0].City,Is.EqualTo("Ñuñoa"));
            Assert.That(CareerLadder.LevelName(AiLevel.Medium),Is.EqualTo("Medium"));
            var ladder=CareerLadder.Parse("1:1");
            Assert.That(ladder.RowText(0),Is.EqualTo("1. Neighborhood League · Ñuñoa\nChecho Valdivia · Retriever · Easy · Won"));
            Assert.That(ladder.RowText(1),Is.EqualTo("2. Summer Open · Viña del Mar\nNico Araneda · Attacker · Easy · To play"));
            Assert.That(ladder.RowText(2),Does.EndWith(" · Locked"));
            Assert.That(ladder.Lead,Is.EqualTo("Stage 2 of 16. Win the match to unlock the next one."));
            Assert.That(CareerLadder.Parse("1:8").Lead,Is.EqualTo("Champion in Los Angeles!"));
            Assert.That(CareerLadder.ResultLine(3,CareerOutcome.StageWon),Is.EqualTo("Stage 4 cleared! Stage 5 unlocked: Metropolitan Regional."));
            Assert.That(CareerLadder.ResultLine(15,CareerOutcome.Champion),Is.EqualTo("Champion in Los Angeles!"));
            Assert.That(CareerLadder.ResultLine(2,CareerOutcome.Lost),Is.EqualTo("Road to Los Angeles · Stage 3: try again."));
            Assert.That(CareerLadder.ResultLine(2,CareerOutcome.WonAgain),Is.EqualTo("Road to Los Angeles · Stage 3 won again."));
            Assert.That(CareerLadder.ResultLine(2,CareerOutcome.None),Is.EqualTo(""));
        });
        [Test] public void Career_NewButtons_AndTheRenamedStages()=>InEnglish(()=>
        {
            Assert.That(CareerLadder.NextStageText,Is.EqualTo("Next stage"));
            Assert.That(CareerLadder.RestartText,Is.EqualTo("Start over"));
            Assert.That(CareerLadder.RestartConfirmText,Is.EqualTo("Erase your progress on the road?"));
            Assert.That(CareerLadder.RestartYesText,Is.EqualTo("Yes, start over"));
            Assert.That(CareerLadder.RestartNoText,Is.EqualTo("Cancel"));
            Assert.That(CareerLadder.Stages[14].Event,Is.EqualTo("International Semifinal"));
            Assert.That(CareerLadder.Stages[15].City,Is.EqualTo("Los Ángeles"));
        });
        // Review of #190 (item 7), in English: the final's guide line promises no next stage.
        [Test] public void Career_FinalLead_PromisesNoNextStage()=>InEnglish(()=>
            Assert.That(CareerLadder.Parse("1:7").Lead,Is.EqualTo("Stage 16 of 16. Win the final to become champion in Los Angeles.")));
        [Test] public void ResultCard_PointSummaryAndStrokeOfTheMatch()=>InEnglish(()=>
        {
            var summary=new PointSummary();
            summary.OnPoint(PlayerId.Human,"winner","long");summary.OnPoint(PlayerId.Human,"winner","short");summary.OnPoint(PlayerId.Human,"winner","short");summary.OnPoint(PlayerId.Human,"tin","");
            Assert.That(summary.Line,Is.EqualTo("Your points: 1 deep · 2 short · 1 rival error"));
            summary.OnPoint(PlayerId.Human,"error","");
            Assert.That(summary.Line,Is.EqualTo("Your points: 1 deep · 2 short · 2 rival errors"));
            Assert.That(StrokeOfTheMatch.Line(3,0,0),Is.EqualTo("Shot of the match: 3 Perfects"));
            Assert.That(StrokeOfTheMatch.Line(0,4,0),Is.EqualTo("Shot of the match: 4 boast winners"));
            Assert.That(StrokeOfTheMatch.Line(0,0,5),Is.EqualTo("Shot of the match: 5 volleys"));
            Assert.That(StrokeOfTheMatch.Line(0,0,0),Is.EqualTo(""));
        });
        [Test] public void Drills_NamesRowsAndSplit()=>InEnglish(()=>
        {
            Assert.That(ShotDrills.All.Select(d=>d.Name),Is.EqualTo(new[]{"Drive","Volley","Return"}));
            Assert.That(new ShotDrill("custom","Custom name",0).Name,Is.EqualTo("Custom name"));
            var volley=new ShotDrillRun(ShotDrills.All.Single(d=>d.Id=="volley"));
            volley.Record(ShotDrillVerdict.ValidEarly);volley.Record(ShotDrillVerdict.Other);
            Assert.That(ShotDrillSummary.Rows(volley).Select(r=>r.Label),Is.EqualTo(new[]{"Perfect","Good","Too early!","Too late!","No swing","After the bounce","Other"}));
            Assert.That(ShotDrillSummary.ValidSplit(volley),Is.EqualTo("Early 1 · Late 0"));
        });
    }
}
