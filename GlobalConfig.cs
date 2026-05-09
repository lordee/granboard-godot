using Godot;
using System;
using System.Collections.Generic;

public partial class GlobalConfig : Node
{
    public static GlobalConfig Instance { get; private set; }

    public string AutodartsUsername { get; set; }
    public string AutodartsPassword { get; set; }
    public string AutodartsToken { get; set; }
    public string DisplayName { get; set; } = "Player";
    public string GameType { get; set; } = "501";
    public int UdpPort { get; set; } = 1234;
    
    public bool IsHost { get; set; } = true;
    public string ServerIp { get; set; } = "127.0.0.1";
    public int ServerPort { get; set; } = 25400;
    public List<string> LocalPlayers { get; } = new List<string>();

    public Dartboard CurrentDartboard { get; set; }
    public MatchManager CurrentMatchManager { get; set; }
    public GameUI CurrentUI { get; set; }

    public override void _Ready()
    {
        Instance = this;
    }
}
