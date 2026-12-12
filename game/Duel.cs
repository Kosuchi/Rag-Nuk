using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class Duel : Node3D
{
    private enum Phase { Select, Choosing, Reveal, Resolving, RoundOver, MatchOver }

    private sealed class Duelist
    {
        public FighterDef Def = Roster.All[0];
        public int Hp;
        public int Meter;
        public int Wins;
        public int Bonus;
        public int EquipBonus;
        public int EquipRounds;
        public string EquipName = "";
        public CardDef Chosen;
        public FighterView View;
        public readonly List<CardDef> Deck = new();
        public readonly List<CardDef> Hand = new();
        public readonly List<CardDef> Discard = new();
    }

    private const int HandSize = 5;
    private const int WinsNeeded = 2;
    private const float HpBarWidth = 280f;
    private const float MeterBarWidth = 280f;

    private readonly List<Duelist> _players = new();
    private readonly Dictionary<string, Texture2D> _portraits = new();
    private readonly Dictionary<string, Button> _tiles = new();
    private readonly List<(Node3D Node, float Phase)> _lanterns = new();
    private readonly Random _rng = new();

    private Phase _phase = Phase.Select;
    private int _round = 1;
    private int _chooser;
    private bool _vsCpu = true;
    private string[] _picks = { null, null };
    private bool _busy;

    private Camera3D _camera;
    private SubViewport _portraitView;
    private Vector3 _cameraHome;
    private readonly Vector3 _cameraLook = new(0f, 2f, 0f);

    private CanvasLayer _uiLayer;
    private Control _root;
    private Control _selectScreen;
    private Control _duelScreen;
    private Control _resultScreen;
    private Control _floatLayer;
    private HBoxContainer _rosterRow;
    private readonly List<(FighterView View, Vector3 Home)> _lineup = new();
    private Button _modeCpuButton;
    private Button _mode2pButton;
    private Button _fightButton;
    private Label _pickedLabel;
    private Label _p1NameLabel;
    private Label _p2NameLabel;
    private Label _p1DeckLabel;
    private Label _p2DeckLabel;
    private Label _p1Status;
    private Label _p2Status;
    private Label _roundLabel;
    private Label _phaseLabel;
    private Label _banner;
    private Label _verdictLabel;
    private Label _resultTitle;
    private Label _resultBody;
    private Label _resultKicker;
    private ColorRect _p1HpFill;
    private ColorRect _p2HpFill;
    private ColorRect _p1MeterFill;
    private ColorRect _p2MeterFill;
    private HBoxContainer _handRow;
    private PanelContainer _revealPanel;
    private Label _revealTitle;
    private Label _revealBody;
    private CardIcon _revealIconP1;
    private CardIcon _revealIconP2;

    // ---------------------------------------------------------------- setup

    public override async void _Ready()
    {
        BuildWorld();
        BuildUi();
        await RenderPortraits();
        BuildRosterGrid();
        ShowSelect();
    }

    private void BuildWorld()
    {
        _camera = new Camera3D
        {
            Position = new Vector3(0f, 3.0f, 9.4f),
            Fov = 42f,
            Current = true
        };
        AddChild(_camera);
        _camera.LookAt(_cameraLook);
        _cameraHome = _camera.Position;

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#07050f"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.42f, 0.45f, 0.72f),
            AmbientLightEnergy = 1.35f,
            GlowEnabled = true,
            GlowIntensity = 0.7f,
            GlowBloom = 0.2f
        };
        AddChild(new WorldEnvironment { Environment = env });

        // theater backdrop (CC0 photo, tinted for night)
        var backdrop = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(38f, 28.5f) },
            Position = new Vector3(0f, 7.4f, -12f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoTexture = GD.Load<Texture2D>("res://assets/arena/theater.jpg"),
                AlbedoColor = new Color(0.72f, 0.68f, 0.95f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            }
        };
        AddChild(backdrop);

        var floorMat = new StandardMaterial3D { AlbedoColor = new Color("#2b1c28"), Roughness = 0.9f };
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(46f, 1.2f, 30f) },
            Position = new Vector3(0f, -0.6f, 2f),
            MaterialOverride = floorMat
        });

        var platformMat = new StandardMaterial3D { AlbedoColor = new Color("#48212c"), Roughness = 0.45f, Metallic = 0.25f };
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(17f, 0.22f, 7.5f) },
            Position = new Vector3(0f, -0.11f, 0.4f),
            MaterialOverride = platformMat
        });

        AddNeon(new Vector3(0f, 0.04f, 4.15f), new Vector3(17.4f, 0.07f, 0.08f), new Color(1f, 0.72f, 0.12f));
        AddNeon(new Vector3(0f, 0.04f, -3.35f), new Vector3(17.4f, 0.07f, 0.08f), new Color(1f, 0.3f, 0.1f));

        // pillars, lanterns and their warm light
        for (var side = -1; side <= 1; side += 2)
        {
            var pillar = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.9f, 7.6f, 0.9f) },
                Position = new Vector3(side * 8.6f, 3.8f, -4.4f),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#2a1420"), Roughness = 0.85f }
            };
            AddChild(pillar);

            var lantern = new Node3D { Position = new Vector3(side * 7.2f, 6.2f, -3.2f) };
            var globe = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.42f, Height = 1.05f, RadialSegments = 20, Rings = 12 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color("#ff3b2f"),
                    EmissionEnabled = true,
                    Emission = new Color(1f, 0.16f, 0.08f),
                    EmissionEnergyMultiplier = 2.4f
                }
            };
            lantern.AddChild(globe);
            lantern.AddChild(new OmniLight3D
            {
                LightColor = new Color(1f, 0.42f, 0.22f),
                LightEnergy = 3.2f,
                OmniRange = 11f,
                ShadowEnabled = false
            });
            AddChild(lantern);
            _lanterns.Add((lantern, side > 0 ? 0.7f : 0f));
        }

        AddChild(new SpotLight3D
        {
            Position = new Vector3(0f, 11f, 4.5f),
            LightColor = new Color(1f, 0.85f, 0.66f),
            LightEnergy = 14f,
            SpotRange = 26f,
            SpotAngle = 52f,
            ShadowEnabled = false
        });

        AddChild(new OmniLight3D
        {
            Position = new Vector3(-7f, 5f, 3f),
            LightColor = new Color(0.3f, 0.55f, 1f),
            LightEnergy = 2.6f,
            OmniRange = 16f
        });

        AddChild(new OmniLight3D
        {
            Position = new Vector3(7f, 5f, 3f),
            LightColor = new Color(1f, 0.24f, 0.48f),
            LightEnergy = 2.4f,
            OmniRange = 16f
        });
    }

    private void AddNeon(Vector3 position, Vector3 size, Color color)
    {
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            Position = position,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color,
                EmissionEnabled = true,
                Emission = color,
                EmissionEnergyMultiplier = 3f,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            }
        });
    }

    // ---------------------------------------------------------------- ui

    private static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 2, int radius = 12)
    {
        var box = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(radius);
        box.ContentMarginLeft = 8f;
        box.ContentMarginRight = 8f;
        box.ContentMarginTop = 6f;
        box.ContentMarginBottom = 6f;
        return box;
    }

    private static Label MakeLabel(string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label { Text = text, HorizontalAlignment = align };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("outline_size", Math.Max(1, size / 5));
        label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.9f));
        return label;
    }

    private void BuildUi()
    {
        _uiLayer = new CanvasLayer { Name = "UI" };
        AddChild(_uiLayer);

        _root = new Control { Name = "Root" };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.MouseFilter = Control.MouseFilterEnum.Pass;
        _uiLayer.AddChild(_root);

        BuildSelectScreen();
        BuildDuelScreen();
        BuildResultScreen();

        _floatLayer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _floatLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_floatLayer);
    }

    private void BuildSelectScreen()
    {
        _selectScreen = new Control { Name = "Select" };
        _selectScreen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_selectScreen);

        var bg = new Panel();
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        bg.AddThemeStyleboxOverride("panel", Box(new Color(0.03f, 0.02f, 0.06f, 0.6f), Colors.Transparent, 0, 0));
        _selectScreen.AddChild(bg);

        // The title sits at the top edge, so the lineup has the middle of the ring.
        var kicker = MakeLabel("ONE NIGHT ONLY · BAMBOO CURTAIN THEATER", 12, new Color("#ffcc55"), HorizontalAlignment.Center);
        kicker.Position = new Vector2(0f, 8f);
        kicker.Size = new Vector2(1280f, 18f);
        _selectScreen.AddChild(kicker);

        var title = MakeLabel("FRIDAY NIGHT MMA BOUT-OUT", 30, Colors.White, HorizontalAlignment.Center);
        title.Position = new Vector2(0f, 28f);
        title.Size = new Vector2(1280f, 38f);
        _selectScreen.AddChild(title);

        var subtitle = MakeLabel("CARD DUEL RULES · EVERY MOVE IS A CARD", 12, new Color(1f, 1f, 1f, 0.7f), HorizontalAlignment.Center);
        subtitle.Position = new Vector2(0f, 68f);
        subtitle.Size = new Vector2(1280f, 18f);
        _selectScreen.AddChild(subtitle);

        var column = new VBoxContainer();
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        column.Alignment = BoxContainer.AlignmentMode.End;
        column.AddThemeConstantOverride("separation", 8);
        _selectScreen.AddChild(column);

        var modes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        modes.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        modes.AddThemeConstantOverride("separation", 10);
        _modeCpuButton = MakeModeButton("VS CPU", () => SetMode(true));
        _mode2pButton = MakeModeButton("2 PLAYERS", () => SetMode(false));
        modes.AddChild(_modeCpuButton);
        modes.AddChild(_mode2pButton);
        column.AddChild(modes);

        _rosterRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _rosterRow.AddThemeConstantOverride("separation", 6);
        column.AddChild(_rosterRow);

        _pickedLabel = MakeLabel("PICK A FIGHTER", 14, new Color("#ffcc55"), HorizontalAlignment.Center);
        _pickedLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        column.AddChild(_pickedLabel);

        _fightButton = new Button { Text = "ENTER THE ARENA", Disabled = true, CustomMinimumSize = new Vector2(260f, 48f) };
        _fightButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _fightButton.AddThemeFontSizeOverride("font_size", 18);
        _fightButton.AddThemeStyleboxOverride("normal", Box(new Color("#ffcf6a"), new Color("#ffcf6a"), 2, 4));
        _fightButton.AddThemeStyleboxOverride("hover", Box(new Color("#ffe3a0"), new Color("#ffe3a0"), 2, 4));
        _fightButton.AddThemeStyleboxOverride("pressed", Box(new Color("#e8ae4a"), new Color("#e8ae4a"), 2, 4));
        _fightButton.AddThemeStyleboxOverride("disabled", Box(new Color(0.35f, 0.32f, 0.28f), new Color(1f, 1f, 1f, 0.15f), 2, 4));
        _fightButton.AddThemeColorOverride("font_color", new Color("#1a0d05"));
        _fightButton.AddThemeColorOverride("font_hover_color", new Color("#1a0d05"));
        _fightButton.AddThemeColorOverride("font_pressed_color", new Color("#1a0d05"));
        _fightButton.AddThemeColorOverride("font_disabled_color", new Color(1f, 1f, 1f, 0.45f));
        _fightButton.Pressed += StartMatch;
        column.AddChild(_fightButton);

        var rules = MakeLabel("Each turn both fighters reveal one card. Faster cards strike first. Guards soak damage, Side Step makes the foe whiff. Best of three rounds.",
            11, new Color(1f, 1f, 1f, 0.45f), HorizontalAlignment.Center);
        rules.Position = new Vector2(0f, 88f);
        rules.Size = new Vector2(1280f, 18f);
        _selectScreen.AddChild(rules);

        SetMode(true);
    }

    private Button MakeModeButton(string text, Action onPress)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(130f, 34f) };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.AddThemeStyleboxOverride("normal", Box(new Color(1f, 1f, 1f, 0.06f), new Color(1f, 1f, 1f, 0.2f), 1, 999));
        button.AddThemeStyleboxOverride("hover", Box(new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.35f), 1, 999));
        button.AddThemeStyleboxOverride("pressed", Box(new Color("#ffcf6a"), new Color("#ffcf6a"), 1, 999));
        button.AddThemeColorOverride("font_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", new Color("#1a0d05"));
        button.Pressed += onPress;
        return button;
    }

    private void BuildDuelScreen()
    {
        _duelScreen = new Control { Name = "Duel", Visible = false };
        _duelScreen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_duelScreen);

        _p1NameLabel = MakeLabel("P1", 18, Colors.White);
        _p1NameLabel.Position = new Vector2(32f, 18f);
        _p1NameLabel.Size = new Vector2(320f, 26f);
        _duelScreen.AddChild(_p1NameLabel);

        _p2NameLabel = MakeLabel("P2", 18, Colors.White, HorizontalAlignment.Right);
        _p2NameLabel.Position = new Vector2(928f, 18f);
        _p2NameLabel.Size = new Vector2(320f, 26f);
        _duelScreen.AddChild(_p2NameLabel);

        _p1HpFill = MakeBar(new Vector2(32f, 48f), new Vector2(HpBarWidth, 20f), new Color("#ffc93c"));
        _p2HpFill = MakeBar(new Vector2(968f, 48f), new Vector2(HpBarWidth, 20f), new Color("#ffc93c"));
        _p1MeterFill = MakeBar(new Vector2(32f, 74f), new Vector2(MeterBarWidth, 7f), new Color("#7fb2ff"));
        _p2MeterFill = MakeBar(new Vector2(968f, 74f), new Vector2(MeterBarWidth, 7f), new Color("#7fb2ff"));

        _p1DeckLabel = MakeLabel("", 11, new Color(1f, 1f, 1f, 0.55f));
        _p1DeckLabel.Position = new Vector2(32f, 86f);
        _p1DeckLabel.Size = new Vector2(300f, 18f);
        _duelScreen.AddChild(_p1DeckLabel);

        _p2DeckLabel = MakeLabel("", 11, new Color(1f, 1f, 1f, 0.55f), HorizontalAlignment.Right);
        _p2DeckLabel.Position = new Vector2(948f, 86f);
        _p2DeckLabel.Size = new Vector2(300f, 18f);
        _duelScreen.AddChild(_p2DeckLabel);

        _p1Status = MakeLabel("", 11, new Color("#ffcc55"));
        _p1Status.Position = new Vector2(32f, 104f);
        _p1Status.Size = new Vector2(300f, 16f);
        _duelScreen.AddChild(_p1Status);

        _p2Status = MakeLabel("", 11, new Color("#ffcc55"), HorizontalAlignment.Right);
        _p2Status.Position = new Vector2(948f, 104f);
        _p2Status.Size = new Vector2(300f, 16f);
        _duelScreen.AddChild(_p2Status);

        _roundLabel = MakeLabel("ROUND 1", 22, new Color("#ffcc55"), HorizontalAlignment.Center);
        _roundLabel.Position = new Vector2(490f, 16f);
        _roundLabel.Size = new Vector2(300f, 30f);
        _duelScreen.AddChild(_roundLabel);

        _phaseLabel = MakeLabel("", 14, new Color(1f, 1f, 1f, 0.85f), HorizontalAlignment.Center);
        _phaseLabel.Position = new Vector2(390f, 96f);
        _phaseLabel.Size = new Vector2(500f, 24f);
        _duelScreen.AddChild(_phaseLabel);

        _handRow = new HBoxContainer { Position = new Vector2(246f, 480f) };
        _handRow.AddThemeConstantOverride("separation", 12);
        _duelScreen.AddChild(_handRow);

        _revealPanel = new PanelContainer { Position = new Vector2(290f, 132f), Visible = false };
        _revealPanel.CustomMinimumSize = new Vector2(700f, 196f);
        _revealPanel.AddThemeStyleboxOverride("panel", Box(new Color(0.04f, 0.03f, 0.08f, 0.92f), new Color("#ffcc55"), 2, 10));
        _duelScreen.AddChild(_revealPanel);

        var revealColumn = new VBoxContainer();
        revealColumn.AddThemeConstantOverride("separation", 4);
        _revealPanel.AddChild(revealColumn);

        var iconRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        iconRow.AddThemeConstantOverride("separation", 22);
        iconRow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        revealColumn.AddChild(iconRow);

        _revealIconP1 = new CardIcon
        {
            CustomMinimumSize = new Vector2(64f, 64f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        iconRow.AddChild(_revealIconP1);

        var versus = MakeLabel("VS", 16, new Color("#ffcc55"), HorizontalAlignment.Center);
        versus.VerticalAlignment = VerticalAlignment.Center;
        iconRow.AddChild(versus);

        _revealIconP2 = new CardIcon
        {
            CustomMinimumSize = new Vector2(64f, 64f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        iconRow.AddChild(_revealIconP2);

        _revealTitle = MakeLabel("REVEAL", 17, Colors.White, HorizontalAlignment.Center);
        _revealTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        revealColumn.AddChild(_revealTitle);

        _revealBody = MakeLabel("", 13, new Color(1f, 1f, 1f, 0.85f), HorizontalAlignment.Center);
        _revealBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        revealColumn.AddChild(_revealBody);

        _banner = MakeLabel("", 76, Colors.White, HorizontalAlignment.Center);
        _banner.Position = new Vector2(240f, 138f);
        _banner.Size = new Vector2(800f, 110f);
        _banner.Modulate = new Color(1f, 1f, 1f, 0f);
        _duelScreen.AddChild(_banner);

        _verdictLabel = MakeLabel("", 13, new Color(1f, 1f, 1f, 0.7f), HorizontalAlignment.Center);
        _verdictLabel.Position = new Vector2(340f, 452f);
        _verdictLabel.Size = new Vector2(600f, 30f);
        _verdictLabel.Visible = false;
        _duelScreen.AddChild(_verdictLabel);
    }

    private ColorRect MakeBar(Vector2 position, Vector2 size, Color color)
    {
        var holder = new Panel { Position = position, Size = size };
        holder.AddThemeStyleboxOverride("panel", Box(new Color(0.04f, 0.03f, 0.06f, 0.9f), new Color(1f, 1f, 1f, 0.18f), 2, 4));
        _duelScreen.AddChild(holder);

        var fill = new ColorRect
        {
            Color = color,
            Position = Vector2.Zero,
            Size = size
        };
        holder.AddChild(fill);
        return fill;
    }

    private void BuildResultScreen()
    {
        _resultScreen = new Control { Name = "Result", Visible = false };
        _resultScreen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_resultScreen);

        var bg = new Panel();
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        bg.AddThemeStyleboxOverride("panel", Box(new Color(0.02f, 0.02f, 0.05f, 0.82f), Colors.Transparent, 0, 0));
        _resultScreen.AddChild(bg);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        column.AddThemeConstantOverride("separation", 14);
        _resultScreen.AddChild(column);

        _resultKicker = MakeLabel("KNOCKOUT", 14, new Color("#ffcc55"), HorizontalAlignment.Center);
        _resultKicker.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        column.AddChild(_resultKicker);

        _resultTitle = MakeLabel("WINNER", 54, Colors.White, HorizontalAlignment.Center);
        _resultTitle.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        column.AddChild(_resultTitle);

        _resultBody = MakeLabel("", 15, new Color(1f, 1f, 1f, 0.75f), HorizontalAlignment.Center);
        _resultBody.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        column.AddChild(_resultBody);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        buttons.AddThemeConstantOverride("separation", 12);

        var rematch = new Button { Text = "REMATCH", CustomMinimumSize = new Vector2(180f, 46f) };
        rematch.AddThemeFontSizeOverride("font_size", 16);
        rematch.AddThemeStyleboxOverride("normal", Box(new Color("#ffcf6a"), new Color("#ffcf6a"), 2, 4));
        rematch.AddThemeColorOverride("font_color", new Color("#1a0d05"));
        rematch.Pressed += StartMatch;
        buttons.AddChild(rematch);

        var characters = new Button { Text = "CHARACTERS", CustomMinimumSize = new Vector2(180f, 46f) };
        characters.AddThemeFontSizeOverride("font_size", 16);
        characters.AddThemeStyleboxOverride("normal", Box(new Color(0f, 0f, 0f, 0f), new Color(1f, 1f, 1f, 0.35f), 2, 4));
        characters.AddThemeStyleboxOverride("hover", Box(new Color(1f, 1f, 1f, 0.1f), new Color(1f, 1f, 1f, 0.5f), 2, 4));
        characters.Pressed += ShowSelect;
        buttons.AddChild(characters);

        column.AddChild(buttons);
    }

    // ---------------------------------------------------------------- portraits and roster

    private async Task RenderPortraits()
    {
        _portraitView = new SubViewport
        {
            Size = new Vector2I(320, 380),
            TransparentBg = true,
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        AddChild(_portraitView);

        var camera = new Camera3D { Position = new Vector3(0f, 1.1f, 4.1f), Fov = 30f, Current = true };
        _portraitView.AddChild(camera);
        camera.LookAt(new Vector3(0f, 0.95f, 0f));

        _portraitView.AddChild(new DirectionalLight3D
        {
            Rotation = new Vector3(-0.5f, 0.6f, 0f),
            LightEnergy = 2.4f,
            LightColor = new Color(1f, 0.95f, 0.86f)
        });
        _portraitView.AddChild(new DirectionalLight3D
        {
            Rotation = new Vector3(-0.2f, -2.4f, 0f),
            LightEnergy = 1.4f,
            LightColor = new Color(1f, 0.4f, 0.65f)
        });

        var holder = new Node3D();
        _portraitView.AddChild(holder);

        foreach (var def in Roster.All)
        {
            var model = FighterView.LoadNormalized(def.ModelPath);
            model.Rotation = new Vector3(0f, -0.5f, 0f);
            holder.AddChild(model);
            FighterView.PoseIdle(model, 0.55f);

            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

            var texture = _portraitView.GetTexture();
            var image = texture?.GetImage();
            if (image != null) _portraits[def.Id] = ImageTexture.CreateFromImage(image);

            holder.RemoveChild(model);
            model.QueueFree();
        }

        _portraitView.QueueFree();
        _portraitView = null;
    }

    private void BuildRosterGrid()
    {
        _rosterRow.GetChildren().ToList().ForEach(child => child.QueueFree());
        _tiles.Clear();

        foreach (var def in Roster.All)
        {
            var button = new Button
            {
                CustomMinimumSize = new Vector2(140f, 152f),
                ClipText = true
            };
            button.AddThemeStyleboxOverride("normal", Box(new Color(0.07f, 0.05f, 0.12f, 0.95f), new Color(1f, 1f, 1f, 0.14f), 2, 10));
            button.AddThemeStyleboxOverride("hover", Box(new Color(0.11f, 0.08f, 0.18f, 0.95f), new Color(1f, 1f, 1f, 0.35f), 2, 10));
            button.AddThemeStyleboxOverride("pressed", Box(new Color(0.14f, 0.1f, 0.22f, 0.95f), def.Color, 2, 10));

            if (_portraits.TryGetValue(def.Id, out var portrait))
            {
                var art = new TextureRect
                {
                    Texture = portrait,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    Position = new Vector2(6f, 4f),
                    Size = new Vector2(128f, 100f),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                button.AddChild(art);
            }

            var name = MakeLabel(def.Name, 13, Colors.White, HorizontalAlignment.Center);
            name.Position = new Vector2(0f, 104f);
            name.Size = new Vector2(140f, 20f);
            name.MouseFilter = Control.MouseFilterEnum.Ignore;
            button.AddChild(name);

            var nick = MakeLabel(def.Nick, 9, def.Color, HorizontalAlignment.Center);
            nick.Position = new Vector2(0f, 124f);
            nick.Size = new Vector2(140f, 16f);
            nick.MouseFilter = Control.MouseFilterEnum.Ignore;
            button.AddChild(nick);

            var id = def.Id;
            button.Pressed += () => Pick(id);
            _rosterRow.AddChild(button);
            _tiles[id] = button;
        }
    }

    private void SetMode(bool vsCpu)
    {
        _vsCpu = vsCpu;
        _picks = new string[] { null, null };
        UpdateModeButtons();
        UpdatePicks();
    }

    private void UpdateModeButtons()
    {
        var on = Box(new Color("#ffcf6a"), new Color("#ffcf6a"), 1, 999);
        var off = Box(new Color(1f, 1f, 1f, 0.06f), new Color(1f, 1f, 1f, 0.2f), 1, 999);
        _modeCpuButton.AddThemeStyleboxOverride("normal", _vsCpu ? on : off);
        _mode2pButton.AddThemeStyleboxOverride("normal", _vsCpu ? off : on);
        _modeCpuButton.AddThemeColorOverride("font_color", _vsCpu ? new Color("#1a0d05") : Colors.White);
        _mode2pButton.AddThemeColorOverride("font_color", _vsCpu ? Colors.White : new Color("#1a0d05"));
    }

    private void Pick(string id)
    {
        if (_phase != Phase.Select) return;

        if (_vsCpu)
        {
            _picks[0] = id;
            var rivals = Roster.All.Where(f => f.Id != id).ToList();
            _picks[1] = rivals[_rng.Next(rivals.Count)].Id;
        }
        else if (_picks[0] == null)
        {
            _picks[0] = id;
        }
        else if (_picks[1] == null)
        {
            _picks[1] = id;
        }
        else
        {
            _picks[1] = id;
        }

        UpdatePicks();
    }

    private void UpdatePicks()
    {
        foreach (var pair in _tiles)
        {
            var def = Roster.ById(pair.Key);
            var picked = _picks.Contains(pair.Key);
            pair.Value.AddThemeStyleboxOverride("normal",
                Box(picked ? new Color(0.12f, 0.1f, 0.2f, 0.98f) : new Color(0.07f, 0.05f, 0.12f, 0.95f),
                    picked ? def.Color : new Color(1f, 1f, 1f, 0.14f), picked ? 3 : 2, 10));
        }

        if (_picks[0] == null)
        {
            _pickedLabel.Text = "PICK A FIGHTER";
        }
        else if (!_vsCpu && _picks[1] == null)
        {
            _pickedLabel.Text = "P1: " + Roster.ById(_picks[0]).Name + "  —  PICK P2";
        }
        else
        {
            _pickedLabel.Text = "P1: " + Roster.ById(_picks[0]).Name + "   VS   " + (_vsCpu ? "CPU " : "P2: ") + Roster.ById(_picks[1]).Name;
        }

        _fightButton.Disabled = _picks[0] == null || _picks[1] == null;

        // The picked fighters step forward a little.
        foreach (var (view, home) in _lineup)
        {
            var picked = _picks.Contains(view.Def.Id);
            view.Position = home + new Vector3(0f, 0f, picked ? 0.55f : 0f);
            view.Scale = Vector3.One * (picked ? 1.08f : 1f);
        }
    }

    private void ShowSelect()
    {
        _phase = Phase.Select;
        _busy = false;
        _selectScreen.Visible = true;
        _duelScreen.Visible = false;
        _resultScreen.Visible = false;
        _revealPanel.Visible = false;
        _banner.Modulate = new Color(1f, 1f, 1f, 0f);
        ClearHand();
        foreach (var player in _players) player.View?.QueueFree();
        _players.Clear();
        _picks = new string[] { null, null };

        _camera.Position = new Vector3(0f, 3.4f, 12.6f);
        _camera.LookAt(new Vector3(0f, 1.4f, -0.6f));
        ShowLineup();
        UpdatePicks();
    }

    // Every fighter stands in the ring and breathes in the idle pose while you pick.
    private void ShowLineup()
    {
        ClearLineup();
        var count = Roster.All.Count;
        var span = Mathf.Max(1, count - 1);

        for (var i = 0; i < count; i++)
        {
            var def = Roster.All[i];
            var t = i / (float)span;
            var home = new Vector3(Mathf.Lerp(-6.2f, 6.2f, t), 0f, -0.8f - i % 2 * 0.4f);
            var yaw = -Mathf.Pi * 0.5f + (0.5f - t) * 0.5f;

            var view = new FighterView { Name = "Lineup_" + def.Id };
            AddChild(view);
            view.Position = home;
            view.Setup(def, 1f, yaw);
            _lineup.Add((view, home));
        }
    }

    private void ClearLineup()
    {
        foreach (var (view, _) in _lineup)
        {
            RemoveChild(view);
            view.QueueFree();
        }

        _lineup.Clear();
    }

    // ---------------------------------------------------------------- match flow

    private void StartMatch()
    {
        if (_picks[0] == null || _picks[1] == null) return;

        ClearLineup();
        _camera.Position = _cameraHome;
        _camera.LookAt(_cameraLook);

        _selectScreen.Visible = false;
        _resultScreen.Visible = false;
        _duelScreen.Visible = true;

        foreach (var player in _players) player.View?.QueueFree();
        _players.Clear();

        var p1 = new Duelist { Def = Roster.ById(_picks[0]) };
        var p2 = new Duelist { Def = Roster.ById(_picks[1]) };

        p1.View = new FighterView { Name = "P1View" };
        AddChild(p1.View);
        p1.View.Position = new Vector3(-2.5f, 0f, 0f);
        p1.View.Setup(p1.Def, 1f);

        p2.View = new FighterView { Name = "P2View" };
        AddChild(p2.View);
        p2.View.Position = new Vector3(2.5f, 0f, 0f);
        p2.View.Setup(p2.Def, -1f);

        _players.Add(p1);
        _players.Add(p2);

        _p1NameLabel.Text = p1.Def.Name;
        _p2NameLabel.Text = (_vsCpu ? "CPU " : "P2 · ") + p2.Def.Name;
        _p1NameLabel.AddThemeColorOverride("font_color", p1.Def.Color.Lightened(0.25f));
        _p2NameLabel.AddThemeColorOverride("font_color", p2.Def.Color.Lightened(0.25f));

        _round = 1;
        StartRound();
    }

    private void StartRound()
    {
        _busy = false;

        foreach (var player in _players)
        {
            player.Hp = player.Def.Hp;
            player.Meter = 0;
            player.Chosen = null;
            player.Deck.Clear();
            player.Hand.Clear();
            player.Discard.Clear();
            player.Deck.AddRange(player.Def.BuildDeck());
            Shuffle(player.Deck);
            DrawTo(player, HandSize);
            player.View.ResetPose();
        }

        _phase = Phase.Choosing;
        _chooser = 0;
        _roundLabel.Text = "ROUND " + _round;
        _verdictLabel.Text = "";
        _revealPanel.Visible = false;
        RefreshStats();
        ShowBanner("ROUND " + _round, 1.1f, 60);
        BuildHand();
        PromptChooser();
    }

    private void PromptChooser()
    {
        if (_phase != Phase.Choosing) return;
        if (_vsCpu)
        {
            _phaseLabel.Text = "YOUR TURN — PICK A CARD  (keys 1-5)";
        }
        else
        {
            _phaseLabel.Text = _chooser == 0 ? "P1 — PICK A CARD" : "P2 — PICK A CARD";
        }
    }

    private void Shuffle(List<CardDef> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void DrawTo(Duelist duelist, int target)
    {
        while (duelist.Hand.Count < target)
        {
            if (duelist.Deck.Count == 0)
            {
                if (duelist.Discard.Count == 0) return;
                duelist.Deck.AddRange(duelist.Discard);
                duelist.Discard.Clear();
                Shuffle(duelist.Deck);
            }

            var card = duelist.Deck[0];
            duelist.Deck.RemoveAt(0);
            duelist.Hand.Add(card);
        }
    }

    private void BuildHand()
    {
        ClearHand();
        if (_phase != Phase.Choosing) return;
        if (_vsCpu && _chooser == 1) return;

        var me = _players[_chooser];
        for (var i = 0; i < me.Hand.Count; i++)
        {
            var card = me.Hand[i];
            var affordable = card.Cost <= me.Meter;
            var index = i;
            _handRow.AddChild(MakeCardFace(card, index, affordable));
        }

        RefreshStats();
    }

    private void ClearHand()
    {
        foreach (var child in _handRow.GetChildren().ToList())
        {
            _handRow.RemoveChild(child);
            child.QueueFree();
        }
    }

    private CardFace MakeCardFace(CardDef card, int index, bool affordable)
    {
        var me = _players[_chooser];
        var face = new CardFace
        {
            Card = card,
            Accent = me.Def.Color,
            Bonus = ActiveBonus(me),
            Affordable = affordable,
            CustomMinimumSize = new Vector2(158f, 202f),
            Modulate = affordable ? Colors.White : new Color(1f, 1f, 1f, 0.5f)
        };
        face.Pressed += () => OnCardPlayed(index);
        return face;
    }

    private void OnCardPlayed(int index)
    {
        if (_phase != Phase.Choosing || _busy) return;

        if (_vsCpu && _chooser != 0) return;
        var me = _players[_chooser];
        if (index < 0 || index >= me.Hand.Count) return;

        var card = me.Hand[index];
        if (card.Cost > me.Meter) return;

        PlayCard(me, card);

        if (_vsCpu)
        {
            var cpu = _players[1];
            var choice = ChooseAi(cpu, _players[0]);
            PlayCard(cpu, choice);
            _ = RunTurn();
            return;
        }

        if (_chooser == 0)
        {
            _chooser = 1;
            BuildHand();
            PromptChooser();
            return;
        }

        _ = RunTurn();
    }

    private void PlayCard(Duelist duelist, CardDef card)
    {
        duelist.Hand.Remove(card);
        duelist.Discard.Add(card);
        duelist.Meter = Math.Max(0, duelist.Meter - card.Cost);
        duelist.Chosen = card;
    }

    private CardDef ChooseAi(Duelist me, Duelist foe)
    {
        var playable = me.Hand.Where(c => c.Cost <= me.Meter).ToList();
        if (playable.Count == 0) return me.Hand[0];

        var attacks = playable.Where(c => c.Kind == CardKind.Attack && !c.IsSpecial).ToList();
        var specials = playable.Where(c => c.IsSpecial).ToList();
        var guards = playable.Where(c => c.Kind == CardKind.Guard).ToList();
        var dodges = playable.Where(c => c.Kind == CardKind.Dodge).ToList();
        var heals = playable.Where(c => c.Kind == CardKind.Heal).ToList();
        var boosts = playable.Where(c => c.Kind == CardKind.Buff || c.Kind == CardKind.Equip).ToList();

        var low = me.Hp < me.Def.Hp * 0.35f;
        var threatened = foe.Meter >= 25;
        var roll = _rng.NextDouble();

        if (heals.Count > 0 && low && roll < 0.55) return PickRandom(heals);
        if (boosts.Count > 0 && roll < 0.18) return PickRandom(boosts);
        if (guards.Count > 0 && (low || threatened) && roll < 0.6) return PickRandom(guards);
        if (specials.Count > 0 && roll < 0.5) return PickRandom(specials);
        if (attacks.Count > 0 && roll < 0.88) return PickRandom(attacks);
        if (dodges.Count > 0) return PickRandom(dodges);
        return PickRandom(playable);
    }

    private CardDef PickRandom(List<CardDef> cards)
    {
        return cards[_rng.Next(cards.Count)];
    }

    // ---------------------------------------------------------------- turn resolution

    private async Task RunTurn()
    {
        _phase = Phase.Reveal;
        _busy = true;
        HideBanner();
        ClearHand();
        RefreshStats();

        var p1 = _players[0];
        var p2 = _players[1];
        _revealPanel.Visible = true;
        SetRevealIcon(_revealIconP1, p1);
        SetRevealIcon(_revealIconP2, p2);
        _revealTitle.Text = p1.Def.Name + "  ·  " + p1.Chosen.Name.ToUpper() + "   VS   " + p2.Chosen.Name.ToUpper() + "  ·  " + p2.Def.Name;
        _revealBody.Text = p1.Chosen.StatLine(ActiveBonus(p1)) + "     |     " + p2.Chosen.StatLine(ActiveBonus(p2));
        _phaseLabel.Text = "REVEAL";

        _verdictLabel.Text = "";
        await Delay(0.85f);

        _phase = Phase.Resolving;
        var result = DuelRules.Resolve(p1.Chosen, p2.Chosen, p1.Hp, p2.Hp, ActiveBonus(p1), ActiveBonus(p2));

        p1.Hp = Math.Min(p1.Def.Hp, p1.Hp + result.HealP1);
        p2.Hp = Math.Min(p2.Def.Hp, p2.Hp + result.HealP2);
        if (result.HealP1 > 0) FloatText(p1.View.ChestWorld(), "+" + result.HealP1, new Color("#8fffb0"));
        if (result.HealP2 > 0) FloatText(p2.View.ChestWorld(), "+" + result.HealP2, new Color("#8fffb0"));

        if (result.BuffP1 > 0)
        {
            p1.Bonus += result.BuffP1;
            FloatText(p1.View.ChestWorld(), "+" + result.BuffP1 + " DMG", new Color("#ffcc55"));
        }
        if (result.BuffP2 > 0)
        {
            p2.Bonus += result.BuffP2;
            FloatText(p2.View.ChestWorld(), "+" + result.BuffP2 + " DMG", new Color("#ffcc55"));
        }
        if (result.EquipP1 > 0)
        {
            p1.EquipBonus = result.EquipP1;
            p1.EquipRounds = result.EquipRoundsP1;
            p1.EquipName = p1.Chosen.Name.ToUpper();
            FloatText(p1.View.ChestWorld(), p1.EquipName + " +" + result.EquipP1, new Color("#c9a6ff"));
        }
        if (result.EquipP2 > 0)
        {
            p2.EquipBonus = result.EquipP2;
            p2.EquipRounds = result.EquipRoundsP2;
            p2.EquipName = p2.Chosen.Name.ToUpper();
            FloatText(p2.View.ChestWorld(), p2.EquipName + " +" + result.EquipP2, new Color("#c9a6ff"));
        }

        AnimateCards(p1, p1.Chosen, 1f);
        AnimateCards(p2, p2.Chosen, -1f);

        p1.Hp = Math.Max(0, p1.Hp - result.DmgToP1);
        p2.Hp = Math.Max(0, p2.Hp - result.DmgToP2);

        if (result.DmgToP1 > 0)
        {
            p1.View.Hit();
            FloatText(p1.View.ChestWorld(), "-" + result.DmgToP1, new Color("#ff6b6b"));
            Shake(0.18f);
        }
        if (result.DmgToP2 > 0)
        {
            p2.View.Hit();
            FloatText(p2.View.ChestWorld(), "-" + result.DmgToP2, new Color("#ff6b6b"));
            Shake(0.18f);
        }

        p1.Meter = Math.Min(100, p1.Meter + result.MeterP1);
        p2.Meter = Math.Min(100, p2.Meter + result.MeterP2);

        _verdictLabel.Text = result.Verdict;
        _revealBody.Text = result.Verdict;
        RefreshStats();

        await Delay(1.35f);
        _revealPanel.Visible = false;

        if (p1.Hp <= 0 && p2.Hp <= 0)
        {
            await EndRound(-1);
            return;
        }

        if (p1.Hp <= 0 || p2.Hp <= 0)
        {
            await EndRound(p1.Hp <= 0 ? 1 : 0);
            return;
        }

        NextTurn();
    }

    private static void SetRevealIcon(CardIcon icon, Duelist duelist)
    {
        icon.Kind = CardIcons.For(duelist.Chosen);
        icon.Art = CardArt.Icon(duelist.Chosen);
        icon.Accent = duelist.Def.Color.Lightened(0.35f);
        icon.QueueRedraw();
    }

    private void AnimateCards(Duelist duelist, CardDef card, float direction)
    {
        switch (card.Kind)
        {
            case CardKind.Attack:
                duelist.View.Attack((int)Mathf.Sign(direction), card.Key == "kick" ? "Kick" : "Punch");
                break;
            case CardKind.Guard:
                duelist.View.GuardPose();
                break;
            case CardKind.Dodge:
                duelist.View.DodgePose();
                break;
            case CardKind.Heal:
            case CardKind.Buff:
            case CardKind.Equip:
                duelist.View.GuardPose();
                break;
        }
    }

    private static int ActiveBonus(Duelist duelist)
    {
        return duelist.Bonus + (duelist.EquipRounds > 0 ? duelist.EquipBonus : 0);
    }

    private static string StatusText(Duelist duelist)
    {
        var parts = new List<string>();
        if (duelist.Bonus > 0) parts.Add("PUNCH +" + duelist.Bonus);
        if (duelist.EquipRounds > 0)
        {
            var rounds = duelist.EquipRounds == 1 ? " ROUND" : " ROUNDS";
            parts.Add(duelist.EquipName + " +" + duelist.EquipBonus + " (" + duelist.EquipRounds + rounds + ")");
        }
        return string.Join("  ·  ", parts);
    }

    private void NextTurn()
    {
        _phase = Phase.Choosing;
        _busy = false;
        _chooser = 0;
        foreach (var player in _players) player.Chosen = null;
        foreach (var player in _players) DrawTo(player, HandSize);
        BuildHand();
        PromptChooser();
        RefreshStats();
    }

    private async Task EndRound(int winnerIndex)
    {
        _phase = Phase.RoundOver;

        foreach (var player in _players)
        {
            if (player.EquipRounds > 0) player.EquipRounds--;
        }

        if (winnerIndex < 0)
        {
            _players[0].View.Ko();
            _players[1].View.Ko();
            ShowBanner("DOUBLE K.O.", 1.8f, 72);
            _phaseLabel.Text = "BOTH DOWN — NO POINT";
            RefreshStats();

            await Delay(1.9f);
            _round += 1;
            StartRound();
            return;
        }

        var winner = _players[winnerIndex];
        var loser = _players[1 - winnerIndex];

        loser.View.Ko();
        winner.Wins += 1;
        ShowBanner("K.O.", 1.8f, 96);
        _phaseLabel.Text = winner.Def.Name + " TAKES THE ROUND";
        RefreshStats();

        await Delay(1.9f);

        if (winner.Wins >= WinsNeeded)
        {
            EndMatch(winnerIndex);
            return;
        }

        _round += 1;
        StartRound();
    }

    private void EndMatch(int winnerIndex)
    {
        _phase = Phase.MatchOver;
        var winner = _players[winnerIndex];
        var loser = _players[1 - winnerIndex];

        _duelScreen.Visible = false;
        _resultScreen.Visible = true;

        _resultKicker.Text = loser.Hp <= 0 ? "KNOCKOUT" : "ON POINTS";
        _resultTitle.Text = winner.Def.Name + " WINS";
        _resultTitle.AddThemeColorOverride("font_color", winner.Def.Color.Lightened(0.3f));
        _resultBody.Text = $"rounds {winner.Wins}–{loser.Wins} · {winner.Def.Nick}";
    }

    // ---------------------------------------------------------------- feedback

    private void RefreshStats()
    {
        if (_players.Count < 2) return;
        var p1 = _players[0];
        var p2 = _players[1];

        SetBar(_p1HpFill, p1.Hp / (float)p1.Def.Hp, HpBarWidth);
        SetBar(_p2HpFill, p2.Hp / (float)p2.Def.Hp, HpBarWidth);
        SetBar(_p1MeterFill, p1.Meter / 100f, MeterBarWidth);
        SetBar(_p2MeterFill, p2.Meter / 100f, MeterBarWidth);

        _p1HpFill.Color = p1.Hp / (float)p1.Def.Hp < 0.3f ? new Color("#ff5252") : new Color("#ffc93c");
        _p2HpFill.Color = p2.Hp / (float)p2.Def.Hp < 0.3f ? new Color("#ff5252") : new Color("#ffc93c");
        _p1MeterFill.Color = p1.Meter >= 100 ? new Color("#ffb703") : new Color("#7fb2ff");
        _p2MeterFill.Color = p2.Meter >= 100 ? new Color("#ffb703") : new Color("#7fb2ff");

        _p1NameLabel.Text = $"{(_vsCpu ? "" : "P1 · ")}{p1.Def.Name}  {p1.Hp}/{p1.Def.Hp}";
        _p2NameLabel.Text = $"{p2.Hp}/{p2.Def.Hp}  {(_vsCpu ? "CPU " : "P2 · ")}{p2.Def.Name}";

        _p1DeckLabel.Text = $"DECK {p1.Deck.Count}  ·  HAND {p1.Hand.Count}  ·  METER {p1.Meter}";
        _p2DeckLabel.Text = $"METER {p2.Meter}  ·  HAND {p2.Hand.Count}  ·  DECK {p2.Deck.Count}";
        _p1Status.Text = StatusText(p1);
        _p2Status.Text = StatusText(p2);
    }

    private static void SetBar(ColorRect fill, float ratio, float width)
    {
        ratio = Mathf.Clamp(ratio, 0f, 1f);
        fill.Size = new Vector2(width * ratio, fill.Size.Y);
    }

    private Tween _bannerTween;

    private void ShowBanner(string text, float holdSeconds, int size)
    {
        _bannerTween?.Kill();
        _banner.Text = text;
        _banner.AddThemeFontSizeOverride("font_size", size);
        _banner.Modulate = new Color(1f, 1f, 1f, 1f);
        _bannerTween = CreateTween();
        _bannerTween.TweenInterval(holdSeconds);
        _bannerTween.TweenProperty(_banner, "modulate:a", 0f, 0.25f);
    }

    private void HideBanner()
    {
        _bannerTween?.Kill();
        _banner.Modulate = new Color(1f, 1f, 1f, 0f);
    }

    private void FloatText(Vector3 world, string text, Color color)
    {
        var label = MakeLabel(text, 44, color, HorizontalAlignment.Center);
        label.Size = new Vector2(220f, 60f);
        var screen = _camera.UnprojectPosition(world);
        label.Position = screen - new Vector2(110f, 30f);
        _floatLayer.AddChild(label);

        var tween = CreateTween();
        tween.SetParallel();
        tween.TweenProperty(label, "position:y", label.Position.Y - 90f, 0.8f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(label, "modulate:a", 0f, 0.8f).SetDelay(0.25f);
        tween.Finished += () => label.QueueFree();
    }

    private void Shake(float strength)
    {
        var tween = CreateTween();
        for (var i = 0; i < 4; i++)
        {
            var offset = new Vector3(
                (float)(_rng.NextDouble() - 0.5) * strength,
                (float)(_rng.NextDouble() - 0.5) * strength,
                0f);
            tween.TweenProperty(_camera, "position", _cameraHome + offset, 0.045f);
        }
        tween.TweenProperty(_camera, "position", _cameraHome, 0.08f);
    }

    private SignalAwaiter Delay(float seconds)
    {
        return ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    public override void _Process(double delta)
    {
        var t = (float)Time.GetTicksMsec() / 1000f;
        foreach (var lantern in _lanterns)
        {
            lantern.Node.Rotation = new Vector3(
                Mathf.Sin(t * 0.7f + lantern.Phase) * 0.05f,
                0f,
                Mathf.Sin(t * 0.9f + lantern.Phase) * 0.09f);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (NeedNumber(@event, out var index))
        {
            if (_phase == Phase.Choosing) OnCardPlayed(index);
        }
    }

    private static bool NeedNumber(InputEvent @event, out int index)
    {
        index = -1;
        if (@event is not InputEventKey key || !key.Pressed || key.Echo) return false;

        var code = (int)key.Keycode;
        var number = -1;
        if (code >= (int)Key.Key1 && code <= (int)Key.Key5) number = code - (int)Key.Key1;
        else if (code >= (int)Key.Kp1 && code <= (int)Key.Kp5) number = code - (int)Key.Kp1;
        if (number < 0) return false;

        index = number;
        return true;
    }
}
