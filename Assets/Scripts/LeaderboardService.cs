using System;
using System.Collections.Generic;
using System.Linq;

namespace RelicStack
{
    [Serializable]
    public sealed class ScoreRecord
    {
        public string Board;
        public int Score;
        public string RunnerId;
        public string DateKey;
    }

    public static class Boards
    {
        public const string AllTimeScore = "alltime_score";
        public const string AllTimeDistance = "alltime_distance";

        public static string Daily(string dateKey) => "daily_" + dateKey;
    }

    public interface ILeaderboardService
    {
        void Submit(string board, int score, string runnerId, DateTime utcNow);
        List<ScoreRecord> GetTop(string board, int count);
    }

    /// Offline leaderboard stored in the player profile. Used for the MVP.
    public sealed class LocalLeaderboard : ILeaderboardService
    {
        private readonly PlayerProfile _profile;

        public LocalLeaderboard(PlayerProfile profile)
        {
            _profile = profile;
        }

        public void Submit(string board, int score, string runnerId, DateTime utcNow)
        {
            List<ScoreRecord> scores = _profile.Scores;
            scores.Add(new ScoreRecord
            {
                Board = board,
                Score = score,
                RunnerId = runnerId,
                DateKey = DailySystem.DateKeyUtc(utcNow),
            });

            // Drop daily boards that are older than the keep window.
            string cutoff = DailySystem.DateKeyUtc(utcNow.AddDays(-GameConfig.DailyBoardKeepDays));
            scores.RemoveAll(r => r.Board.StartsWith("daily_") && string.CompareOrdinal(r.DateKey, cutoff) < 0);

            // Keep only the top N entries for this board.
            List<ScoreRecord> overflow = scores
                .Where(r => r.Board == board)
                .OrderByDescending(r => r.Score)
                .Skip(GameConfig.MaxScoresPerBoard)
                .ToList();
            foreach (ScoreRecord r in overflow) scores.Remove(r);
        }

        public List<ScoreRecord> GetTop(string board, int count)
        {
            return _profile.Scores
                .Where(r => r.Board == board)
                .OrderByDescending(r => r.Score)
                .Take(count)
                .ToList();
        }
    }

    /// Placeholder for global and friends boards. Plug in Unity Gaming Services Leaderboards (global)
    /// and Game Center / Google Play Games (friends) when you get there.
    public sealed class RemoteLeaderboard : ILeaderboardService
    {
        public void Submit(string board, int score, string runnerId, DateTime utcNow)
        {
            // TODO: send the score to the online service.
        }

        public List<ScoreRecord> GetTop(string board, int count)
        {
            // TODO: fetch the top entries from the online service.
            return new List<ScoreRecord>();
        }
    }
}
