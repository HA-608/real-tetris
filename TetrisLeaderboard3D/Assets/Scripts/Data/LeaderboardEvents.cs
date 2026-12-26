using System;
using UnityEngine.Events;
using TetrisLeaderboard.Core;

namespace TetrisLeaderboard.Data
{
    [Serializable]
    public class LeaderboardUpdatedEvent : UnityEvent<LeaderboardSnapshot> { }

    [Serializable]
    public class PlayerSelectedEvent : UnityEvent<PlayerRecord> { }

    [Serializable]
    public class ViewModeChangedEvent : UnityEvent<LeaderboardViewMode> { }

    [Serializable]
    public class DataErrorEvent : UnityEvent<string> { }
}
