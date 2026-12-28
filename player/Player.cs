using Godot;

// The player's car, seen from above (top-down view). The front of the car points up.
// It reads the movement keys, moves itself and stays inside MovementBounds.
// The node's origin is the center of the car. The drawing is done by CarPainter.
public partial class Player : Node2D
{
	// Size of the car's bounding box (pixels), including wheels and mirrors
	public static readonly Vector2 Size = CarPainter.Size;

	private static readonly CarColors Colors = new CarColors(
		new Color(0.2f, 0.85f, 0.35f), new Color(0.32f, 0.92f, 0.45f), new Color(0.14f, 0.68f, 0.28f), new Color(0.55f, 0.80f, 0.95f));

	// Movement speed of the car (pixels per second)
	[Export] public float Speed { get; set; } = 400.0f;

	// Area the whole car has to stay inside, in the parent's coordinates.
	// It is set by the scene that owns the player (see Main.cs).
	// While it has no area, the car can move freely.
	public Rect2 MovementBounds { get; set; }

	public override void _Process(double delta)
	{
		// move_left, move_right, move_up and move_down are this game's own input actions.
		// They are defined in Project Settings > Input Map and bound to the arrow keys.
		// GetVector returns the pressed direction: X is -1 for left and +1 for right,
		// Y is -1 for up (forward) and +1 for down (backward).
		// Its length is never more than 1, so moving diagonally is not faster.
		Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");

		Position = ClampToBounds(Position + direction * Speed * (float)delta);
	}

	public override void _Draw()
	{
		CarPainter.Draw(this, Vector2.Zero, 0.0f, Colors);
	}

	// Returns the given position moved back inside MovementBounds, so no part of the car sticks out
	private Vector2 ClampToBounds(Vector2 position)
	{
		if (!MovementBounds.HasArea())
		{
			return position;
		}

		Vector2 halfSize = Size / 2.0f;
		Vector2 min = MovementBounds.Position + halfSize;
		Vector2 max = MovementBounds.End - halfSize;

		// If the area is smaller than the car, Max keeps the limits in a valid order
		return new Vector2(
			Mathf.Clamp(position.X, min.X, Mathf.Max(min.X, max.X)),
			Mathf.Clamp(position.Y, min.Y, Mathf.Max(min.Y, max.Y)));
	}
}
