using Godot;

// The player's car, seen from above (top-down view). The front of the car points up.
// It reads the movement keys, glides toward the wanted speed so steering feels
// immediate but never jumps, leans slightly into turns (visual only) and stays
// inside MovementBounds. The node's origin is the center of the car.
// The drawing is done by CarPainter.
public partial class Player : Node2D
{
	// Size of the car's bounding box (pixels), including wheels and mirrors, at normal scale
	public static readonly Vector2 Size = CarPainter.Size;

	// How small the car gets while the shrink ability is active (fraction of normal size)
	private const float ShrinkScale = 0.6f;

	private static readonly CarColors Colors = new CarColors(
		new Color(0.2f, 0.85f, 0.35f), new Color(0.32f, 0.92f, 0.45f), new Color(0.14f, 0.68f, 0.28f), new Color(0.12f, 0.16f, 0.21f));

	// Movement speed of the car (pixels per second)
	[Export] public float Speed { get; set; } = 420.0f;

	// How fast the car reaches the speed the keys ask for (per second). Higher = snappier steering.
	[Export] public float SteeringResponse { get; set; } = 14.0f;

	// How far the sprite leans into a turn (radians). Visual only:
	// the collision box stays axis-aligned.
	private const float MaxTilt = 0.055f;

	// How transparent the car is while the ghost ability is active
	private const float GhostAlpha = 0.4f;

	// Tint of the car while a shield is held: a pale golden sheen
	private static readonly Color ShieldTint = new Color(1.0f, 0.96f, 0.72f);

	// Current velocity (pixels per second) and the lean angle it produces
	private Vector2 _velocity;
	private float _tilt;

	// Area the whole car has to stay inside, in the parent's coordinates.
	// It is set by the scene that owns the player (see Main.cs).
	// While it has no area, the car can move freely.
	public Rect2 MovementBounds { get; set; }

	// Current size of the car's bounding box: shrinks while the shrink ability is active.
	// Collision checks must use this, not the static Size.
	public Vector2 CurrentSize => Size * Scale;

	// True while the ghost ability is active: the car is drawn semi-transparent
	// and traffic no longer counts as a crash (see Main.cs).
	private bool _isGhost;
	public bool IsGhost => _isGhost;

	// True while the shrink ability is active: the car and its collision box are smaller
	private bool _isShrunk;
	public bool IsShrunk => _isShrunk;

	// True while a shield is held: the next crash is absorbed instead of ending the game
	private bool _isShielded;
	public bool IsShielded => _isShielded;

	// Ghost and shield both tint the car, so they are combined into one Modulate
	private void ApplyTint()
	{
		Color tint = _isShielded ? ShieldTint : Godot.Colors.White;
		Modulate = new Color(tint.R, tint.G, tint.B, _isGhost ? GhostAlpha : 1.0f);
	}

	// Turns the ghost ability on or off. The car fades in and out; Main owns the timer.
	public void SetGhost(bool active)
	{
		if (active == _isGhost)
		{
			return;
		}

		_isGhost = active;
		ApplyTint();
	}

	// Turns the shrink ability on or off: the car and its collision box scale together
	public void SetShrunk(bool active)
	{
		if (active == _isShrunk)
		{
			return;
		}

		_isShrunk = active;
		Scale = active ? Vector2.One * ShrinkScale : Vector2.One;
	}

	// Arms or disarms the shield. Main calls this when a shield is picked up and
	// again when the shield has absorbed a crash.
	public void SetShield(bool active)
	{
		if (active == _isShielded)
		{
			return;
		}

		_isShielded = active;
		ApplyTint();
	}

	public override void _Process(double delta)
	{
		float step = (float)delta;

		// move_left, move_right, move_up and move_down are this game's own input actions.
		// They are defined in Project Settings > Input Map and bound to the arrow keys.
		// GetVector returns the pressed direction: X is -1 for left and +1 for right,
		// Y is -1 for up (forward) and +1 for down (backward).
		// Its length is never more than 1, so moving diagonally is not faster.
		Vector2 target = Input.GetVector("move_left", "move_right", "move_up", "move_down") * Speed;

		// Slide the real velocity toward the wanted one: the car answers the keys at
		// once, but no longer teleports between full speed and a full stop in a frame.
		// Exponential approach: responsive (time constant 1/SteeringResponse),
		// never jumps between full speed and a full stop, and never overshoots.
		_velocity = _velocity.Lerp(target, 1.0f - Mathf.Exp(-SteeringResponse * step));

		Position = ClampToBounds(Position + _velocity * step);

		// Lean into the turn, and only redraw when the lean actually changed
		float tilt = Mathf.Clamp(_velocity.X / Speed, -1.0f, 1.0f) * MaxTilt;
		if (Mathf.Abs(tilt - _tilt) > 0.0005f)
		{
			_tilt = tilt;
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		CarPainter.Draw(this, Vector2.Zero, _tilt, Colors);
	}

	// Returns the given position moved back inside MovementBounds, so no part of the car sticks out
	private Vector2 ClampToBounds(Vector2 position)
	{
		if (!MovementBounds.HasArea())
		{
			return position;
		}

		Vector2 halfSize = CurrentSize / 2.0f;
		Vector2 min = MovementBounds.Position + halfSize;
		Vector2 max = MovementBounds.End - halfSize;

		// If the area is smaller than the car, Max keeps the limits in a valid order
		return new Vector2(
			Mathf.Clamp(position.X, min.X, Mathf.Max(min.X, max.X)),
			Mathf.Clamp(position.Y, min.Y, Mathf.Max(min.Y, max.Y)));
	}
}
