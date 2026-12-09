using System.Collections.Generic;
using Godot;

// Controls echo pulses, attacks, rounds, matches and the end screen
public partial class EchoController : Node2D
{
    private const double EchoDuration = 1.2;
    private const double FadeDuration = 0.3;
    private const double EchoCooldown = 1.2;

    private const float FootstepHearingRange = 200.0f;
    private const float SneakHearingRange = 80.0f;

    private const float AttackRange = 70.0f;
    private const float AttackHearingRange = 300.0f;
    private const double AttackCooldown = 1.0;
    private const ulong ServerAttackCooldownMs = 800;

    private Node2D _players;
    private PointLight2D _echoTemplate;
    private Label _statusLabel;

    private double _cooldownRemaining;
    private double _attackCooldownRemaining;

    private readonly Dictionary<long, ulong> _lastAttackTime = new();

    public bool RoundOver { get; private set; } = true;

    private const int WinsNeeded = 2;
    private const double RoundEndDelay = 2.0;

    private readonly Dictionary<long, int> _wins = new();
    private bool _matchOver;

    private MapGenerator _map;

    private int _matchId;

    private CanvasLayer _endLayer;
    private Label _endLabel;
    private Label _boardLabel;
    private Button _rematchButton;

    private bool _leaving;

    // Finds game nodes and prepares multiplayer and map systems
    public override void _Ready()
    {
        _players = GetNode<Node2D>("Players");
        _echoTemplate = GetNode<PointLight2D>("Echolight");
        _statusLabel = GetNode<Label>("MultiplayerUI/ConnectionPanel/StatusLabel");

        GetNode<AnimationPlayer>("AnimationPlayer").Stop();

        _echoTemplate.Energy = 0.0f;

        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
        Multiplayer.ServerDisconnected += OnServerDisconnected;

        GetNodeOrNull<Node>("Wall")?.QueueFree();

        _map = new MapGenerator { Name = "Map" };
        AddChild(_map);

        BuildEndScreen();
    }

