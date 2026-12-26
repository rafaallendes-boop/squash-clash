using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // What a few rallies known by heart do not show: 24 matches, one for each line, level and hand, with a finger that errs by 0 to 90 ms in
    // turns, against the limits of the other tests.
    public sealed partial class ZTitanMotionTests
    {
        private sealed class Fault { public int From, Last = -99; public float Worst; }
        private readonly Dictionary<string, Fault> faults = new Dictionary<string, Fault>();
        private readonly StringBuilder broken = new StringBuilder(), forced = new StringBuilder(); private int never, passing;

        // One line for every time something goes wrong, with the worst of it.
        private void Broken(string play, string what, int at, float value, bool more = true)
        {
            if (!faults.TryGetValue(what, out var fault)) faults[what] = fault = new Fault();
            if (at - fault.Last > 12) { Close(play, what, fault); fault.From = at; fault.Worst = value; }
            fault.Last = at; fault.Worst = more ? Mathf.Max(fault.Worst, value) : Mathf.Min(fault.Worst, value);
        }
        private void Close(string play, string what, Fault fault)
        {
            if (fault.Last < 0) return;
            string line = $"[{play}: {what} {fault.Worst:F3} at {fault.From}-{fault.Last}] "; int frames = fault.Last - fault.From + 1; fault.Last = -99;
            // Rule E1 decides where the player's strings are: they wait on the side of the other hand, and go to the ball and back in a straight
            // line and in a few frames, wherever the body is. The hand goes with them: through the shirt or by the head, or a little behind.
            // Waiting, it may rest a centimetre and a half into the shirt. Nothing else of the player is excused, and nothing of the rival.
            int most = 0; float worst = fault.Worst;
            if (what == "human hand in the trunk") most = worst < .9f ? 2 : 12;
            else if (what == "human grip" && worst < .08f || what == "human racket by the head" && worst > .10f || what == "human racket turned" && worst < 90) most = 2;
            if (frames <= most) { passing++; forced.Append(line); } else { never++; broken.Append(line); }
        }

        private void Look(string play)
        {
            for (int f = 0; f < 2; f++)
                for (int n = 30; n < drawn[f].Count; n++)
                {
                    var a = drawn[f][n - 1]; var d = drawn[f][n]; string who = f == 0 ? "human " : "rival ";
                    // Between two points gameplay puts the body on its next spot at once, and the figure walks there.
                    bool moved = (d.Waist - d.Hip - a.Waist + a.Hip).magnitude > .3f;
                    float speed = (moved ? d.Waist - a.Waist : d.Hip - a.Hip).magnitude * 60; if (speed > 6) Broken(play, who + "hips", n, speed);
                    if (d.Hip.y < Mathf.Lerp(.47f, .41f, AthleteMotion.Frontness(d.Waist.z - d.Hip.z))) Broken(play, who + "low", n, d.Hip.y, false);
                    var up = d.Neck - d.Waist; float lean = Vector3.Angle(up, Vector3.up), toward = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
                    if (lean > 47) Broken(play, who + "lean", n, lean); if (toward > 29) Broken(play, who + "lean to the camera", n, toward);
                    var shaft = d.Racket - d.Hand; float t = Mathf.Clamp01(Vector3.Dot(d.Head - d.Hand, shaft) / Mathf.Max(1e-6f, shaft.sqrMagnitude)), gap = (d.Hand + shaft * t - d.Head).magnitude;
                    if (gap < .16f) Broken(play, who + "racket by the head", n, gap, false);
                    float skin = Skin(d, d.Hand); if (skin < 1) Broken(play, who + "hand in the trunk", n, skin, false);
                    if (f == 1) for (int k = 1; k < 5; k++) if (Skin(d, d.Hand + shaft * (k * .25f)) < 1) Broken(play, who + "racket in the trunk", n, Skin(d, d.Hand + shaft * (k * .25f)), false);
                    for (int i = 0; i < 2; i++)
                    {
                        float slid = (d.Shoe[i] - a.Shoe[i]).magnitude;
                        if (slid > .006f && a.Shoe[i].y < .0505f && d.Shoe[i].y < .0505f && a.ShoeUp[i].y > .9999f && d.ShoeUp[i].y > .9999f) Broken(play, who + "shoe", n, slid);
                        if (d.Knee[i] < 4) Broken(play, who + "knee", n, d.Knee[i], false);
                        // A sole on the floor rolls over its toes or its heel: one of them stays. It does not snap.
                        float dragged = Mathf.Min((d.Toe[i] - a.Toe[i]).magnitude, (d.Heel[i] - a.Heel[i]).magnitude); if (a.Down[i] && d.Down[i] && dragged > .008f) Broken(play, who + "toe", n, dragged);
                        float rolled = Vector3.Angle(a.ShoeUp[i], d.ShoeUp[i]); if (a.Down[i] && d.Down[i] && rolled > 13) Broken(play, who + "sole", n, rolled);
                    }
                    if (d.Grip > .03f) Broken(play, who + "grip", n, d.Grip);
                    // Away from the hit the racket turns in the hand as fast as a wrist does.
                    float turned = Vector3.Angle(d.Racket - d.Hand, a.Racket - a.Hand); if (turned > 45 && Mathf.Abs(d.Coming) > .08f) Broken(play, who + "racket turned", n, turned);
                    // The player's racket goes to the ball in the time of the contact window, from wherever it is.
                    float swung = (d.Racket - a.Racket).magnitude * 60; if (f == 1 && swung > 40) Broken(play, who + "racket", n, swung);
                }
            // After the hit the player's racket goes home as fast as an arm takes it, all the way: not at once when the swing is over. After a serve
            // so does the racket of whoever served.
            foreach (var shot in shots) if (shot.Who == 0) Home(play, 0, shot.At);
            for (int n = 1; n < drawn[0].Count; n++)
                if (drawn[0][n - 1].Phase == RallyPhase.PointOver && drawn[0][n].Phase != RallyPhase.PointOver) Home(play, drawn[0][n].Phase == RallyPhase.RivalReception ? 0 : 1, n);
            foreach (var fault in faults) Close(play, fault.Key, fault.Value);
        }

        private void Home(string play, int who, int hit)
        {
            for (int n = hit + 10; n < Mathf.Min(hit + 60, drawn[who].Count); n++)
            {
                float fast = (drawn[who][n].Racket - drawn[who][n].Waist - drawn[who][n - 1].Racket + drawn[who][n - 1].Waist).magnitude * 60;
                if (fast > 12) Broken(play, (who == 0 ? "human " : "rival ") + "racket on its way home", n, fast);
            }
        }

        [UnityTest, Timeout(300000)] public IEnumerator InManyMatches_TheBodyHoldsTogether()
        {
            int hits = 0; broken.Clear(); forced.Clear(); faults.Clear(); never = passing = 0;
            for (int m = 0; m < 24; m++)
            {
                var line = (ShotLine)(m % 4); var level = (AiLevel)(m / 4 % 3); int missMs = (m + m / 4) % 4 * 30; Handedness.Left = m >= 12;
                yield return Boot(m + 1, 100, missMs, 5, line, level);
                for (int i = 0; i < 30 * 60; i++) { Advance(); if (i % 300 == 0) yield return null; }
                Look($"match {m + 1}, {line}, {level}, {missMs} ms{(Handedness.Left ? ", left" : "")}"); hits += shots.Count;
            }
            string all = $"{hits} hits, {never} never allowed: {broken} {passing} that rule E1 forces: {forced}"; Debug.Log(all);
            Assert.That(hits, Is.GreaterThan(200)); Assert.That(never, Is.Zero, all); Assert.That(passing, Is.LessThanOrEqualTo(hits / 10), all);
        }
    }
}
