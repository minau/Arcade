using Arcade.Multiplayer;

namespace Arcade.Pinball
{
    public sealed class PinballJudge : ScoreJudge
    {
        readonly PinballConfiguration config;
        readonly PinballRules rules;
        public override int Points => rules.Score.Points;
        public override int Balls => rules.Balls;
        protected override bool Finished => rules.State == BallState.Finished;

        public PinballJudge(PinballConfiguration c)
        {
            config = c;
            rules = new PinballRules(c);
        }
        protected override void Step() => rules.Tick(config.Step);

        public static bool Scoring(ContactKind kind, int id) => kind switch
        {
            ContactKind.Bumper => (uint)id < 3,
            ContactKind.Sling => (uint)id < 2,
            ContactKind.Target => (uint)id < 6,
            ContactKind.Lane => (uint)id < 5,
            _ => false
        };

        protected override bool Apply(PlayAction action, int kind, int id)
        {
            if (action == PlayAction.Launch) return rules.Launch();
            if (rules.State != BallState.Running) return false;
            if (action == PlayAction.Drain) rules.Drain(0);
            else if (action == PlayAction.Contact && Scoring((ContactKind)kind, id))
                rules.Hit((ContactKind)kind, id);
            else return false;
            return true;
        }
    }
}
