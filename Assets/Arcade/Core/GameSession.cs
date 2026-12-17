using System;

namespace Arcade.Core
{
    public interface IMiniGame
    {
        void Initialize();
        void StartGame();
        void Pause();
        void Resume();
        void EndGame();
        void Cleanup();
        event Action ReturnRequested;
    }

    public enum Phase { Ready, Running, Paused, Ended, Closed }

    // One session per launch. The host owns scene loading and restores room controls on return.
    public sealed class GameSession : IDisposable
    {
        readonly IMiniGame game;
        readonly Action showRoom;
        public Phase State { get; private set; }

        public GameSession(IMiniGame game, Action showRoom)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            this.showRoom = showRoom ?? throw new ArgumentNullException(nameof(showRoom));
            game.Initialize();
            game.ReturnRequested += ReturnToRoom;
        }

        public void Start() => Move(Phase.Ready, Phase.Running, game.StartGame);
        public void Pause() => Move(Phase.Running, Phase.Paused, game.Pause);
        public void Resume() => Move(Phase.Paused, Phase.Running, game.Resume);
        public void End()
        {
            if (State == Phase.Running || State == Phase.Paused)
                Move(State, Phase.Ended, game.EndGame);
        }

        void Move(Phase from, Phase to, Action notify)
        {
            if (State != from) throw new InvalidOperationException($"Cannot enter {to} from {State}");
            State = to;
            notify();
        }

        public void ReturnToRoom()
        {
            if (State == Phase.Closed) return;
            Dispose();
            showRoom();
        }

        public void Dispose()
        {
            if (State == Phase.Closed) return;
            game.ReturnRequested -= ReturnToRoom;
            End();
            State = Phase.Closed;
            game.Cleanup();
        }
    }
}
