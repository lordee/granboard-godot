using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Text;

public partial class UdpReceiver : Node
{
    private PacketPeerUdp _udp = new PacketPeerUdp();
    private Dictionary<string, GranBoardCodes> _codeToEnum = new Dictionary<string, GranBoardCodes>();
    private Dartboard _dartboard;

    public override void _Ready()
    {
        InitializeMapping();
        _dartboard = GetParent().GetNodeOrNull<Dartboard>("Dartboard");
        if (_dartboard == null)
        {
            _dartboard = GetNodeOrNull<Dartboard>("Dartboard");
        }

        int port = GlobalConfig.Instance?.UdpPort ?? 1234;
        Error err = _udp.Bind(port);
        if (err == Error.Ok)
        {
            GD.Print($"Listening for UDP packets on port {port}...");
        }
        else
        {
            GD.Print($"Failed to bind to port {port}. Error code: {err}");
        }
    }

    private void InitializeMapping()
    {
        var type = typeof(GranBoardCodes);
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var attribute = field.GetCustomAttribute<DescriptionAttribute>();
            if (attribute != null)
            {
                _codeToEnum[attribute.Description] = (GranBoardCodes)field.GetValue(null);
            }
        }
    }

    public override void _Process(double delta)
    {
        while (_udp.GetAvailablePacketCount() > 0)
        {
            byte[] packet = _udp.GetPacket();
            string data = Encoding.UTF8.GetString(packet);
            
            if (_codeToEnum.TryGetValue(data, out GranBoardCodes code))
            {
                GD.Print($"Received: {code}");
                _dartboard?.Highlight(code);
            }
            else
            {
                GD.Print($"Received unknown: {data}");
            }
        }
    }
}
