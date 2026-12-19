using System;
using static System.Math;

namespace Arcade.Core
{
    public enum SlideEvent { Jump, Land, SoftLand, Drift, Near, Scrape, Crash }
    public enum SlideLoss { None, Pine, Stone, Log, Fence, Edge, Ravine, Branch, Treetop, Snowball, Cliff }

    public sealed class SlideScore
    {
        readonly SlideTuning tuning;
        int bonuses, meters;
        float window;
        public float DoubleLeft { get; private set; }
        public float TurboLeft { get; private set; }
        int Multiplier => DoubleLeft > 0 ? 2 : 1;
        public int Points => meters * tuning.pointsPerMeter + bonuses;
        public int Chain { get; private set; }
        public int Best { get; private set; }
        public int Jumps { get; private set; }
        public int Biscuits { get; private set; }
        public int FullRows { get; private set; }
        public event Action<int, int, bool> Pickup;
        public int Factor => Min(tuning.maxMultiplier, 1 + Chain / 3);
        public event Action<SlideEvent, int> Feedback;

        public SlideScore(SlideTuning settings) => tuning = settings;
        public void Reset() { bonuses = meters = Chain = Best = Jumps = Biscuits = FullRows = 0; DoubleLeft = TurboLeft = window = 0; }
        public void Tick(float distance, float dt)
        {
            DoubleLeft = Max(0, DoubleLeft - dt);
            TurboLeft = Max(0, TurboLeft - dt);
            if (DoubleLeft > 0) bonuses += ((int)distance - meters) * tuning.pointsPerMeter;
            meters = (int)distance;
            if ((window -= dt) <= 0) Chain = 0;
        }

        // Treats have their own row reward. They neither consume nor extend a skill combo.
        public void Collect(int inRow, bool complete, TreatPower power = TreatPower.None)
        {
            if (power == TreatPower.Double) DoubleLeft = tuning.doubleTime;
            if (power == TreatPower.Turbo) TurboLeft = tuning.boostTime;
            Biscuits++;
            if (complete) FullRows++;
            int gain = Multiplier * (tuning.biscuitPoints + (complete ? tuning.fullRowBonus : 0));
            bonuses += gain;
            Pickup?.Invoke(gain, inRow, complete);
        }

        public void Award(SlideEvent action, float air = 0)
        {
            int value = action switch
            {
                SlideEvent.Jump => tuning.jump,
                SlideEvent.Land => tuning.landing + (int)(air * tuning.airPerSecond),
                SlideEvent.SoftLand => (int)(air * tuning.airPerSecond),
                SlideEvent.Near => tuning.nearBonus,
                SlideEvent.Drift => tuning.drift,
                _ => 0
            };
            if (action is SlideEvent.Land or SlideEvent.SoftLand) Jumps++;
            if (value > 0)
            {
                window = tuning.comboWindow;
                Best = Max(Best, ++Chain);
                value *= Factor * Multiplier;
                bonuses += value;
            }
            else if (action == SlideEvent.Scrape) Chain = 0;
            Feedback?.Invoke(action, value);
        }
    }

    [Serializable]
    public sealed class SlideStats
    {
        public const string Key = "arcade.slide.solo";
        public int bestScore, bestDistance, bestChain, games, jumps, biscuits, fullRows;
        public long totalDistance;
        public bool trained;
        public void Add(SlideRun run)
        {
            if (!run.Finished || run.Recorded) return;
            run.Recorded = true;
            games++;
            jumps += run.Score.Jumps;
            biscuits += run.Score.Biscuits;
            fullRows += run.Score.FullRows;
            totalDistance += (int)run.Distance;
            bestDistance = Max(bestDistance, (int)run.Distance);
            bestScore = Max(bestScore, run.Score.Points);
            bestChain = Max(bestChain, run.Score.Best);
        }
    }

    public sealed class SlideRun
    {
        public const int Hz = 120;
        public const float StepTime = 1f / Hz;
        readonly SlideTuning tuning;
        public readonly SlideCourse Trail;
        public readonly SlideScore Score;
        public Slope Ground { get; private set; }
        public int Seed { get; private set; }
        public float X { get; private set; }
        public float Lateral { get; private set; }
        public float Speed { get; private set; }
        public float Steer { get; private set; }
        public float Slip { get; private set; }
        public float Distance => (float)distance;
        public float Height { get; private set; }
        public float Lift { get; private set; }
        public bool Airborne { get; private set; }
        public bool Suspended { get; private set; }
        public bool Ducking => duck > 0;
        public bool Icy { get; private set; }
        public SlideLoss Loss { get; private set; }
        public bool Finished => Loss != SlideLoss.None;
        public float Grip { get; private set; }
        public float Seconds { get; private set; }
        public float Impact { get; private set; }
        internal bool Recorded;
        double distance;
        float drift, driftLock, stagger, flight, landing;
        int passed;
        bool atEdge, catchCable;
        float duck, cooldown, spinLeft, spinLock;
        public int SpinSide { get; private set; }
        public bool Spinning => spinLeft > 0;
        public float SpinPhase => Spinning ? 1 - spinLeft / Max(.01f, tuning.spinTime) : 0;
        public bool Falling => Loss is SlideLoss.Ravine or SlideLoss.Cliff;

