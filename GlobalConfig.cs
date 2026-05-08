using Godot;
using System;

public partial class GlobalConfig : Node
{
    public static GlobalConfig Instance { get; private set; }

    public string AutodartsUsername { get; set; }
    public string AutodartsToken { get; set; }
    public string GameType { get; set; }
    public int UdpPort { get; set; } = 1234;

    public override void _Ready()
    {
        Instance = this;
    }
}
