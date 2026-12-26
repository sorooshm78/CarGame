using Godot;

// Draws a simple green car seen from above (top-down view).
// The front of the car points up. The node's origin is the top-left corner of the car.
public partial class Car : Node2D
{
	// Size of the car's bounding box (pixels), including wheels and mirrors
	public const float CarWidth = 60.0f;
	public const float CarHeight = 110.0f;

	private static readonly Color BodyColor = new Color(0.2f, 0.85f, 0.35f);
	private static readonly Color HoodColor = new Color(0.32f, 0.92f, 0.45f);
	private static readonly Color RoofColor = new Color(0.14f, 0.68f, 0.28f);
	private static readonly Color WindowColor = new Color(0.55f, 0.80f, 0.95f);
	private static readonly Color TireColor = new Color(0.10f, 0.10f, 0.10f);
	private static readonly Color HeadlightColor = new Color(1.00f, 0.95f, 0.55f);
	private static readonly Color TaillightColor = new Color(0.95f, 0.20f, 0.20f);

	public override void _Draw()
	{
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
}
