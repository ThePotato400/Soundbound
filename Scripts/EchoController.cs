using Godot;

public partial class EchoController : Node2D
{
    private const double EchoDuration = 1.2;
    private const double FadeDuration = 0.3;
    private const double EchoCooldown = 1.2;

    private Node2D _players;
    private PointLight2D _echoTemplate;

    private double _cooldownRemaining;

    private const float FootstepHearingRange = 200.0f;

    private const float SneakHearingRange = 80.0f;

    public override void _Ready()
    {
        _players = GetNode<Node2D>("Players");
        _echoTemplate = GetNode<PointLight2D>("Echolight");

        GetNode<AnimationPlayer>("AnimationPlayer").Stop();

        _echoTemplate.Energy = 0.0f;
    }

    public override void _Process(double delta)
    {
        _cooldownRemaining = System.Math.Max(0.0, _cooldownRemaining - delta);

        if (!Input.IsActionJustPressed("echo") || _cooldownRemaining > 0.0)
        {
            return;
        }

        string localPlayerName = Multiplayer.GetUniqueId().ToString();

        Node2D player = _players.GetNodeOrNull<Node2D>(localPlayerName);

        if (player == null)
        {
            return;
        }

        _cooldownRemaining = EchoCooldown;

        Rpc(MethodName.EmitEcho, player.GlobalPosition);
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
        string localPlayerName = Multiplayer.GetUniqueId().ToString();

        Node2D localPlayer = _players.GetNodeOrNull<Node2D>(localPlayerName);

        if (localPlayer == null)
        {
            return;
        }

        float hearingRange = isSneaking ? SneakHearingRange : FootstepHearingRange;

        float distanceSquared = localPlayer.GlobalPosition.DistanceSquaredTo(origin);

        if (distanceSquared > hearingRange * hearingRange)
        {
            return;
        }

        float pulseScale = isSneaking ? 0.25f : 0.45f;

        CreatePulse(origin, pulseScale, 0.45, 0.15);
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