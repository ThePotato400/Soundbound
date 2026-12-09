using Godot;

// Moves the player and updates their name and visible color
public partial class Movement : CharacterBody2D
{
    [Export]
    public int Speed { get; set; } = 400;

    [Export]
    public int SneakSpeed { get; set; } = 140;

    [Export]
    public string PlayerName { get; set; } = "Player";

    [Export]
    public Color PlayerColor { get; set; } = Colors.White;

    private const float FootstepDistance = 40.0f;
    private const float RemoteSmoothing = 18.0f;
    private const float SnapDistance = 120.0f;

    private static ImageTexture _circleTexture;

    private float _distanceSinceFootstep;
    private bool _isSneaking;
    private bool _isLocal;
    private EchoController _echoController;
    private Sprite2D _sprite;
    private Label _nameLabel;
    private string _appliedName;
    private Color _appliedColor;

    // Finds required nodes and prepares the local or remote player display
    public override void _Ready()
    {
        _echoController = GetNode<EchoController>("../..");
        _sprite = GetNode<Sprite2D>("Sprite2D");

        _isLocal = IsMultiplayerAuthority();

        if (_isLocal)
        {
            PlayerName = MenuState.PlayerName;
            PlayerColor = MenuState.PlayerColor;
        }

        _sprite.Texture = GetCircleTexture();

        CanvasItemMaterial.LightModeEnum lightMode = _isLocal ? CanvasItemMaterial.LightModeEnum.Unshaded : CanvasItemMaterial.LightModeEnum.Normal;

        _sprite.Material = new CanvasItemMaterial { LightMode = lightMode };

        _nameLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(120, 0),
            TopLevel = true,
            Material = new CanvasItemMaterial { LightMode = lightMode }
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", 14);
        AddChild(_nameLabel);

        if (!_isLocal)
        {
            _sprite.TopLevel = true;
            _sprite.GlobalPosition = GlobalPosition;
        }

        ApplyProfile();
        UpdateLabelPosition();
    }

    // Smooths remote player movement and keeps the name above the player
    public override void _Process(double delta)
    {
        if (!_isLocal)
        {
            Vector2 target = GlobalPosition;

            if (_sprite.GlobalPosition.DistanceTo(target) > SnapDistance)
            {
                _sprite.GlobalPosition = target;
            }
            else
            {
                float weight = 1.0f - Mathf.Exp(-RemoteSmoothing * (float)delta);

                _sprite.GlobalPosition = _sprite.GlobalPosition.Lerp(target, weight);
            }
        }

        ApplyProfile();
        UpdateLabelPosition();
    }

    // Updates the name and color only when they change
    private void ApplyProfile()
    {
        if (PlayerName != _appliedName)
        {
            _appliedName = PlayerName;
            _nameLabel.Text = PlayerName;
        }

        if (PlayerColor != _appliedColor)
        {
            _appliedColor = PlayerColor;
            _sprite.Modulate = PlayerColor;
            _nameLabel.Modulate = PlayerColor;
        }
    }

    // Places the name label above the correct player position
    private void UpdateLabelPosition()
    {
        Vector2 anchor = _isLocal ? GlobalPosition : _sprite.GlobalPosition;

        _nameLabel.GlobalPosition = anchor + new Vector2(-60, -44);
    }

    // Creates and caches a soft circle texture for the player sprite
    private static ImageTexture GetCircleTexture()
    {
        if (_circleTexture != null)
        {
            return _circleTexture;
        }

        const int size = 128;
        const float center = (size - 1) / 2.0f;

        Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp(center - distance, 0.0f, 1.0f);

                image.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
        }

        _circleTexture = ImageTexture.CreateFromImage(image);
        return _circleTexture;
    }

    // Reads movement and sneak input, then sets the player velocity
    public void GetInput()
    {
        _isSneaking = Input.IsActionPressed("sneak");

        Vector2 inputDirection = Input.GetVector("left", "right", "up", "down");

        int currentSpeed = _isSneaking ? SneakSpeed : Speed;

        Velocity = inputDirection * currentSpeed;
    }

    // Moves this player's character and emits footsteps while walking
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