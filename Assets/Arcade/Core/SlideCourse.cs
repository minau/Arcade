using System;
using static System.Math;

namespace Arcade.Core
{
    [Serializable]
    public sealed class SlideTuning
    {
        public float initialSpeed = 11, cruiseSpeed = 25, maxSpeed = 32, acceleration = 4.7f;
        public float steering = 11.6f, response = 7.6f, iceGrip = .36f, airGrip = .21f;
        public float curveForce = .20f, deadZone = .026f, fullSteer = .215f;
        public float easyWidth = 8.6f, expertWidth = 4.9f, expertDistance = 3000;
        public float minReaction = 1.13f, easyGap = 47, hardGap = 35, safeRadius = 1.48f;
        public float jumpSpeed = 12.5f, gravity = 18.5f, landingGripTime = .32f;
        public float edgeMargin = 1.15f, graze = .43f, near = .98f;
        public float comboWindow = 4.4f, driftTime = .38f;
        public int pointsPerMeter = 10, jump = 100, airPerSecond = 160, landing = 160;
        public int nearBonus = 180, drift = 90, maxMultiplier = 5;
        public float openingBoost = 7, firstTurn = 2.35f;
        public int biscuitPoints = 100, fullRowBonus = 200;
        public float pickupRadius = .66f, rowChance = .54f, powerChance = .18f;
        public float duckTime = .88f, swipeThreshold = .075f;
        public float boostTime = 4, boostFactor = 1.20f, doubleTime = 6;
        public float spinTime = .57f, spinRecovery = 1.15f, shotWarning = 1.36f;
        public float MaxBoostSpeed => maxSpeed * boostFactor;

        public float Level(float distance) => Clamp(distance / expertDistance, 0, 1);
        public float Pace(float distance)
        {
            float early = Clamp(distance / 570, 0, 1);
            return initialSpeed + openingBoost * Clamp(1 - distance / 570, 0, 1) + (cruiseSpeed - initialSpeed) * early +
                (maxSpeed - cruiseSpeed) * Clamp((distance - 570) / 1830, 0, 1);
        }
    }

    public enum Hazard { Pine, Stone, Log, Powder, Fence }
    public enum Feature { Glade, Woods, Slalom, Steep, Roll, Ramp, Narrows, Ice, Landing, Branch, Lift }
    public enum TreatPower { None, Turbo, Double }

    public readonly struct Block
    {
        public readonly Hazard Kind;
        public readonly float Offset;
        public Block(Hazard kind, float offset) { Kind = kind; Offset = offset; }
        // Visual half width plus the inner part of the runners.
        public float Radius => Kind switch
        {
            Hazard.Pine => .80f, Hazard.Stone => 1.08f, Hazard.Log => 1.61f,
            Hazard.Fence => 1.68f, _ => 1.12f
        };
    }

    public readonly struct Slope
    {
        public readonly float X, Y, Turn, Grade, Curve, Width;
        public Slope(float x, float y, float turn, float grade, float curve, float width)
        {
            X = x; Y = y; Turn = turn; Grade = grade; Curve = curve; Width = width;
        }
    }

    public readonly struct Biscuit
    {
        public readonly float Distance, Offset;
        public readonly TreatPower Power;
        public Biscuit(float distance, float offset, TreatPower power = TreatPower.None)
        {
            Distance = distance;
            Offset = offset;
            Power = power;
        }
    }

    // One Hermite span. Adjacent spans share value and tangent on both axes.
    public sealed class SnowSection
    {
        public const int Capacity = 6;
        public readonly Block[] Blocks = new Block[Capacity];
        public readonly Biscuit[] Biscuits = new Biscuit[Capacity];
        public int Id, Count, BiscuitCount, PassedBiscuits, Collected;
        public Feature Style;
        public bool Cable;
        public int LiftGate, CliffSide;
        public bool Shot;
        public const float LaneWidth = 2.48f, ShotRadius = 1.17f;
        public int FreeLane => Sign(Gate);
        public bool IsCliff(float d, float x) => CliffSide * x > 0 && Abs(d - Mark) <= Length * .3125f;
        public static int Lane(float x) => Abs(x) < LaneWidth * .5f ? 0 : Sign(x);
        public bool HasTree(int lane) => Style == Feature.Lift && lane != FreeLane && !(Shot && lane == 0);
        public bool IsGap(float d) => Style == Feature.Ramp && d >= Mark && d < Mark + SlideCourse.Gap;
        public float Start, Length, Gate, IceSide;
        public float End => Start + Length;
        public float Mark => Start + Length * .5f;
        public Slope A, B;