        // Both views of a shot share the same impact plane and advance with the simulation.
        public float ShotProgress(SnowSection s) => 1 - (s.Mark - Distance) /
            Max(1, tuning.Pace(s.Mark) * tuning.shotWarning);

        public void Duck()
        {
            if (Finished || Airborne || Spinning || cooldown > 0) return;
            duck = tuning.duckTime;
            cooldown = duck + .28f;
        }

        public SnowSection Next
        {
            get
            {
                var s = Trail.At(Distance);
                return Distance < s.Mark ? s : Trail.At(s.End + .01f);
            }
        }

        public SlideRun(SlideTuning settings)
        {
            tuning = settings;
            Trail = new SlideCourse(tuning);
            Score = new SlideScore(tuning);
        }

        public void Reset(int seed)
        {
            Trail.Reset(Seed = seed);
            Score.Reset();
            distance = passed = 0;
            X = Lateral = Steer = Slip = Height = Lift = Seconds = Impact = 0;
            drift = driftLock = stagger = flight = landing = 0;
            atEdge = Recorded = Airborne = Icy = Suspended = catchCable = false;
            duck = cooldown = spinLeft = spinLock = 0;
            SpinSide = 0;
            Speed = tuning.Pace(0);
            Ground = Trail.Sample(0);
            Grip = 1;
            Loss = SlideLoss.None;
        }

        public void Step(float steer)
        {
            if (Finished) return;
            const float dt = StepTime;
            Seconds += dt;
            duck = Max(0, duck - dt);
            cooldown = Max(0, cooldown - dt);
            Impact = Max(0, Impact - dt * 4);
            var section = Trail.At(Distance);
            Icy = !Airborne && section.OnIce(Distance, X);
            spinLeft = Max(0,spinLeft - dt);
            spinLock = Max(0,spinLock - dt);
            Steer = Spinning ? 0 : Clamp(steer, -1, 1);
            Grip = Suspended ? 1 : Airborne ? tuning.airGrip : Icy ? tuning.iceGrip : stagger > 0 ? .43f :
                1 - .63f * Clamp(landing / tuning.landingGripTime, 0, 1);
            stagger -= dt;
            landing -= dt;

            float target = Spinning ? -SpinSide * (3.3f - SpinPhase * 2.5f) :
                Steer * tuning.steering * Min(1, .66f + Speed / 68);
            float inertia = Clamp(Ground.Curve * Speed * Speed * tuning.curveForce, -7, 7);
            float force = Clamp((target - Lateral) * tuning.response, -52, 52);
            Lateral += (force * Grip - inertia) * dt;
            X += Lateral * dt;
            Slip = Clamp(Abs(Lateral - target) * .075f + Abs(Lateral) * .038f + Abs(inertia) * .033f, 0, 1);
            bool turbo = Score.TurboLeft > 0;
            float limit = turbo ? tuning.MaxBoostSpeed : tuning.maxSpeed;
            float pace = Min(limit, tuning.Pace(Distance) * (turbo ? tuning.boostFactor : 1) +
                (-Ground.Grade - .22f) * 17 - Slip * 1.65f);
            if (Suspended && Abs(X) > SlideCourse.Swing)
            {
                X = Sign(X) * SlideCourse.Swing;
                if (X * Lateral > 0) Lateral = 0;
            }
            Speed = Clamp(Speed + Clamp((pace - Speed) * (turbo ? 2.8f : .93f), -6, tuning.acceleration * (turbo ? 3 : 1)) * dt, 7, tuning.MaxBoostSpeed);
            distance += Speed * dt;
            Trail.Stream(Distance, Speed);
            section = Trail.At(Distance);
            Ground = section.Sample(Distance);
            Score.Tick(Distance, dt);
            Jump(section, dt);
            if (passed != section.Id && Distance >= section.Mark)
            {
                passed = section.Id;
                if (section.Style == Feature.Ramp && !Airborne) Finish(SlideLoss.Ravine);
                else if (section.Style == Feature.Branch && !Ducking) Finish(SlideLoss.Branch);
                else if (section.Shot && (Suspended ? SnowSection.Lane(X) == 0 :
                    Abs(X) <= SnowSection.ShotRadius && !Ducking && !Airborne))
                    Finish(SlideLoss.Snowball);
                else if (section.Style == Feature.Lift && (!Suspended || section.HasTree(SnowSection.Lane(X))))
                    Finish(SlideLoss.Treetop);
                else if (Height < .93f) Contact(section);
            }
            if (Finished) return;
            while (section.PassedBiscuits < section.BiscuitCount)
            {
                var treat = section.Biscuits[section.PassedBiscuits];
                if (Distance < treat.Distance) break;
                section.PassedBiscuits++;
                if (Airborne || Abs(X - treat.Offset) > tuning.pickupRadius) continue;
                section.Collected++;
                Score.Collect(section.Collected, section.Collected == section.BiscuitCount, treat.Power);
            }
            float edge = Abs(X) - Ground.Width;
            if (edge > 0 && !Airborne && section.IsCliff(Distance,X)) { Finish(SlideLoss.Cliff); return; }
            if (edge > tuning.edgeMargin) { Finish(SlideLoss.Edge); return; }
            if (edge > 0 && !atEdge)
            {
                atEdge = true;
                if (!Airborne && spinLock <= 0)
                {
                    SpinSide = Sign(X);
                    spinLeft = Max(.01f,tuning.spinTime);
                    spinLock = spinLeft + tuning.spinRecovery;
                    duck = 0;
                    Scrape(-SpinSide);
                    Lateral = -SpinSide * 3.65f;
                }
                else Scrape(-Sign(X));
            }
            if (edge < -.36f) atEdge = false;
            driftLock -= dt;
            if (!Airborne && !atEdge && !Spinning && stagger <= 0 && Abs(Lateral) > 4 && Slip > .33f)
            {
                drift += dt;
                if (drift > tuning.driftTime && driftLock <= 0 && Abs(X) < Ground.Width - 1)
                {
                    Score.Award(SlideEvent.Drift);
                    drift = 0;
                    driftLock = 1.65f;
                }
            }
            else drift = Max(0, drift - dt * 1.6f);
        }

