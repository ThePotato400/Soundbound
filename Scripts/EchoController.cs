using Godot;

public partial class EchoController : Node2D
{
    private Node2D _players;
    private PointLight2D _echoLight;
    private AnimationPlayer _animationPlayer;

    public override void _Ready()
    {
        _players = GetNode<Node2D>("Players");
        _echoLight = GetNode<PointLight2D>("Echolight");
        _animationPlayer = GetNode<AnimationPlayer>("AnimationPlayer");

        _animationPlayer.Stop();
        _echoLight.Energy = 0.0f;
    }

    public override void _Process(double delta)
    {
        if (!Input.IsActionJustPressed("echo") ||
            _animationPlayer.IsPlaying())
        {
            return;
        }

        string localPlayerName = Multiplayer.GetUniqueId().ToString();

        Node2D player = _players.GetNodeOrNull<Node2D>(localPlayerName);

        if (player == null)
        {
            return;
        }

        Rpc(MethodName.EmitEcho, player.GlobalPosition);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EmitEcho(Vector2 origin)
    {
        _echoLight.GlobalPosition = origin;

        _animationPlayer.Stop();
        _animationPlayer.Play("echo_test");
        _animationPlayer.Advance(0);
    }
}