        public Slope Sample(float d)
        {
            float t = Clamp((d - Start) / Length, 0, 1);
            float k = t * t * (3 - 2 * t);
            float u = t * (1 - t) * (1 - t), v = -t * t * (1 - t);
            float m = 6 * t * (1 - t) / Length;
            float b = 1 - 4 * t + 3 * t * t, c = 3 * t * t - 2 * t;
            float dx = B.X - A.X, dy = B.Y - A.Y;
            float hill = Style == Feature.Roll ? 1.36f : 0;
            return new Slope(
                A.X + dx * k + Length * (u * A.Turn + v * B.Turn),
                A.Y + dy * k + Length * (u * A.Grade + v * B.Grade) + hill * 16 * t * t * (1 - t) * (1 - t),
                dx * m + b * A.Turn + c * B.Turn,
                dy * m + b * A.Grade + c * B.Grade + hill * 32 * t * (1 - t) * (1 - 2 * t) / Length,
                (dx * (6 - 12 * t) / Length + (6 * t - 4) * A.Turn + (6 * t - 2) * B.Turn) / Length,
                A.Width + (B.Width - A.Width) * k);
        }

        public bool OnIce(float d, float x) => Style == Feature.Ice && Math.Abs(d - Mark) < 8 &&
            Math.Abs(x - IceSide) < 2.45f;
    }

    public sealed class SlideCourse
    {
        public const int Pool = 9;
        public const float Gap = 11, CableHeight = 7.65f, Swing = 3.25f;
        public const float Lip = .92f, RampLength = 5.2f, RampRadius = 1.45f;
        readonly SnowSection[] spans = new SnowSection[Pool];
        readonly SlideTuning tuning;
        uint state;
        int first, serial, sinceRamp, openingSide, ramps, sinceBranch, sinceShot, sinceCliff, cliffSide, liftSide;
        uint treats;
        float TreatRandom()
        {
            treats = unchecked(treats * 1664525u + 1013904223u);
            return (treats >> 8) / 16777216f;
        }

        public SlideCourse(SlideTuning settings)
        {
            tuning = settings;
            for (int i = 0; i < Pool; i++) spans[i] = new SnowSection();
        }

        public SnowSection this[int i] => spans[(first + i) % Pool];

        public void Reset(int seed)
        {
            state = seed == 0 ? 12345u : unchecked((uint)seed);
            first = serial = sinceRamp = ramps = sinceBranch = 0;
            treats = state ^ 0x6B39FA71u;
            openingSide = (state & 1) == 0 ? -1 : 1;
            sinceShot = sinceCliff = 0;
            cliffSide = openingSide;
            liftSide = -openingSide;
            for (int i = 0; i < Pool; i++) Fill(this[i], i == 0 ? null : this[i - 1], tuning.initialSpeed);
        }

        public void Stream(float distance, float speed)
        {
            while (distance > this[0].End + 14)
            {
                var old = this[0];
                Fill(old, this[Pool - 1], speed);
                first = (first + 1) % Pool;
            }
        }

        public SnowSection At(float distance)
        {
            for (int i = 0; i < Pool - 1; i++)
                if (distance < this[i].End) return this[i];
            return this[Pool - 1];
        }

        public Slope Sample(float distance) => At(distance).Sample(distance);

