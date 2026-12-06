using Godot;

public partial class Movement : CharacterBody2D
{
    [Export]
    public int Speed { get; set; } = 400;

    [Export]
    public int SneakSpeed { get; set; } = 140;

    private const float FootstepDistance = 40.0f;
    private const float RemoteSmoothing = 18.0f;
    private const float SnapDistance = 120.0f;

    private float _distanceSinceFootstep;
    private bool _isSneaking;
    private bool _isLocal;
    private EchoController _echoController;
    private Sprite2D _sprite;

    public override void _Ready()
    {
        _echoController = GetNode<EchoController>("../..");
        _sprite = GetNode<Sprite2D>("Sprite2D");

        _isLocal = IsMultiplayerAuthority();

        var material = new CanvasItemMaterial();

        material.LightMode = _isLocal ? CanvasItemMaterial.LightModeEnum.Unshaded : CanvasItemMaterial.LightModeEnum.Normal;

        _sprite.Material = material;

        if (!_isLocal)
        {
            _sprite.TopLevel = true;
            _sprite.GlobalPosition = GlobalPosition;
        }
    }

    public override void _Process(double delta)
    {
        if (_isLocal)
        {
            return;
        }

        Vector2 target = GlobalPosition;

        if (_sprite.GlobalPosition.DistanceTo(target) > SnapDistance)
        {
            _sprite.GlobalPosition = target;
            return;
        }

        float weight = 1.0f - Mathf.Exp(-RemoteSmoothing * (float)delta);

        _sprite.GlobalPosition = _sprite.GlobalPosition.Lerp(target, weight);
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