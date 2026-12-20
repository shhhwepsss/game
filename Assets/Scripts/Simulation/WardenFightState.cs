using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    public enum WardenBeat { Track, Warning, Sweep, Exposed, Reform, Defeated }

    /// <summary>Fixed-tick rules for the Storm Warden. The view and hit test share the same plane.</summary>
    public struct WardenFightState
    {
        public const int SealCount = 3;
        public const float Radius = 22f;
        public const float FilledCenterRadius = 2.5f;
        public const float GapHalfDegrees = 24f;
        public const float TrackSeconds = 0.60f;
        public const float SweepSeconds = 0.95f;
        public const float ReformSeconds = 0.70f;
        private const float WaveStart = 1.4f;
        private const float WaveTravel = 30f;

        public WardenBeat Beat { get; private set; }
        public Vector3 Normal { get; private set; }
        public Vector3 GapRight { get; private set; }
        public Vector3 GapUp { get; private set; }
        public int SealsRemaining { get; private set; }
        public int Cycle { get; private set; }
        public bool TookSweepHit { get; private set; }
        private float elapsed;

        public float WaveOffset => Beat == WardenBeat.Sweep ? OffsetAt(elapsed) : WaveStart;
        public float Progress(CombatDifficulty difficulty) => Beat == WardenBeat.Defeated
            ? 1f
            : Math.Clamp(elapsed / Duration(difficulty), 0f, 1f);

        public static WardenFightState Start(Vector3 core, Vector3 player)
        {
            var fight = new WardenFightState { SealsRemaining = SealCount };
            fight.Track(core, player);
            return fight;
        }

        public bool Step(float deltaTime, Vector3 core, Vector3 playerFrom, Vector3 playerTo, CombatDifficulty difficulty)
        {
            if (deltaTime <= 0f || Beat == WardenBeat.Defeated)
                return false;

            bool hit = false;
            float processed = 0f;
            while (deltaTime - processed > 0.000001f && Beat != WardenBeat.Defeated)
            {
                float duration = Duration(difficulty);
                float slice = MathF.Min(deltaTime - processed, MathF.Max(0f, duration - elapsed));
                Vector3 from = Vector3.Lerp(playerFrom, playerTo, processed / deltaTime);
                Vector3 to = Vector3.Lerp(playerFrom, playerTo, (processed + slice) / deltaTime);

                if (Beat == WardenBeat.Track)
                    Track(core, to);
                else if (Beat == WardenBeat.Sweep && !TookSweepHit &&
                    IntersectsWave(core, from, to, OffsetAt(elapsed), OffsetAt(elapsed + slice)))
                {
                    TookSweepHit = true;
                    hit = true;
                }

                elapsed += slice;
                processed += slice;
                if (elapsed < duration - 0.000001f)
                    break;
                AdvanceBeat();
            }
            return hit;
        }

        public bool IsDangerAt(Vector3 core, Vector3 position)
        {
            Vector3 offset = position - core;
            float x = Vector3.Dot(offset, GapRight);
            float y = Vector3.Dot(offset, GapUp);
            float radialSquared = x * x + y * y;
            if (radialSquared > Radius * Radius)
                return false;
            if (radialSquared < FilledCenterRadius * FilledCenterRadius)
                return true;

            // Both gaps are open around the positive and negative local horizontal axes.
            float halfGap = GapHalfDegrees * MathF.PI / 180f;
            return MathF.Abs(y) > MathF.Abs(x) * MathF.Tan(halfGap);
        }

        public bool TryBreakSeal(Vector3 core, Vector3 impact)
        {
            if (Beat != WardenBeat.Exposed || Vector3.Dot(impact - core, Normal) >= -0.02f)
                return false;

            SealsRemaining--;
            elapsed = 0f;
            Beat = SealsRemaining > 0 ? WardenBeat.Reform : WardenBeat.Defeated;
            return true;
        }

        private bool IntersectsWave(Vector3 core, Vector3 from, Vector3 to, float previousOffset, float nextOffset)
        {
            float before = Vector3.Dot(from - core, Normal) - previousOffset;
            float after = Vector3.Dot(to - core, Normal) - nextOffset;
            // Relative motion includes the wave itself, even when the player is stationary.
            if ((before > 0f && after > 0f) || (before < 0f && after < 0f))
                return false;
            float change = before - after;
            if (MathF.Abs(change) <= 0.00001f)
                return IsDangerAt(core, from) || IsDangerAt(core, (from + to) * 0.5f) || IsDangerAt(core, to);
            float contact = Math.Clamp(before / change, 0f, 1f);
            return IsDangerAt(core, Vector3.Lerp(from, to, contact));
        }

        private void Track(Vector3 core, Vector3 player)
        {
            Vector3 towardPlayer = player - core;
            if (towardPlayer.LengthSquared() > 0.0001f)
                Normal = Vector3.Normalize(towardPlayer);
            else if (Normal.LengthSquared() < 0.5f)
                Normal = Vector3.UnitZ;

            Vector3 referenceUp = MathF.Abs(Vector3.Dot(Normal, Vector3.UnitY)) > 0.99f
                ? Vector3.UnitZ
                : Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(referenceUp, Normal));
            Vector3 up = Vector3.Cross(Normal, right);
            float angle = (55f + 45f * (Cycle % 8)) * MathF.PI / 180f;
            float sine = MathF.Sin(angle), cosine = MathF.Cos(angle);
            GapRight = right * cosine + up * sine;
            GapUp = -right * sine + up * cosine;
        }

        private void AdvanceBeat()
        {
            elapsed = 0f;
            switch (Beat)
            {
                case WardenBeat.Track: Beat = WardenBeat.Warning; break;
                case WardenBeat.Warning:
                    TookSweepHit = false;
                    Beat = WardenBeat.Sweep;
                    break;
                case WardenBeat.Sweep: Beat = WardenBeat.Exposed; break;
                case WardenBeat.Exposed: Beat = WardenBeat.Reform; break;
                case WardenBeat.Reform:
                    Cycle++;
                    Beat = WardenBeat.Track;
                    break;
            }
        }

        private static float OffsetAt(float time) => WaveStart + WaveTravel * Math.Clamp(time / SweepSeconds, 0f, 1f);

        private float Duration(CombatDifficulty difficulty) => Beat switch
        {
            WardenBeat.Track => TrackSeconds,
            WardenBeat.Warning => difficulty switch
            {
                CombatDifficulty.Easy => 1.30f,
                CombatDifficulty.Hard => 0.82f,
                _ => 1.05f
            },
            WardenBeat.Sweep => SweepSeconds,
            WardenBeat.Exposed => difficulty switch
            {
                CombatDifficulty.Easy => 2.30f,
                CombatDifficulty.Hard => 1.42f,
                _ => 1.80f
            },
            _ => ReformSeconds
        };
    }
}