        float Random()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 65535) / 65536f;
        }

        // Draw from a separate stream. A detour is optional and always clears the obstacles.
        void PlaceBiscuits(SnowSection s)
        {
            if (s.Style is Feature.Ramp or Feature.Landing or Feature.Lift || s.Id == 2 || s.Id == 3) return;
            if (s.Id > 1 && TreatRandom() >= tuning.rowChance) return;
            int count = s.Id == 1 ? 3 : TreatRandom() < .72f ? 3 : 4;
            int side = s.Id == 1 ? -openingSide : TreatRandom() < .5f ? -1 : 1;
            float offset = 0;
            bool valid = false;
            for (int attempt = 0; attempt < 4; attempt++, side = -side)
            {
                offset = s.Id == 1 ? side * 1.28f : s.Gate + side * (attempt < 2 ? 2f : .91f);
                if (Abs(offset) + 1.12f > Min(s.A.Width, s.B.Width)) continue;
                valid = true;
                for (int j = 0; j < s.Count; j++)
                    if (Abs(s.Blocks[j].Offset - offset) < s.Blocks[j].Radius + .94f) valid = false;
                if (valid) break;
            }
            if (!valid) return;
            var power = s.Id > 1 && TreatRandom() < tuning.powerChance ?
                (TreatRandom() < .5f ? TreatPower.Turbo : TreatPower.Double) : TreatPower.None;
            s.BiscuitCount = count;
            for (int i = 0; i < count; i++)
            {
                float f = i / (count - 1f);
                float d = s.Id == 1 ? 5 + i * 4.5f : s.Mark + (f - .5f) * 13;
                float x = s.Id == 1 ? offset * (.23f + .77f * f) : offset + side * .34f * (f - .5f);
                s.Biscuits[i] = new Biscuit(d, x, i == count - 1 ? power : TreatPower.None);
            }
        }

        void Fill(SnowSection s, SnowSection last, float speed)
        {
            s.Id = ++serial;
            s.Shot = false;
            s.CliffSide = 0;
            sinceShot++;
            sinceCliff++;
            s.Count = s.BiscuitCount = s.PassedBiscuits = s.Collected = 0;
            s.Start = last?.End ?? -24;
            float d = Max(0, s.Start);
            float level = tuning.Level(d);
            float pace = Max(speed, tuning.Pace(d + 80));
            float gap = tuning.easyGap + (tuning.hardGap - tuning.easyGap) * level;
            s.Length = Max(gap + 7 * (Random() - .5f), pace * tuning.minReaction);
            // Give the first slalom a consistent rhythm even when the seed mirrors it.
            s.Length = s.Id switch { 1 => 40, 2 => 30, 3 => 34, 4 => 36, 5 => 39, _ => s.Length };
            s.A = last?.B ?? new Slope(0, 5.3f, 0, -.22f, 0, tuning.easyWidth);
            bool landing = last?.Style == Feature.Ramp || last?.LiftGate == 3;
            s.LiftGate = last != null && last.Cable && last.Style != Feature.Ramp && last.LiftGate < 3 ?
                last.LiftGate + 1 : 0;
            float pick = Random();
            s.Style = landing ? Feature.Landing : s.LiftGate > 0 ? Feature.Lift :
                s.Id == 4 || s.Id == 10 || s.Id > 10 && (sinceRamp >= 6 || sinceRamp >= 4 && pick < .23f) ? Feature.Ramp :
                s.Id == 6 || s.Id > 10 && sinceBranch >= 4 && (pick < .46f || sinceBranch >= 6) ? Feature.Branch :
                d < 145 ? Feature.Glade :
                d > 670 && pick < .10f + .17f * level && last.Style != Feature.Ice ? Feature.Ice :
                d > 800 && pick < .35f ? Feature.Narrows :
                pick < .51f ? Feature.Steep : pick < .65f ? Feature.Roll :
                pick < .81f || d < 470 ? Feature.Woods : Feature.Slalom;
            bool ramp = s.Style == Feature.Ramp;
            if (ramp) ramps++;
            s.Cable = ramp ? ramps % 2 == 0 : s.LiftGate > 0 || landing && last.Style == Feature.Ramp && last.Cable;
            sinceRamp = ramp || s.Cable ? 0 : sinceRamp + 1;
            sinceBranch = s.Style == Feature.Branch ? 0 : sinceBranch + 1;
            if (s.Cable || landing) s.Length = Max(s.Length, s.Style == Feature.Lift ? 42 : 46);
            float width = tuning.easyWidth + (tuning.expertWidth - tuning.easyWidth) * (float)Sqrt(level);
            if (s.Style == Feature.Narrows) width -= .55f;
            if (ramp || landing || s.Cable) width += .65f;

            // Limit changes of heading so the next gate stays within the look-ahead.
            float bend = d < 145 ? .055f : .19f + .29f * level;
            float aim = (Random() * 2 - 1) * bend - s.A.X * .016f;
            if (s.Id == 2) aim = openingSide * .16f;
            if (s.Id == 3) aim = -openingSide * .145f;
            if (s.Style == Feature.Slalom) aim = (s.A.Turn < 0 ? 1 : -1) * bend;
            if (s.Style == Feature.Glade && d == 0 || ramp || landing || s.Cable) aim = 0;
            float turn = Clamp(aim, s.A.Turn - .64f, s.A.Turn + .64f);
            float grade = ramp || landing || s.Cable ? -.235f : s.Style == Feature.Steep ? -.365f : -.14f - .14f * Random();
            s.B = new Slope(s.A.X + (s.A.Turn + turn) * s.Length * .5f,
                s.A.Y + (s.A.Grade + grade) * s.Length * .5f, turn, grade, 0, width);

            float limit = Min(width, s.A.Width) - tuning.safeRadius - .4f;
            float reach = Min(4.5f, .29f * tuning.steering * s.Length / pace);
            float previous = last?.Gate ?? 0;
            float gate = (2 * Random() - 1) * limit;
            if (s.Style == Feature.Slalom) gate = previous < 0 ? limit : -limit;
            s.Gate = Clamp(Clamp(gate, previous - reach, previous + reach), -limit, limit);
            if (s.Id <= 4) s.Gate = s.Id switch
            {
                2 => openingSide * tuning.firstTurn,
                3 => -openingSide * tuning.firstTurn,
                _ => 0
            };
            if (landing) s.Gate = previous;
            if (ramp) s.Gate = Clamp(s.Gate, -2.35f, 2.35f);
            s.IceSide = Clamp(s.Gate + (Random() < .5f ? -1 : 1) * 2.2f, -width + 2.55f, width - 2.55f);
            if (s.Style == Feature.Lift)
            {
                if (s.LiftGate == 1) liftSide = -liftSide;
                s.Gate = (2 - s.LiftGate) * liftSide * SnowSection.LaneWidth;
                s.Shot = s.LiftGate == 3;
            }
            if (s.Style == Feature.Branch) s.Gate = Clamp(previous, -1.4f, 1.4f);
            if (s.Id == 2)
            {
                s.Blocks[s.Count++] = new Block(Hazard.Powder, -.46f * openingSide);
                return;
            }
            if (s.Id == 3)
            {
                s.Blocks[s.Count++] = new Block(Hazard.Pine, .28f * openingSide);
                s.Blocks[s.Count++] = new Block(Hazard.Log, 3.04f * openingSide);
                return;
            }
            if (ramp || landing || s.Cable) return;
            if (s.Id == 1 || s.Style == Feature.Branch)
            {
                PlaceBiscuits(s);
                return;
            }

            // The projectile passes through the middle. Preserve a clear escape
            // on either side, including at the narrowest part of the run.
            if (s.Id == 7 || s.Id > 10 && sinceShot >= 5 && s.Style != Feature.Ice)
            {
                sinceShot = 0;
                s.Shot = true;
                s.Gate = (previous == 0 ? openingSide : Sign(previous)) * Min(limit, SnowSection.LaneWidth);
                return;
            }
            if (s.Id == 8 || s.Id > 10 && sinceCliff >= 4)
            {
                sinceCliff = 0;
                s.CliffSide = cliffSide;
                cliffSide = -cliffSide;
            }

            // Grow each obstacle row outwards from a guaranteed clear corridor.
            float clearance = tuning.safeRadius + (1 - level) * .58f;
            int side = s.Gate > 0 ? -1 : 1;
            int budget = d < 350 ? 1 : d < 720 ? 2 : d < 1500 ? 3 : 5;
            float edge = (s.A.Width + s.B.Width) * .5f;
            for (int pass = 0; pass < 2 && s.Count < budget; pass++, side = -side)
            {
                float extent = clearance + Random() * .28f;
                for (int n = 0; n < 3 && s.Count < budget; n++)
                {
                    var kind = (Hazard)(int)(Random() * (d < 380 ? 4 : 5));
                    float radius = new Block(kind, 0).Radius;
                    float x = s.Gate + side * (extent + radius);
                    if (Abs(x) > edge - .2f) break;
                    s.Blocks[s.Count++] = new Block(kind, x);
                    extent += radius * 2 + .12f;
                    if (n == 0 && budget == 2) break;
                }
            }
            PlaceBiscuits(s);
        }
    }
}
