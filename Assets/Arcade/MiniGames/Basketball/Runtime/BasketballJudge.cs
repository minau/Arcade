using Arcade.Multiplayer;

namespace Arcade.Basketball
{
    public sealed class BasketballJudge : ScoreJudge
    {
        readonly BasketballConfiguration config;
        readonly BasketballRules rules;
        int previousShot = -10000;
        public override int Points => rules.Score.points;
        protected override bool Finished => rules.State == RoundState.MatchFinished;
        public BasketballJudge(BasketballConfiguration c, Challenge mode)
        {
            config = c;
            rules = new BasketballRules(c);
            rules.Start(false, mode);
        }
        protected override void Step() => rules.Tick(config.Step);
        protected override bool Apply(PlayAction action, int id, int value)
        {
            if (action == PlayAction.Launch)
            {
                if ((Tick - previousShot) * config.Step + .00001f < config.reload || rules.Shoot() == 0) return false;
                previousShot = Tick;
                return true;
            }
            return action == PlayAction.Resolve && value >= (int)Outcome.Miss && value <= (int)Outcome.Swish &&
                rules.Resolve(id, (Outcome)value);
        }
    }
}