        void Jump(SnowSection section, float dt)
        {
            if (Airborne)
            {
                flight += dt;
                if (Suspended)
                {
                    if (section.LiftGate == 3 && Distance > section.Mark + 3)
                    {
                        Suspended = false;
                        Lateral *= .28f;
                        Lift = -1;
                    }
                    else
                    {
                        float rise = 4.35f + .065f * X * X;
                        Height += (rise - Height) * (dt * 10);
                        return;
                    }
                }
                // Vertical motion relative to the downhill tangent of the landing.
                Lift -= tuning.gravity * dt;
                Height += Lift * dt;
                if (catchCable && Height >= 4)
                {
                    catchCable = false;
                    Suspended = true;
                    Lift = 0;
                    return;
                }
                if (Height > 0) return;
                if (section.IsGap(Distance)) { Finish(SlideLoss.Ravine); return; }
                Airborne = false;
                Lift = Height = 0;
                landing = tuning.landingGripTime;
                Impact = .58f;
                bool clean = Abs(Lateral) < 3.8f && Abs(X) < Ground.Width - 1;
                Score.Award(clean ? SlideEvent.Land : SlideEvent.SoftLand, flight);
                return;
            }
            Height = 0;
            if (section.Style != Feature.Ramp || passed == section.Id) return;
            float approach = Distance - section.Mark;
            if (approach < -SlideCourse.RampLength || Abs(X - section.Gate) > SlideCourse.RampRadius) return;
            float t = Clamp(1 + approach / SlideCourse.RampLength, 0, 1);
            Height = SlideCourse.Lip * t * t;
            if (approach < 0) return;
            Airborne = true;
            catchCable = section.Cable;
            duck = 0;
            Speed = Max(Speed, 12);
            flight = 0;
            Lift = tuning.jumpSpeed * (.83f + .22f * Speed / tuning.maxSpeed);
            Score.Award(SlideEvent.Jump);
        }

        void Contact(SnowSection section)
        {
            float gap = float.MaxValue;
            Block closest = default;
            for (int i = 0; i < section.Count; i++)
            {
                var block = section.Blocks[i];
                float margin = Abs(X - block.Offset) - block.Radius;
                if (margin < gap) { gap = margin; closest = block; }
            }
            if (gap < 0 && closest.Kind != Hazard.Powder)
            {
                Finish(closest.Kind switch
                {
                    Hazard.Pine => SlideLoss.Pine, Hazard.Log => SlideLoss.Log,
                    Hazard.Fence => SlideLoss.Fence, _ => SlideLoss.Stone
                });
            }
            else if (gap < tuning.graze) Scrape(X < closest.Offset ? -1 : 1);
            else if (gap < tuning.near) Score.Award(SlideEvent.Near);
        }

        void Scrape(int side)
        {
            Speed = Max(7, Speed * .73f);
            stagger = .26f;
            Lateral = Lateral * .54f + side * 2.8f;
            Impact = 1;
            Score.Award(SlideEvent.Scrape);
        }

        void Finish(SlideLoss loss)
        {
            Loss = loss;
            Score.Award(SlideEvent.Crash);
        }
    }
}
