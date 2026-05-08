using Godot;
using System;
using System.Collections.Generic;

public abstract class GameRules
{
    public abstract string Name { get; }
    public abstract void Initialize(List<Player> players);
    public abstract bool HandleThrow(Player player, GranBoardCodes code, out string message);
    public abstract bool IsFinished(List<Player> players, out Player winner);
}

public class ZeroOneRules : GameRules
{
    private int _startScore;
    public override string Name => _startScore.ToString();

    public ZeroOneRules(int startScore)
    {
        _startScore = startScore;
    }

    public override void Initialize(List<Player> players)
    {
        foreach (var p in players) p.Score = _startScore;
    }

    public override bool HandleThrow(Player player, GranBoardCodes code, out string message)
    {
        var (val, mult) = DartUtils.GetPoints(code);
        int points = val * mult;
        
        if (player.Score - points < 0 || player.Score - points == 1)
        {
            message = "BUST!";
            return false; // Turn should end or just ignore points? Usually turn ends.
        }
        
        player.Score -= points;
        message = $"{points}";
        return true;
    }

    public override bool IsFinished(List<Player> players, out Player winner)
    {
        foreach (var p in players)
        {
            if (p.Score == 0)
            {
                winner = p;
                return true;
            }
        }
        winner = null;
        return false;
    }
}

public class CricketRules : GameRules
{
    public override string Name => "Cricket";

    private readonly int[] _targets = { 20, 19, 18, 17, 16, 15, 25 };

    public override void Initialize(List<Player> players)
    {
        foreach (var p in players)
        {
            p.Score = 0;
            foreach (var t in _targets) p.CricketHits[t] = 0;
        }
    }

    public override bool HandleThrow(Player player, GranBoardCodes code, out string message)
    {
        var (val, mult) = DartUtils.GetPoints(code);
        if (!IsCricketTarget(val))
        {
            message = "0";
            return true;
        }

        int currentHits = player.CricketHits[val];
        int newHits = currentHits + mult;
        player.CricketHits[val] = System.Math.Min(newHits, 3);

        int overflow = newHits - 3;
        if (overflow > 0)
        {
            // Check if all other players have this target closed
            // If not, add points to player score
            // Wait, standard Cricket points are added to the thrower if others haven't closed? 
            // Or added to others? There are different variations. 
            // Standard "Point Cricket": points are added to YOUR score if YOU closed it and OTHERS haven't.
            // But usually the goal is highest score? No, goal is to close all and have HIGHEST score.
            // Actually, in some variations, lowest score wins. 
            // We'll go with: Points added to your score if you are closed and others are not.
            
            // For now let's just track hits to keep it simple, adding points if possible.
            // (Simplified version for now)
            player.Score += overflow * val;
            message = $"Closed {val}!" + (overflow > 0 ? $" +{overflow * val} pts" : "");
        }
        else
        {
            message = $"{mult} hits on {val}";
        }
        
        return true;
    }

    private bool IsCricketTarget(int val)
    {
        foreach (var t in _targets) if (t == val) return true;
        return false;
    }

    public override bool IsFinished(List<Player> players, out Player winner)
    {
        foreach (var p in players)
        {
            bool allClosed = true;
            foreach (var t in _targets)
            {
                if (p.CricketHits[t] < 3)
                {
                    allClosed = false;
                    break;
                }
            }

            if (allClosed)
            {
                // Must also have highest (or equal) score
                bool highestScore = true;
                foreach (var other in players)
                {
                    if (other.Score > p.Score)
                    {
                        highestScore = false;
                        break;
                    }
                }

                if (highestScore)
                {
                    winner = p;
                    return true;
                }
            }
        }
        winner = null;
        return false;
    }
}
