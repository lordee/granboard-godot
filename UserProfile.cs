using System;
using System.Collections.Generic;
using Godot;

public class UserProfile
{
    public string Id { get; set; }
    public int BackendId { get; set; } // ID from NetDarts server
    public string Name { get; set; }
    public bool IsGuest { get; set; }

    // NetDarts Auth per profile
    public string NetdartsUsername { get; set; }
    public string NetdartsPassword { get; set; }
    public string NetdartsToken { get; set; }

    // Stats
    public int TotalGames { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Abandoned { get; set; }

    // 01 Stats: Average score per round
    public double AverageScore01 { get; set; }
    public int TotalRounds01 { get; set; }
    public long TotalPoints01 { get; set; }

    // Cricket Stats: MPR (Marks Per Round)
    public double AverageMPR { get; set; }
    public int TotalRoundsCricket { get; set; }
    public int TotalMarksCricket { get; set; }

    public List<MatchHistoryEntry> MatchHistory { get; set; } = new List<MatchHistoryEntry>();

    public UserProfile()
    {
        Id = Guid.NewGuid().ToString();
    }

    public static UserProfile CreateGuest(int guestNumber)
    {
        return new UserProfile
        {
            Id = "guest_" + Guid.NewGuid().ToString(),
            Name = "Guest " + guestNumber,
            IsGuest = true
        };
    }

    public void AddMatchResult(bool won, bool abandoned, string gameType, int rounds, long pointsOrMarks)
    {
        if (IsGuest) return;

        TotalGames++;
        
        var historyEntry = new MatchHistoryEntry
        {
            Date = DateTime.Now,
            GameType = gameType,
            Won = won,
            Abandoned = abandoned,
            Rounds = rounds,
            ScoreOrMarks = pointsOrMarks
        };
        
        if (MatchHistory == null) MatchHistory = new List<MatchHistoryEntry>();
        MatchHistory.Insert(0, historyEntry); // Newest first
        if (MatchHistory.Count > 50) MatchHistory.RemoveAt(MatchHistory.Count - 1);

        if (abandoned)
        {
            Abandoned++;
            return;
        }

        if (won) Wins++;
        else Losses++;

        if (gameType == "Cricket")
        {
            TotalRoundsCricket += rounds;
            TotalMarksCricket += (int)pointsOrMarks;
            if (TotalRoundsCricket > 0)
                AverageMPR = (double)TotalMarksCricket / TotalRoundsCricket;
        }
        else // 01
        {
            TotalRounds01 += rounds;
            TotalPoints01 += pointsOrMarks;
            if (TotalRounds01 > 0)
                AverageScore01 = (double)TotalPoints01 / TotalRounds01;
        }
    }

    public Godot.Collections.Dictionary ToGodotDictionary()
    {
        var historyArray = new Godot.Collections.Array();
        if (MatchHistory != null)
        {
            foreach (var h in MatchHistory)
            {
                historyArray.Add(new Godot.Collections.Dictionary
                {
                    ["date"] = h.Date.ToString("o"), // ISO 8601
                    ["type"] = h.GameType,
                    ["won"] = h.Won,
                    ["abandoned"] = h.Abandoned,
                    ["rounds"] = h.Rounds,
                    ["val"] = h.ScoreOrMarks
                });
            }
        }

        return new Godot.Collections.Dictionary
        {
            ["id"] = Id,
            ["name"] = Name,
            ["is_guest"] = IsGuest,
            ["netdarts_user"] = NetdartsUsername ?? "",
            ["netdarts_pass"] = NetdartsPassword ?? "",
            ["netdarts_token"] = NetdartsToken ?? "",
            ["total_games"] = TotalGames,
            ["wins"] = Wins,
            ["losses"] = Losses,
            ["abandoned"] = Abandoned,
            ["avg_score_01"] = AverageScore01,
            ["total_rounds_01"] = TotalRounds01,
            ["total_points_01"] = TotalPoints01,
            ["avg_mpr"] = AverageMPR,
            ["total_rounds_cricket"] = TotalRoundsCricket,
            ["total_marks_cricket"] = TotalMarksCricket,
            ["history"] = historyArray
        };
    }

    public static UserProfile FromGodotDictionary(Godot.Collections.Dictionary data)
    {
        var profile = new UserProfile
        {
            Id = data["id"].AsString(),
            Name = data["name"].AsString(),
            IsGuest = data["is_guest"].AsBool(),
            NetdartsUsername = data.ContainsKey("netdarts_user") ? data["netdarts_user"].AsString() : "",
            NetdartsPassword = data.ContainsKey("netdarts_pass") ? data["netdarts_pass"].AsString() : "",
            NetdartsToken = data.ContainsKey("netdarts_token") ? data["netdarts_token"].AsString() : "",
            TotalGames = data["total_games"].AsInt32(),
            Wins = data["wins"].AsInt32(),
            Losses = data["losses"].AsInt32(),
            Abandoned = data["abandoned"].AsInt32(),
            AverageScore01 = data["avg_score_01"].AsDouble(),
            TotalRounds01 = data["total_rounds_01"].AsInt32(),
            TotalPoints01 = data["total_points_01"].AsInt64(),
            AverageMPR = data["avg_mpr"].AsDouble(),
            TotalRoundsCricket = data["total_rounds_cricket"].AsInt32(),
            TotalMarksCricket = data["total_marks_cricket"].AsInt32()
        };

        if (data.ContainsKey("history"))
        {
            var historyArray = data["history"].AsGodotArray();
            profile.MatchHistory = new List<MatchHistoryEntry>();
            foreach (var hObj in historyArray)
            {
                var h = (Godot.Collections.Dictionary)hObj;
                profile.MatchHistory.Add(new MatchHistoryEntry
                {
                    Date = DateTime.Parse(h["date"].AsString()),
                    GameType = h["type"].AsString(),
                    Won = h["won"].AsBool(),
                    Abandoned = h["abandoned"].AsBool(),
                    Rounds = h["rounds"].AsInt32(),
                    ScoreOrMarks = h["val"].AsInt64()
                });
            }
        }

        return profile;
    }
}

public class MatchHistoryEntry
{
    public DateTime Date { get; set; }
    public string GameType { get; set; }
    public bool Won { get; set; }
    public bool Abandoned { get; set; }
    public int Rounds { get; set; }
    public long ScoreOrMarks { get; set; }
}
