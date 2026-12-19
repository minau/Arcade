using Arcade.Core;
using Arcade.Multiplayer;

namespace Arcade.NeonReflex
{
    public sealed class ReflexJudge : ScoreJudge
    {
        readonly ReflexRules game;

        public ReflexJudge(ReflexSettings settings, ReflexMode mode, int seed) =>
            game = new ReflexRules(settings, mode, seed);

        public override int Points => game.Score;
        public override int Balls => game.Lives;
        public override int Elapsed => game.Ticks;
        protected override bool Finished => game.Finished;
        protected override void Step() => game.Step();
        protected override bool Apply(PlayAction action, int a, int b) =>
            action == PlayAction.Tap && b == 0 && game.Press(a);
    }
}
