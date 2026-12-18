using System;

namespace Arcade.Persistence
{
    // A machine sheet only needs this common part of a game's local save.
    [Serializable]
    public class MachineRecord
    {
        public int bestScore;
    }
}
