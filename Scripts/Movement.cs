using Godot;

public partial class Movement : CharacterBody2D
{
    [Export]
    public int Speed { get; set; } = 400;

    [Export]
    public int SneakSpeed { get; set; } = 140;

    private const float FootstepDistance = 40.0f;

    private float _distanceSinceFootstep;
    private bool _isSneaking;
    private EchoController _echoController;

    public override void _Ready()
    {
        _echoController = GetNode<EchoController>("../..");

        Sprite2D sprite = GetNode<Sprite2D>("Sprite2D");

        var material = new CanvasItemMaterial();

        material.LightMode = IsMultiplayerAuthority() ? CanvasItemMaterial.LightModeEnum.Unshaded : CanvasItemMaterial.LightModeEnum.Normal;

        sprite.Material = material;
    }

    public void GetInput()
    {
        _isSneaking = Input.IsActionPressed("sneak");

        Vector2 inputDirection = Input.GetVector("left", "right", "up", "down");

        int currentSpeed = _isSneaking ? SneakSpeed : Speed;

        Velocity = inputDirection * currentSpeed;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsMultiplayerAuthority())
        {
            return;
        }

        if (_echoController.RoundOver)
        {
            Velocity = Vector2.Zero;
            return;
        }

        GetInput();
        MoveAndSlide();

        float distanceMoved = GetPositionDelta().Length();

        _distanceSinceFootstep += distanceMoved;

        if (_distanceSinceFootstep >= FootstepDistance)
        {
            _distanceSinceFootstep %= FootstepDistance;

            _echoController.EmitFootstep(GlobalPosition, _isSneaking);
        }
    }
}