using Godot;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public partial class NetdartsService : Node
{
    public static NetdartsService Instance { get; private set; }

    private const string LoginEndpoint = "/login";
    private const string RegisterEndpoint = "/register";
    private const string ProfileEndpoint = "/api/profile";
    private const string GameResultEndpoint = "/api/game/result";
    private const string LobbiesEndpoint = "/api/lobbies";

    [Signal] public delegate void LoginSuccessEventHandler(string token, int userId);
    [Signal] public delegate void LoginFailedEventHandler(string error);
    [Signal] public delegate void LobbiesReceivedEventHandler(Godot.Collections.Array lobbies);
    [Signal] public delegate void LobbyCreatedEventHandler(int lobbyId);
    [Signal] public delegate void LobbyJoinReceivedEventHandler(string hostAddr);
    [Signal] public delegate void PublicIpReceivedEventHandler(string ip);
    [Signal] public delegate void PunchStartEventHandler(string peerAddr);

    private WebSocketPeer _ws = new WebSocketPeer();
    private bool _wsConnected = false;

    public override void _Ready()
    {
        Instance = this;
    }

    public override void _Process(double delta)
    {
        _ws.Poll();
        var state = _ws.GetReadyState();
        if (state == WebSocketPeer.State.Open)
        {
            while (_ws.GetAvailablePacketCount() > 0)
            {
                byte[] packet = _ws.GetPacket();
                string message = Encoding.UTF8.GetString(packet);
                HandleWsMessage(message);
            }
        }
    }

    private void HandleWsMessage(string json)
    {
        try {
            using var doc = JsonDocument.Parse(json);
            string type = doc.RootElement.GetProperty("type").GetString();
            if (type == "punch_start")
            {
                string peerAddr = doc.RootElement.GetProperty("payload").GetProperty("peer_addr").GetString();
                EmitSignal(SignalName.PunchStart, peerAddr);
            }
        } catch {}
    }

    public void ConnectWs(string token)
    {
        string baseUrl = GlobalConfig.Instance.NetdartsServerUrl.Replace("http", "ws");
        string url = $"{baseUrl.TrimEnd('/')}/api/ws?token={token}";
        _ws.ConnectToUrl(url);
    }

    public void FetchPublicIp()
    {
        var http = new HttpRequest();
        AddChild(http);
        http.RequestCompleted += (result, responseCode, headers, body) => {
            if (responseCode == 200)
            {
                string json = Encoding.UTF8.GetString(body);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("origin", out var origin)) // httpbin format
                {
                    EmitSignal(SignalName.PublicIpReceived, origin.GetString().Split(',')[0].Trim());
                }
                else if (doc.RootElement.TryGetProperty("ip", out var ip)) // ipify format
                {
                    EmitSignal(SignalName.PublicIpReceived, ip.GetString());
                }
            }
            http.QueueFree();
        };
        http.Request("https://httpbin.org/ip");
    }

    public void ListLobbies()
    {
        var http = new HttpRequest();
        AddChild(http);
        http.RequestCompleted += (result, responseCode, headers, body) => {
            if (responseCode == 200)
            {
                try {
                    string json = Encoding.UTF8.GetString(body);
                    var lobbies = (Godot.Collections.Array)Json.ParseString(json);
                    if (lobbies != null)
                    {
                        EmitSignal(SignalName.LobbiesReceived, lobbies);
                    }
                } catch (Exception e) {
                    GD.PrintErr($"NetdartsService: Failed to parse ListLobbies response: {e.Message}");
                }
            }
            http.QueueFree();
        };
        string url = GlobalConfig.Instance.NetdartsServerUrl.TrimEnd('/') + LobbiesEndpoint;
        http.Request(url);
    }

    public void CreateLobby(string token, string name, string gameType, string publicAddr, int maxPlayers)
    {
        var http = new HttpRequest();
        AddChild(http);
        http.RequestCompleted += (result, responseCode, headers, body) => {
            string json = Encoding.UTF8.GetString(body);
            if (responseCode == 200 || responseCode == 201)
            {
                try {
                    using var doc = JsonDocument.Parse(json);
                    int id = 0;
                    if (doc.RootElement.TryGetProperty("id", out var idProp)) id = idProp.GetInt32();
                    else if (doc.RootElement.TryGetProperty("ID", out var idPropUpper)) id = idPropUpper.GetInt32();
                    
                    if (id != 0)
                    {
                        EmitSignal(SignalName.LobbyCreated, id);
                    }
                    else
                    {
                        GD.PrintErr($"NetdartsService: Lobby ID not found in response: {json}");
                    }
                } catch (Exception e) {
                    GD.PrintErr($"NetdartsService: Failed to parse CreateLobby response: {e.Message}");
                }
            }
            else
            {
                GD.PrintErr($"NetdartsService: CreateLobby failed ({responseCode}): {json}");
            }
            http.QueueFree();
        };

        var data = new Dictionary<string, object>
        {
            { "name", name },
            { "game_type", gameType },
            { "host_public_addr", publicAddr },
            { "max_players", maxPlayers }
        };

        AuthenticatedRequest(http, LobbiesEndpoint, HttpClient.Method.Post, token, JsonSerializer.Serialize(data));
    }

    public void JoinLobby(string token, int lobbyId, string myAddr)
    {
        var http = new HttpRequest();
        AddChild(http);
        http.RequestCompleted += (result, responseCode, headers, body) => {
            string json = Encoding.UTF8.GetString(body);
            if (responseCode == 200)
            {
                try {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("peer_addr", out var addrProp))
                    {
                        string peerAddr = addrProp.GetString();
                        EmitSignal(SignalName.LobbyJoinReceived, peerAddr);
                    }
                    else
                    {
                        GD.PrintErr($"NetdartsService: peer_addr not found in JoinLobby response: {json}");
                    }
                } catch (Exception e) {
                    GD.PrintErr($"NetdartsService: Failed to parse JoinLobby response: {e.Message}");
                }
            }
            else
            {
                GD.PrintErr($"NetdartsService: JoinLobby failed ({responseCode}): {json}");
            }
            http.QueueFree();
        };

        var data = new Dictionary<string, string> { { "my_addr", myAddr } };
        string endpoint = $"{LobbiesEndpoint}/{lobbyId}/join";
        AuthenticatedRequest(http, endpoint, HttpClient.Method.Post, token, JsonSerializer.Serialize(data));
    }

    public void Login(string username, string password, string serverUrl)
    {
        var http = new HttpRequest();
        AddChild(http);
        
        http.RequestCompleted += (result, responseCode, headers, body) => {
            OnLoginCompleted(http, result, responseCode, headers, body);
        };

        var loginData = new Dictionary<string, string>
        {
            { "username", username },
            { "password", password }
        };

        string bodyContent = JsonSerializer.Serialize(loginData);
        string[] headers = new string[] { "Content-Type: application/json" };

        string fullUrl = serverUrl.TrimEnd('/') + LoginEndpoint;
        GD.Print($"NetdartsService: Attempting login at {fullUrl} for {username}...");
        
        Error err = http.Request(fullUrl, headers, HttpClient.Method.Post, bodyContent);
        if (err != Error.Ok)
        {
            EmitSignal(SignalName.LoginFailed, "Could not initialize request");
            http.QueueFree();
        }
    }

    private void OnLoginCompleted(HttpRequest http, long result, long responseCode, string[] headers, byte[] body)
    {
        http.QueueFree();

        if (result != (long)HttpRequest.Result.Success)
        {
            EmitSignal(SignalName.LoginFailed, "Network request failed");
            return;
        }

        string responseString = Encoding.UTF8.GetString(body);
        GD.Print($"NetdartsService: Response code {responseCode}");

        if (responseCode == 200)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseString);
                if (doc.RootElement.TryGetProperty("token", out var tokenProp))
                {
                    string token = tokenProp.GetString();
                    int userId = 0;
                    
                    if (doc.RootElement.TryGetProperty("user", out var userProp))
                    {
                        userId = userProp.GetProperty("ID").GetInt32();
                        GD.Print($"NetdartsService: User logged in: {userProp.GetProperty("username").GetString()} (ID: {userId})");
                    }

                    GD.Print("NetdartsService: Login successful!");
                    EmitSignal(SignalName.LoginSuccess, token, userId);
                }
                else
                {
                    EmitSignal(SignalName.LoginFailed, "Token not found in response");
                }
            }
            catch (Exception e)
            {
                EmitSignal(SignalName.LoginFailed, "Failed to parse login response");
                GD.PrintErr(e);
            }
        }
        else
        {
            GD.PrintErr($"NetdartsService: Login failed with response: {responseString}");
            EmitSignal(SignalName.LoginFailed, $"Auth failed ({responseCode})");
        }
    }

    // Helper for authenticated requests
    public Error AuthenticatedRequest(HttpRequest http, string endpoint, HttpClient.Method method, string token, string body = "")
    {
        var config = GlobalConfig.Instance;
        if (string.IsNullOrEmpty(token))
        {
            GD.PrintErr("NetdartsService: No token provided for authenticated request");
            return Error.Unauthorized;
        }

        string fullUrl = config.NetdartsServerUrl.TrimEnd('/') + endpoint;
        string[] headers = new string[] 
        { 
            "Content-Type: application/json",
            $"Authorization: Bearer {token}"
        };

        return http.Request(fullUrl, headers, method, body);
    }

    public void SubmitMatchResult(string token, List<int> winnerIds, List<int> loserIds, string gameType, string scoreDisplay, List<NetdartsThrow> throws)
    {
        var http = new HttpRequest();
        AddChild(http);
        
        http.RequestCompleted += (result, responseCode, headers, body) => {
            GD.Print($"NetdartsService: Result submission response code: {responseCode}");
            http.QueueFree();
        };

        var resultData = new Dictionary<string, object>
        {
            { "winner_ids", winnerIds },
            { "loser_ids", loserIds },
            { "game_type", gameType },
            { "score", scoreDisplay },
            { "throws", throws }
        };

        string bodyContent = JsonSerializer.Serialize(resultData);
        Error err = AuthenticatedRequest(http, GameResultEndpoint, HttpClient.Method.Post, token, bodyContent);
        if (err != Error.Ok)
        {
            GD.PrintErr("NetdartsService: Failed to send match result to server");
            http.QueueFree();
        }
    }
}

public class NetdartsThrow
{
    public int user_id { get; set; }
    public int value { get; set; }
    public int multiplier { get; set; }
    public int round_number { get; set; }
    public int dart_number { get; set; }
    public bool is_bust { get; set; }
}
