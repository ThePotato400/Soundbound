using System.Collections.Generic;
using Godot;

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

    public bool RoundOver { get; private set; }

    public override void _Ready()
    {
        _players = GetNode<Node2D>("Players");
        _echoTemplate = GetNode<PointLight2D>("Echolight");
        _statusLabel = GetNode<Label>("MultiplayerUI/ConnectionPanel/StatusLabel");

        GetNode<AnimationPlayer>("AnimationPlayer").Stop();

        _echoTemplate.Energy = 0.0f;
    }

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

    private Node2D GetLocalPlayer()
    {
        string localPlayerName = Multiplayer.GetUniqueId().ToString();
        return _players.GetNodeOrNull<Node2D>(localPlayerName);
    }

    private bool IsInHearingRange(Vector2 origin, float range)
    {
        Node2D localPlayer = GetLocalPlayer();

        if (localPlayer == null)
        {
            return false;
        }

        return localPlayer.GlobalPosition.DistanceSquaredTo(origin) <= range * range;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EmitEcho(Vector2 origin)
    {
        CreatePulse(origin, 2.0f, EchoDuration, FadeDuration);
    }

    public void EmitFootstep(Vector2 origin, bool isSneaking)
    {
        Rpc(MethodName.ReceiveFootstep, origin, isSneaking);
    }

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

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAttack(Vector2 origin)
    {
        if (!IsInHearingRange(origin, AttackHearingRange))
        {
            return;
        }

        CreatePulse(origin, 0.9f, 0.6, 0.2);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EndRound(long winnerId)
    {
        RoundOver = true;
        bool won = Multiplayer.GetUniqueId() == winnerId;
        _statusLabel.Text = won ? "You won!" : "You lost!";
    }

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
}