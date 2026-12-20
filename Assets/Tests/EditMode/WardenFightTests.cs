using System.Numerics;
using NUnit.Framework;
using PowerFantasy.Simulation;

namespace PowerFantasy.Simulation.Tests
{
    [Category("Combat")]
    public sealed class WardenFightTests
    {
        private static readonly Vector3 Core = Vector3.Zero;
        private static readonly Vector3 Front = Vector3.UnitZ * 40f;

        [Test]
        public void LocksAimAndGapBeforeTheSweepAndTurnsOnlyOnTheNextCycle()
        {
            var fight = NewFight();
            Advance(ref fight, 37);
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Warning));
            var normal = fight.Normal;
            var gap = fight.GapRight;
            Advance(ref fight, 70, Vector3.UnitX * 40f);
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Sweep));
            Assert.That(fight.Normal, Is.EqualTo(normal));
            Assert.That(fight.GapRight, Is.EqualTo(gap));
            AdvanceUntil(ref fight, WardenBeat.Track);
            Advance(ref fight, 1, Vector3.UnitZ * 40f);
            Assert.That(Vector3.Dot(fight.GapRight, gap), Is.EqualTo(0.7071f).Within(0.002f));
        }

        [Test]
        public void CenterAndSolidSectorsAreDangerousButBothOpeningsAndTheRimAreSafe()
        {
            var fight = NewFight();
            AdvanceUntil(ref fight, WardenBeat.Warning);
            Assert.That(fight.IsDangerAt(Core, Core), Is.True, "filled center");
            Assert.That(fight.IsDangerAt(Core, fight.GapUp * 10f), Is.True, "solid sector");
            Assert.That(fight.IsDangerAt(Core, fight.GapRight * 10f), Is.False, "first gap");
            Assert.That(fight.IsDangerAt(Core, -fight.GapRight * 10f), Is.False, "opposite gap");
            Assert.That(fight.IsDangerAt(Core, fight.GapUp * 23f), Is.False, "outside the visible rim");
        }

        [Test]
        public void SweepCatchesAFastCrossingOnceButNotInAGap()
        {
            var fight = NewFight();
            AdvanceUntil(ref fight, WardenBeat.Sweep);
            var danger = fight.GapUp * 10f;
            float offset = fight.WaveOffset;
            Assert.That(fight.Step(1f / 60f, Core, danger + fight.Normal * (offset + 2f),
                danger + fight.Normal * (offset - 2f), CombatDifficulty.Normal), Is.True);
            Assert.That(fight.Step(1f / 60f, Core, danger + fight.Normal * offset,
                danger + fight.Normal * (offset + 3f), CombatDifficulty.Normal), Is.False);
            Assert.That(fight.TookSweepHit, Is.True);

            var clean = NewFight();
            AdvanceUntil(ref clean, WardenBeat.Sweep);
            var opening = clean.GapRight * 10f;
            offset = clean.WaveOffset;
            Assert.That(clean.Step(1f / 60f, Core, opening + clean.Normal * (offset + 2f),
                opening + clean.Normal * (offset - 2f), CombatDifficulty.Normal), Is.False);
            Assert.That(clean.TookSweepHit, Is.False);
        }

        [Test]
        public void StationaryPlayerIsHitByTheWaveOnlyWithinItsFootprintAndTravel()
        {
            var fight = NewFight();
            AdvanceUntil(ref fight, WardenBeat.Sweep);
            Vector3 within = fight.Normal * 14f + fight.GapUp * 8f;
            Advance(ref fight, 50, within);
            Assert.That(fight.TookSweepHit, Is.True);

            var distant = NewFight();
            AdvanceUntil(ref distant, WardenBeat.Sweep);
            Vector3 outsideTravel = distant.Normal * 35f + distant.GapUp * 8f;
            Advance(ref distant, 60, outsideTravel);
            Assert.That(distant.TookSweepHit, Is.False);
        }

        [Test]
        public void AStepThatStraddlesTheEndOfSweepStillChecksTheLastPartOfTheWave()
        {
            var fight = NewFight();
            AdvanceUntil(ref fight, WardenBeat.Sweep);
            Vector3 at = fight.Normal * 31.32f + fight.GapUp * 8f;
            bool hit = fight.Step(WardenFightState.SweepSeconds + 0.02f, Core, at, at, CombatDifficulty.Normal);
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Exposed));
            Assert.That(hit, Is.True);
        }

        [Test]
        public void RearImpactIsCountedOnlyDuringAnOpeningAndOnlyOnce()
        {
            var fight = NewFight();
            Assert.That(fight.TryBreakSeal(Core, -Vector3.UnitZ), Is.False);
            AdvanceUntil(ref fight, WardenBeat.Exposed);
            Assert.That(fight.TryBreakSeal(Core, fight.Normal), Is.False, "front remains shielded");
            Assert.That(fight.TryBreakSeal(Core, fight.GapRight), Is.False, "side remains shielded");
            Assert.That(fight.TryBreakSeal(Core, -fight.Normal), Is.True);
            Assert.That(fight.SealsRemaining, Is.EqualTo(2));
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Reform));
            Assert.That(fight.TryBreakSeal(Core, -fight.Normal), Is.False);
        }

        [Test]
        public void ThirdRearHitEndsFightAndNewRoundRestoresEverySeal()
        {
            var fight = NewFight();
            for (int i = 0; i < 3; i++)
            {
                AdvanceUntil(ref fight, WardenBeat.Exposed);
                Assert.That(fight.TryBreakSeal(Core, -fight.Normal), Is.True);
            }
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Defeated));
            Assert.That(fight.SealsRemaining, Is.Zero);
            fight = NewFight();
            Assert.That(fight.SealsRemaining, Is.EqualTo(3));
            Assert.That(fight.Beat, Is.EqualTo(WardenBeat.Track));
            Assert.That(fight.TookSweepHit, Is.False);
        }

        [Test]
        public void ExposureExpiresAndVerticalTrackingKeepsAnOrthonormalFrame()
        {
            var fight = NewFight();
            var above = Vector3.UnitY * 40f;
            Advance(ref fight, 37, above);
            Assert.That(Vector3.Dot(fight.Normal, fight.GapRight), Is.EqualTo(0f).Within(0.001f));
            Assert.That(Vector3.Dot(fight.GapRight, fight.GapUp), Is.EqualTo(0f).Within(0.001f));
            Assert.That(fight.GapUp.Length(), Is.EqualTo(1f).Within(0.001f));
            AdvanceUntil(ref fight, WardenBeat.Exposed);
            AdvanceUntil(ref fight, WardenBeat.Reform);
            Assert.That(fight.TryBreakSeal(Core, -fight.Normal), Is.False);
            Assert.That(fight.SealsRemaining, Is.EqualTo(3));
        }

        [Test]
        public void EasyWarningLastsLongerAndHardWarningEndsEarlier()
        {
            var easy = NewFight();
            var hard = NewFight();
            for (int i = 0; i < 93; i++)
            {
                easy.Step(1f / 60f, Core, Front, Front, CombatDifficulty.Easy);
                hard.Step(1f / 60f, Core, Front, Front, CombatDifficulty.Hard);
            }
            Assert.That(easy.Beat, Is.EqualTo(WardenBeat.Warning));
            Assert.That(hard.Beat, Is.EqualTo(WardenBeat.Sweep));
        }

        private static WardenFightState NewFight() => WardenFightState.Start(Core, Front);

        private static void Advance(ref WardenFightState fight, int ticks, Vector3? position = null)
        {
            Vector3 at = position ?? Front;
            for (int i = 0; i < ticks; i++)
                fight.Step(1f / 60f, Core, at, at, CombatDifficulty.Normal);
        }

        private static void AdvanceUntil(ref WardenFightState fight, WardenBeat beat)
        {
            for (int i = 0; i < 450 && fight.Beat != beat; i++)
                Advance(ref fight, 1);
            Assert.That(fight.Beat, Is.EqualTo(beat), "beat should be reached within a cycle");
        }
    }
}
