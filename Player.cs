using Godot;
using System;
using System.Collections.Generic;

public partial class Player : RefCounted
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Score { get; set; }
    public Dictionary<int, int> CricketHits { get; } = new Dictionary<int, int>();
    
    public Player(int id, string name)
    {
        Id = id;
        Name = name;
    }
}
