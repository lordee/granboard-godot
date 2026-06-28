using Godot;
using System;
using System.Collections.Generic;

using System.Text.Json;
using System.Linq;

public partial class GlobalConfig : Node
{
    public static GlobalConfig Instance { get; private set; }

    public string NetdartsServerUrl { get; set; } = "https://login.netdarts.io";
    public string GameType { get; set; } = "501";
    public int UdpPort { get; set; } = 1234;
    
    public bool IsHost { get; set; } = true;
    public string ServerIp { get; set; } = "127.0.0.1";
    public int ServerPort { get; set; } = 25400;

    public List<UserProfile> Profiles { get; private set; } = new List<UserProfile>();
    public List<string> SelectedProfileIds { get; } = new List<string>(); // IDs of profiles to play with (including "guest")
    public string ActiveProfileId { get; set; } // The profile of the person running this app

    public Dartboard CurrentDartboard { get; set; }
    public MatchManager CurrentMatchManager { get; set; }
    public GameUI CurrentUI { get; set; }

    private Stack<string> _navigationStack = new Stack<string>();

    private const string SavePath = "user://profiles.json";

    public void PushScene(string scenePath)
    {
        var currentScene = GetTree().CurrentScene;
        if (currentScene != null)
        {
            _navigationStack.Push(currentScene.SceneFilePath);
        }
        GetTree().ChangeSceneToFile(scenePath);
    }

    public void PopScene()
    {
        if (_navigationStack.Count > 0)
        {
            string previousScene = _navigationStack.Pop();
            GetTree().ChangeSceneToFile(previousScene);
        }
        else
        {
            // Fallback to menu if stack is empty
            GetTree().ChangeSceneToFile("res://Menu.tscn");
        }
    }

    public override void _Ready()
    {
        Instance = this;
        LoadConfig();
        
        if (Profiles.Count == 0)
        {
            var p = new UserProfile { Name = "Default Player" };
            Profiles.Add(p);
            ActiveProfileId = p.Id;
            SaveConfig();
        }

        var active = GetActiveProfile();
        if (active != null && !string.IsNullOrEmpty(active.NetdartsToken))
        {
            CallDeferred(nameof(ConnectNetdartsWs), active.NetdartsToken);
        }
    }

    private void ConnectNetdartsWs(string token)
    {
        NetdartsService.Instance.ConnectWs(token);
    }

    public UserProfile GetActiveProfile()
    {
        return Profiles.FirstOrDefault(p => p.Id == ActiveProfileId);
    }

    public void SaveProfiles() => SaveConfig();

    private void LoadProfiles() => LoadConfig();

    public void SaveConfig()
    {
        var data = new SaveData
        {
            NetdartsServerUrl = NetdartsServerUrl,
            GameType = GameType,
            UdpPort = UdpPort,
            IsHost = IsHost,
            ServerIp = ServerIp,
            ServerPort = ServerPort,
            Profiles = Profiles,
            ActiveProfileId = ActiveProfileId
        };

        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        file.StoreString(json);
    }

    private void LoadConfig()
    {
        if (!FileAccess.FileExists(SavePath)) return;
        
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        string json = file.GetAsText();
        try {
            var data = JsonSerializer.Deserialize<SaveData>(json);
            if (data != null)
            {
                NetdartsServerUrl = data.NetdartsServerUrl ?? NetdartsServerUrl;
                GameType = data.GameType ?? GameType;
                UdpPort = data.UdpPort != 0 ? data.UdpPort : UdpPort;
                IsHost = data.IsHost;
                ServerIp = data.ServerIp ?? ServerIp;
                ServerPort = data.ServerPort != 0 ? data.ServerPort : ServerPort;
                Profiles = data.Profiles ?? new List<UserProfile>();
                ActiveProfileId = data.ActiveProfileId ?? (Profiles.Count > 0 ? Profiles[0].Id : "");
            }
        } catch (Exception e) {
            GD.PrintErr($"Failed to load config: {e.Message}");
            Profiles = new List<UserProfile>();
        }
    }
}

public class SaveData
{
    public string NetdartsServerUrl { get; set; }
    public string GameType { get; set; }
    public int UdpPort { get; set; }
    public bool IsHost { get; set; }
    public string ServerIp { get; set; }
    public int ServerPort { get; set; }
    public List<UserProfile> Profiles { get; set; }
    public string ActiveProfileId { get; set; }
}
