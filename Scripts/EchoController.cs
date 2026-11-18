using Godot;

public partial class EchoController : Node2D
{
    private Node2D _player;
    private PointLight2D _echoLight;
    private AnimationPlayer _animationPlayer;

    public override void _Ready()
    {
        _player = GetNode<Node2D>("Player");
        _echoLight = GetNode<PointLight2D>("Echolight");
        _animationPlayer = GetNode<AnimationPlayer>("AnimationPlayer");

        _animationPlayer.Stop();
        _echoLight.Energy = 0.0f;
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("echo") && !_animationPlayer.IsPlaying())
        {
            EmitEcho();
        }
    }

    private void EmitEcho()
    {
        _echoLight.GlobalPosition = _player.GlobalPosition;

        _animationPlayer.Stop();
        _animationPlayer.Play("echo_test");
        _animationPlayer.Advance(0);
    }
}