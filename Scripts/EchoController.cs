using Godot;

public partial class EchoController : Node2D
{
    private const double EchoDuration = 1.2;
    private const double FadeDuration = 0.3;
    private const double EchoCooldown = 1.2;

    private Node2D _players;
    private PointLight2D _echoTemplate;

    private double _cooldownRemaining;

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
        var pulse = (PointLight2D)_echoTemplate.Duplicate();

        pulse.TextureScale = 0.05f;
        pulse.Energy = 1.0f;

        AddChild(pulse);
        pulse.GlobalPosition = origin;

        Tween tween = pulse.CreateTween().SetParallel(true);

        tween.TweenProperty(pulse, "texture_scale", 2.0f, EchoDuration);

        tween.TweenProperty(pulse, "energy", 0.0f, FadeDuration).SetDelay(EchoDuration - FadeDuration);

        tween.Chain().TweenCallback(Callable.From(pulse.QueueFree));
    }
}