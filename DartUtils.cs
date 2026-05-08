using Godot;
using System;
using System.Text.RegularExpressions;

public static class DartUtils
{
    public static (int value, int multiplier) GetPoints(GranBoardCodes code)
    {
        if (code == GranBoardCodes.DB) return (25, 2);
        if (code == GranBoardCodes.SB) return (25, 1);
        if (code == GranBoardCodes.OUT) return (0, 0);
        if (code == GranBoardCodes.BUTTON) return (0, 0);

        string s = code.ToString();
        var match = Regex.Match(s, @"([STD])(\d+)");
        if (match.Success)
        {
            char type = match.Groups[1].Value[0];
            int val = int.Parse(match.Groups[2].Value);
            int mult = type == 'T' ? 3 : (type == 'D' ? 2 : 1);
            return (val, mult);
        }
        
        // Single fallback (S20_LOWER, S20_UPPER)
        match = Regex.Match(s, @"S(\d+)");
        if (match.Success)
        {
            return (int.Parse(match.Groups[1].Value), 1);
        }

        return (0, 0);
    }
}