    // Unregisters multiplayer events before this controller closes
    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
        Multiplayer.ServerDisconnected -= OnServerDisconnected;
    }

    // Ends the match when the opponent leaves
    private void OnPeerDisconnected(long id)
    {
        if (_leaving)
        {
            return;
        }

        RoundOver = true;
        ShowEndScreen("Opponent left", false);
    }

    // Ends the match when the server connection is lost
    private void OnServerDisconnected()
    {
        if (_leaving)
        {
            return;
        }

        RoundOver = true;
        ShowEndScreen("Opponent left", false);
    }

    // Starts match countdown handling after a peer connects
    private void OnPeerConnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            StartMatchAfterDelay();
        }
    }

    // Waits briefly, then starts the first round for everyone
    private async void StartMatchAfterDelay()
    {
        await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);

        Rpc(MethodName.BeginRound, true, GD.RandRange(0, int.MaxValue));
    }

    // Handles echo and attack input while a round is active
    public override void _Process(double delta)
    {
        if (RoundOver)
        {
            return;
        }

        _cooldownRemaining = System.Math.Max(0.0, _cooldownRemaining - delta);
        _attackCooldownRemaining = System.Math.Max(0.0, _attackCooldownRemaining - delta);

        Node2D localPlayer = GetLocalPlayer();

        if (localPlayer == null)
        {
            return;
        }

        if (Input.IsActionJustPressed("attack") && _attackCooldownRemaining <= 0.0)
        {
            _attackCooldownRemaining = AttackCooldown;
            RpcId(1, MethodName.ServerAttack);
        }

        if (Input.IsActionJustPressed("echo") && _cooldownRemaining <= 0.0)
        {
            _cooldownRemaining = EchoCooldown;
            Rpc(MethodName.EmitEcho, localPlayer.GlobalPosition);
        }
    }

    // Finds this player's node when the network connection is active
    private Node2D GetLocalPlayer()
    {
        MultiplayerPeer peer = Multiplayer.MultiplayerPeer;

        if (peer == null || peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
        {
            return null;
        }

        string localPlayerName = Multiplayer.GetUniqueId().ToString();
        return _players.GetNodeOrNull<Node2D>(localPlayerName);
    }

    // Checks whether a sound pulse is close enough for the local player to hear
    private bool IsInHearingRange(Vector2 origin, float range)
    {
        Node2D localPlayer = GetLocalPlayer();

        if (localPlayer == null)
        {
            return false;
        }

        return localPlayer.GlobalPosition.DistanceSquaredTo(origin) <= range * range;
    }

    // Shows a large echo pulse at the player's position
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EmitEcho(Vector2 origin)
    {
        CreatePulse(origin, 2.0f, EchoDuration, FadeDuration);
    }

    // Sends a footstep sound to every connected player
    public void EmitFootstep(Vector2 origin, bool isSneaking)
    {
        Rpc(MethodName.ReceiveFootstep, origin, isSneaking);
    }

    // Shows a footstep pulse only if the local player is in hearing range
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveFootstep(Vector2 origin, bool isSneaking)
    {
        float range = isSneaking ? SneakHearingRange : FootstepHearingRange;

        if (!IsInHearingRange(origin, range))
        {
            return;
        }

        float pulseScale = isSneaking ? 0.25f : 0.45f;

        CreatePulse(origin, pulseScale, 0.45, 0.15);
    }

    // Handles an attack on the server and checks nearby players
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ServerAttack()
    {
        if (!Multiplayer.IsServer() || RoundOver)
        {
            return;
        }

        long attackerId = Multiplayer.GetRemoteSenderId();

        if (attackerId == 0)
        {
            attackerId = Multiplayer.GetUniqueId();
        }

        ulong now = Time.GetTicksMsec();

        if (_lastAttackTime.TryGetValue(attackerId, out ulong last) && now - last < ServerAttackCooldownMs)
        {
            return;
        }

        _lastAttackTime[attackerId] = now;

        Node2D attacker = _players.GetNodeOrNull<Node2D>(attackerId.ToString());

        if (attacker == null)
        {
            return;
        }

        Rpc(MethodName.ShowAttack, attacker.GlobalPosition);

        foreach (Node child in _players.GetChildren())
        {
            if (child is not Node2D victim || victim == attacker)
            {
                continue;
            }

            float distanceSquared = attacker.GlobalPosition.DistanceSquaredTo(victim.GlobalPosition);

            if (distanceSquared <= AttackRange * AttackRange)
            {
                Rpc(MethodName.EndRound, attackerId);
                return;
            }
        }
    }

    // Shows a strong sound pulse for a nearby attack
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAttack(Vector2 origin)
    {
        if (!IsInHearingRange(origin, AttackHearingRange))
        {
            return;
        }

        CreatePulse(origin, 0.9f, 0.6, 0.2);
    }

    // Records the round winner and decides whether the match continues
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EndRound(long winnerId)
    {
        RoundOver = true;

        _wins[winnerId] = _wins.GetValueOrDefault(winnerId) + 1;

        bool won = Multiplayer.GetUniqueId() == winnerId;

        if (_wins[winnerId] >= WinsNeeded)
        {
            _matchOver = true;

            if (Multiplayer.IsServer())
            {
                RecordMatchResult(winnerId);
                Rpc(MethodName.ReceiveLeaderboard, Leaderboard.ToJson());
            }

            string title = won ? "You won the match!" : "You lost the match.";

            _statusLabel.Text = title + " " + GetScoreText();

            ShowEndScreen(title + "\n" + GetScoreText(), true);

            return;
        }

        _statusLabel.Text = (won ? "You won the round! " : "You lost the round. ") + GetScoreText();

        if (Multiplayer.IsServer())
        {
            StartNextRoundAfterDelay();
        }
    }

    // Finds both player names and saves the match result
    private void RecordMatchResult(long winnerId)
    {
        string winnerName = "Player";
        string loserName = "Player";

        foreach (Node child in _players.GetChildren())
        {
            if (child is not Movement player)
            {
                continue;
            }

            if (child.Name.ToString() == winnerId.ToString())
            {
                winnerName = player.PlayerName;
            }
            else
            {
                loserName = player.PlayerName;
            }
        }

        if (winnerName == loserName)
        {
            if (winnerId != 1)
            {
                winnerName += " (2)";
            }
            else
            {
                loserName += " (2)";
            }
        }

        Leaderboard.RecordMatch(_matchId, winnerName, loserName);
    }

    // Formats the current round wins for local and remote players
    private string GetScoreText()
    {
        int mine = _wins.GetValueOrDefault(Multiplayer.GetUniqueId());
        int theirs = 0;

        foreach (var pair in _wins)
        {
            if (pair.Key != Multiplayer.GetUniqueId())
            {
                theirs += pair.Value;
            }
        }

        return $"({mine} - {theirs})";
    }

    // Waits after a round, then starts the next round
    private async void StartNextRoundAfterDelay()
    {
        await ToSignal(GetTree().CreateTimer(RoundEndDelay), SceneTreeTimer.SignalName.Timeout);

        Rpc(MethodName.BeginRound, false, GD.RandRange(0, int.MaxValue));
    }

    // Resets round state, regenerates the map, and runs the countdown
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BeginRound(bool newMatch, int seed)
    {
        RoundOver = true;
        _matchOver = false;
        _endLayer.Visible = false;
        _boardLabel.Text = "";

        if (newMatch)
        {
            _wins.Clear();
            _matchId = seed;
        }

        _lastAttackTime.Clear();
        _cooldownRemaining = 0.0;
        _attackCooldownRemaining = 0.0;

        _map.Generate(seed);

        Node2D localPlayer = GetLocalPlayer();

        if (localPlayer != null)
        {
            localPlayer.GlobalPosition = Spawns.ForPeer(Multiplayer.GetUniqueId());

            if (localPlayer is CharacterBody2D body)
            {
                body.Velocity = Vector2.Zero;
            }
        }

        RunCountdown();
    }

    // Counts down before each round becomes active
    private async void RunCountdown()
    {
        for (int i = 3; i > 0; i--)
        {
            _statusLabel.Text = i.ToString();

            await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
        }

        _statusLabel.Text = "Go!";
        RoundOver = false;
    }

    // Creates and animates one expanding echo or sound pulse
    private void CreatePulse(
        Vector2 origin,
        float endScale,
        double duration,
        double fadeDuration)
    {
        var pulse = (PointLight2D)_echoTemplate.Duplicate();

        pulse.TextureScale = 0.05f;
        pulse.Energy = 1.0f;

        AddChild(pulse);
        pulse.GlobalPosition = origin;

        Tween tween = pulse.CreateTween().SetParallel(true);

        tween.TweenProperty(pulse, "texture_scale", endScale, duration);

        tween.TweenProperty(pulse, "energy", 0.0f, fadeDuration).SetDelay(duration - fadeDuration);

        tween.Chain().TweenCallback(Callable.From(pulse.QueueFree));
    }

    // Builds the result window, rematch button and menu button
    private void BuildEndScreen()
    {
        _endLayer = new CanvasLayer { Layer = 10, Visible = false };

        var center = new CenterContainer();
        _endLayer.AddChild(center);

        var box = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(320, 0)
        };
        box.AddThemeConstantOverride("separation", 12);
        center.AddChild(box);

        _endLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _endLabel.AddThemeFontSizeOverride("font_size", 36);
        box.AddChild(_endLabel);

        _boardLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };
        box.AddChild(_boardLabel);

        _rematchButton = new Button { Text = "Rematch" };
        _rematchButton.Pressed += OnRematchPressed;
        box.AddChild(_rematchButton);

        var menuButton = new Button { Text = "Main menu" };
        menuButton.Pressed += LeaveToMenu;
        box.AddChild(menuButton);

        AddChild(_endLayer);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    // Shows the end screen and chooses whether rematching is allowed
    private void ShowEndScreen(string text, bool allowRematch)
    {
        _endLabel.Text = text;
        _rematchButton.Visible = allowRematch;
        _rematchButton.Disabled = false;
        _endLayer.Visible = true;

        if (allowRematch)
        {
            _rematchButton.GrabFocus();
        }
    }

    // Requests a rematch from the server and disables repeat requests
    private void OnRematchPressed()
    {
        _rematchButton.Disabled = true;
        RpcId(1, MethodName.RequestRematch);
    }

    // Lets the server start a new match after a rematch request
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestRematch()
    {
        if (!Multiplayer.IsServer() || !_matchOver)
        {
            return;
        }

        Rpc(MethodName.BeginRound, true, GD.RandRange(0, int.MaxValue));
    }

    // Leaves the match safely and opens the main menu
    private void LeaveToMenu()
    {
        if (_leaving)
        {
            return;
        }

        _leaving = true;

        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();

        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }

    // Handles the Escape key as a return to the main menu
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
        {
            LeaveToMenu();
        }
    }

    // Applies and displays the leaderboard sent by the server
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveLeaderboard(string json)
    {
        if (!Multiplayer.IsServer())
        {
            Leaderboard.SaveSnapshot(json);
        }

        _boardLabel.Text = Leaderboard.FormatTop(5);
    }
}