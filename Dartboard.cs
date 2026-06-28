using Godot;
using System;
using System.Collections.Generic;

public partial class Dartboard : Node2D
{
    private Dictionary<GranBoardCodes, Polygon2D> _segments = new Dictionary<GranBoardCodes, Polygon2D>();
    private Color _highlightColor = new Color(1, 1, 0, 0.8f); // Yellow highlight

    private readonly int[] _boardOrder = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };

    // Radii in pixels
    private const float R_DB = 15f;
    private const float R_SB = 35f;
    private const float R_SINGLE_LOWER_START = 35f;
    private const float R_SINGLE_LOWER_END = 110f;
    private const float R_TRIPLE_START = 110f;
    private const float R_TRIPLE_END = 125f;
    private const float R_SINGLE_UPPER_START = 125f;
    private const float R_SINGLE_UPPER_END = 190f;
    private const float R_DOUBLE_START = 190f;
    private const float R_DOUBLE_END = 205f;

    public override void _Ready()
    {
        GlobalConfig.Instance.CurrentDartboard = this;
        CreateBackground();
        CreateBoard();
        GetViewport().SizeChanged += OnViewportSizeChanged;
        CallDeferred(nameof(OnViewportSizeChanged));
    }

    private void OnViewportSizeChanged()
    {
        Vector2 viewportSize = GetViewportRect().Size;
        Position = viewportSize / 2;
        
        // Scale to fit screen (with 10% margin)
        float boardSize = (R_DOUBLE_END + 80f) * 2f;
        float scale = (Mathf.Min(viewportSize.X, viewportSize.Y) * 0.9f) / boardSize;
        Scale = new Vector2(scale, scale);
    }

    private void CreateBackground()
    {
        // Dark background for the whole board area
        var bg = CreateCircleSegment("Background", R_DOUBLE_END + 40f, Colors.Black);
        bg.ZIndex = -1;
    }

    private void CreateBoard()
    {
        // 0. Create OUT segment
        _segments[GranBoardCodes.OUT] = CreateRingSegment("OUT", R_DOUBLE_END, R_DOUBLE_END + 40f, 0, 360, new Color(0.1f, 0.1f, 0.1f));

        // Create a Button segment (off to the side)
        var btn = CreateCircleSegment("BUTTON", 20f, Colors.DarkGray);
        btn.Position = new Vector2(R_DOUBLE_END + 60f, R_DOUBLE_END + 60f);
        _segments[GranBoardCodes.BUTTON] = btn;
        var btnLabel = new Label();
        btnLabel.Text = "BTN";
        btnLabel.Position = btn.Position - new Vector2(15, 10);
        AddChild(btnLabel);

        // 1. Create Bullseyes
        _segments[GranBoardCodes.DB] = CreateCircleSegment("DB", R_DB, Colors.Red);
        _segments[GranBoardCodes.SB] = CreateRingSegment("SB", R_DB, R_SB, 0, 360, Colors.Green);

        // 2. Create Numbered Segments
        float angleStep = 360f / 20f;
        float startAngle = -90f - (angleStep / 2f); // Start so 20 is at the top

        for (int i = 0; i < 20; i++)
        {
            int num = _boardOrder[i];
            float angle1 = startAngle + (i * angleStep);
            float angle2 = angle1 + angleStep;

            Color mainColor = (i % 2 == 0) ? Colors.Black : Colors.Beige;
            Color altColor = (i % 2 == 0) ? Colors.Red : Colors.Green;

            // Lower Single
            _segments[GetEnumByName($"S{num}_LOWER")] = CreateRingSegment($"S{num}_L", R_SINGLE_LOWER_START, R_SINGLE_LOWER_END, angle1, angle2, mainColor);
            
            // Triple
            _segments[GetEnumByName($"T{num}")] = CreateRingSegment($"T{num}", R_TRIPLE_START, R_TRIPLE_END, angle1, angle2, altColor);

            // Upper Single
            _segments[GetEnumByName($"S{num}_UPPER")] = CreateRingSegment($"S{num}_U", R_SINGLE_UPPER_START, R_SINGLE_UPPER_END, angle1, angle2, mainColor);

            // Double
            _segments[GetEnumByName($"D{num}")] = CreateRingSegment($"D{num}", R_DOUBLE_START, R_DOUBLE_END, angle1, angle2, altColor);
            
            // Add Number Label (Visual Aid)
            CreateLabel(num, angle1 + angleStep / 2f, R_DOUBLE_END + 20f);
        }
    }

    private GranBoardCodes GetEnumByName(string name)
    {
        if (Enum.TryParse(name, out GranBoardCodes code)) return code;
        GD.PrintErr($"Could not parse enum: {name}");
        return GranBoardCodes.OUT;
    }

    private Polygon2D CreateCircleSegment(string name, float radius, Color color)
    {
        var poly = new Polygon2D();
        poly.Name = name;
        int points = 32;
        Vector2[] vertices = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float angle = Mathf.DegToRad(i * 360f / points);
            vertices[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        poly.Polygon = vertices;
        poly.Color = color;
        AddChild(poly);
        return poly;
    }

    private Polygon2D CreateRingSegment(string name, float rInner, float rOuter, float angleStart, float angleEnd, Color color)
    {
        var poly = new Polygon2D();
        poly.Name = name;
        int pointsPerArc = 8;
        Vector2[] vertices = new Vector2[pointsPerArc * 2];

        for (int i = 0; i < pointsPerArc; i++)
        {
            float t = (float)i / (pointsPerArc - 1);
            float angle = Mathf.DegToRad(Mathf.Lerp(angleStart, angleEnd, t));
            vertices[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rOuter;
            vertices[pointsPerArc * 2 - 1 - i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rInner;
        }

        poly.Polygon = vertices;
        poly.Color = color;
        AddChild(poly);
        return poly;
    }

    private void CreateLabel(int num, float angleDeg, float radius)
    {
        float angle = Mathf.DegToRad(angleDeg);
        var label = new Label();
        label.Text = num.ToString();
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius - new Vector2(10, 10);
        AddChild(label);
    }

    public void Highlight(GranBoardCodes code)
    {
        if (!_segments.ContainsKey(code)) return;

        var poly = _segments[code];
        var originalColor = poly.Color;
        
        var tween = CreateTween();
        tween.TweenProperty(poly, "color", _highlightColor, 0.1f);
        tween.TweenProperty(poly, "color", originalColor, 0.5f).SetDelay(0.2f);
    }
}
