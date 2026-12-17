using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Arcade.AirHockey
{
    // Plans in a local frame with our goal at +Z. This also lets simulations play both sides.
    public sealed class AirHockeyAIController : IMalletSource
    {
        readonly AirHockeyConfiguration c;
        readonly Opponent skill;
        readonly System.Random random;
        float think, commit;
        Vector2 destination;
        public AirHockeyAIController(AirHockeyConfiguration config, Mode mode, int seed)
        {
            c = config;
            skill = c.Level(mode);
            random = new System.Random(seed);
        }

        float Noise() => (float)random.NextDouble() * 2 - 1;
        public void Reset() { think = commit = 0; }

        public Command Read(AirHockeyPhysics table, Side side, float dt)
        {
            think -= dt;
            commit -= dt;
            if (think <= 0 && commit <= 0)
            {
                think = skill.reaction * (1 + .18f * Noise());
                float sign = (int)side;
                Vector2 mallet = side == Side.Upper ? table.Upper : -table.Lower;
                destination = Plan(mallet, table.Puck * sign, table.Velocity * sign) * sign;
            }
            return new Command(destination, skill.speed);
        }

        float Reflected(float x)
        {
            float edge = c.X - c.puckRadius;
            return edge - Abs(Repeat(x + edge, 4 * edge) - 2 * edge);
        }

        Vector2 Plan(Vector2 me, Vector2 puck, Vector2 velocity)
        {
            float home = c.Z * (.66f + .105f * skill.prediction - .06f * Noise());
            float error = skill.error * Noise();
            float range = c.malletRadius + c.puckRadius;
            float eta = velocity.y > .01f ? (home - puck.y) / velocity.y : float.PositiveInfinity;
            // Guard against a fast approach. The estimate can miss a late bank.
            if (puck.y < -.12f || eta > 0 && eta < .245f && velocity.y > 5)
            {
                float prediction = Reflected(puck.x + velocity.x * Clamp(eta, 0, .78f));
                float intercept = Lerp(puck.x * .53f, prediction, skill.prediction);
                return new Vector2(Clamp(intercept, -c.Mouth, c.Mouth) + error, home);
            }

            if (puck.y > me.y + .16f)
            {
                // A disc behind the striker calls for a lateral clear or a retreat around it.
                float flank = puck.x > 0 ? -1 : 1;
                if (puck.y > c.Z - range && Abs(puck.x) > c.Mouth)
                    return new Vector2(puck.x + flank * .35f, c.Z);
                return new Vector2(puck.x + flank * range * 1.35f, puck.y + range);
            }

            if (velocity.y < -2 && puck.y < home * .65f)
                return new Vector2(error, home);

            float reach = (me - puck).magnitude;
            float lead = Min(.28f, reach / skill.speed) * skill.prediction;
            Vector2 aim = new(Reflected(puck.x + velocity.x * lead), puck.y + velocity.y * lead);
            if (aim.y < 0 && velocity.y < 0) return new Vector2(error, home);
            float targetX = Sign(Noise()) * c.Mouth * (.64f + .24f * Noise());
            if (random.NextDouble() < skill.bankChance)
                targetX = Sign(Noise()) * 2 * (c.X - c.puckRadius) - targetX;
            Vector2 shot = (new Vector2(targetX, -c.Z) - aim).normalized;
            if (reach > range * 1.9f && velocity.magnitude < 4)
                return aim - shot * range * (1.14f - skill.aggression * .42f) + Vector2.right * error;
            // Commit through the contact instead of tracking the moving puck perfectly.
            commit = Min(.23f, range / skill.speed + .06f);
            return aim + shot * range * skill.aggression + Vector2.right * error;
        }
    }
}
