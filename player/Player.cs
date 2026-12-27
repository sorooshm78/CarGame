using Godot;

// The player's car, seen from above (top-down view). The front of the car points up.
// It reads the movement keys, moves itself and stays inside MovementBounds.
// The node's origin is the center of the car.
public partial class Player : Node2D
{
	// Size of the car's bounding box (pixels), including wheels and mirrors
	public static readonly Vector2 Size = new Vector2(60.0f, 110.0f);

	private static readonly Color BodyColor = new Color(0.2f, 0.85f, 0.35f);
	private static readonly Color HoodColor = new Color(0.32f, 0.92f, 0.45f);
	private static readonly Color RoofColor = new Color(0.14f, 0.68f, 0.28f);
	private static readonly Color WindowColor = new Color(0.55f, 0.80f, 0.95f);
	private static readonly Color TireColor = new Color(0.10f, 0.10f, 0.10f);
	private static readonly Color HeadlightColor = new Color(1.00f, 0.95f, 0.55f);
	private static readonly Color TaillightColor = new Color(0.95f, 0.20f, 0.20f);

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
		// The shapes below are measured from the top-left corner of the car,
		// so shift the drawing to put the node's origin in the center.
		DrawSetTransform(-Size / 2.0f);

		// Four wheels sticking out from the sides (front pair near the top, rear pair near the bottom)
		DrawRect(new Rect2(1, 16, 8, 20), TireColor);
		DrawRect(new Rect2(51, 16, 8, 20), TireColor);
		DrawRect(new Rect2(1, 74, 8, 20), TireColor);
		DrawRect(new Rect2(51, 74, 8, 20), TireColor);

		// Main body
		DrawRect(new Rect2(7, 2, 46, 106), BodyColor);

		// Hood (front) and trunk (rear) in a lighter green
		DrawRect(new Rect2(11, 5, 38, 24), HoodColor);
		DrawRect(new Rect2(11, 83, 38, 22), HoodColor);

		// Cabin / roof in a darker green
		DrawRect(new Rect2(10, 30, 40, 52), RoofColor);

		// Windshield (front) and rear window
		DrawRect(new Rect2(13, 32, 34, 12), WindowColor);
		DrawRect(new Rect2(13, 70, 34, 9), WindowColor);

		// Side mirrors
		DrawRect(new Rect2(3, 34, 6, 5), BodyColor);
		DrawRect(new Rect2(51, 34, 6, 5), BodyColor);

		// Headlights (front) and taillights (rear)
		DrawRect(new Rect2(12, 1, 10, 4), HeadlightColor);
		DrawRect(new Rect2(38, 1, 10, 4), HeadlightColor);
		DrawRect(new Rect2(12, 105, 10, 4), TaillightColor);
		DrawRect(new Rect2(38, 105, 10, 4), TaillightColor);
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
