using Godot;
using System;
using System.Collections.Generic;

public partial class Player : RefCounted
{
    public int Id { get; set; }
    public int BackendId { get; set; }
    public string Name { get; set; }
    public int Score { get; set; }
    public Dictionary<int, int> CricketHits { get; } = new Dictionary<int, int>();
    
    public Player(int id, string name, int backendId = 0)
    {
        Id = id;
        Name = name;
        BackendId = backendId;
    }
}
