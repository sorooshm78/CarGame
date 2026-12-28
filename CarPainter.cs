using System;
using Godot;

// Colors of one car, used by CarPainter.
public readonly record struct CarColors(Color Body, Color Hood, Color Roof, Color Window);

// Draws a car seen from above, with the front pointing up.
// The car is 60 by 110 pixels (including wheels and mirrors) and is centered on the given point.
// Every car in the game (the player and the traffic) is drawn by this class, so they all share one look.
public static class CarPainter
{
	// Size of the car's bounding box (pixels), including wheels and mirrors
	public static readonly Vector2 Size = new Vector2(60.0f, 110.0f);

	// Half of the car's length. The front bumper is at -HalfLength, the rear bumper at +HalfLength.
	public static readonly float HalfLength = Size.Y / 2.0f;

	private static readonly Color ShadowColor = new Color(0.0f, 0.0f, 0.0f, 0.28f);
	private static readonly Color TireColor = new Color(0.09f, 0.09f, 0.10f);
	private static readonly Color HubColor = new Color(0.55f, 0.56f, 0.60f);
	private static readonly Color HeadlightColor = new Color(1.00f, 0.97f, 0.70f);
	private static readonly Color TaillightColor = new Color(0.92f, 0.14f, 0.14f);
	private static readonly Color GlossColor = new Color(1.0f, 1.0f, 1.0f, 0.13f);
	private static readonly Color ShadeColor = new Color(0.0f, 0.0f, 0.0f, 0.16f);

	// Colors of the cars in traffic. The player's green is left out on purpose,
	// so the player can always tell their own car apart.
	private static readonly CarColors[] Palette =
	{
		new CarColors(new Color(0.80f, 0.12f, 0.14f), new Color(0.90f, 0.28f, 0.30f), new Color(0.62f, 0.08f, 0.10f), new Color(0.45f, 0.62f, 0.78f)),
		new CarColors(new Color(0.16f, 0.34f, 0.78f), new Color(0.32f, 0.50f, 0.90f), new Color(0.11f, 0.24f, 0.60f), new Color(0.50f, 0.68f, 0.86f)),
		new CarColors(new Color(0.90f, 0.90f, 0.92f), new Color(0.97f, 0.97f, 0.98f), new Color(0.74f, 0.75f, 0.79f), new Color(0.40f, 0.56f, 0.72f)),
		new CarColors(new Color(0.95f, 0.62f, 0.10f), new Color(1.00f, 0.76f, 0.28f), new Color(0.78f, 0.48f, 0.06f), new Color(0.45f, 0.60f, 0.74f)),
		new CarColors(new Color(0.22f, 0.24f, 0.30f), new Color(0.38f, 0.41f, 0.49f), new Color(0.14f, 0.15f, 0.19f), new Color(0.52f, 0.70f, 0.86f)),
		new CarColors(new Color(0.58f, 0.24f, 0.72f), new Color(0.72f, 0.40f, 0.84f), new Color(0.44f, 0.16f, 0.56f), new Color(0.50f, 0.66f, 0.84f)),
		new CarColors(new Color(0.10f, 0.62f, 0.76f), new Color(0.28f, 0.76f, 0.88f), new Color(0.07f, 0.47f, 0.58f), new Color(0.46f, 0.64f, 0.82f)),
		new CarColors(new Color(0.76f, 0.76f, 0.78f), new Color(0.86f, 0.86f, 0.88f), new Color(0.58f, 0.58f, 0.61f), new Color(0.42f, 0.58f, 0.74f)),
	};

	// Picks a random color set for a traffic car
	public static CarColors RandomPalette(Random random) => Palette[random.Next(Palette.Length)];

	// Draws a car centered on "center". rotation = 0 means the front points up,
	// Mathf.Pi means the car has been turned around (front points down).
	public static void Draw(CanvasItem canvas, Vector2 center, float rotation, CarColors colors)
	{
		// The car turns around its center. The shapes below are measured from the top-left
		// corner of the car, so every shape is shifted by half the car's size.
		Vector2 o = -Size / 2.0f;
		canvas.DrawSetTransform(center, rotation, Vector2.One);

		// Soft drop shadow, so the car looks raised above the road
		Round(canvas, new Rect2(o + new Vector2(4, 6), Size), 16, ShadowColor);

		// Four wheels sticking out from the sides (front pair near the top, rear pair near the bottom)
		foreach (Rect2 wheel in new[] { new Rect2(0, 14, 10, 22), new Rect2(50, 14, 10, 22), new Rect2(0, 74, 10, 22), new Rect2(50, 74, 10, 22) })
		{
			Rect2 tire = wheel; tire.Position += o;
			Round(canvas, tire, 3, TireColor);
			canvas.DrawRect(new Rect2(tire.Position + new Vector2(2, 5), new Vector2(6, 12)), HubColor);
		}

		// Main body: a dark rim (the outline) with the painted body on top
		Round(canvas, Shift(o, 6, 1, 48, 108), 13, colors.Roof);
		Round(canvas, Shift(o, 8, 2, 44, 106), 11, colors.Body);

		// Hood (front) and trunk (rear) in the lighter color
		Round(canvas, Shift(o, 12, 6, 36, 22), 5, colors.Hood);
		Round(canvas, Shift(o, 12, 83, 36, 21), 5, colors.Hood);

		// Cabin / roof in the darker color, with the windshield, the roof and the rear window on it
		Round(canvas, Shift(o, 11, 28, 38, 54), 7, colors.Roof);
		canvas.DrawRect(Shift(o, 14, 31, 32, 13), colors.Window);
		Round(canvas, Shift(o, 13, 45, 34, 20), 4, colors.Hood.Darkened(0.35f));
		canvas.DrawRect(Shift(o, 14, 66, 32, 12), colors.Window);

		// A slanted streak of light on the windshield
		canvas.DrawLine(o + new Vector2(20, 42), o + new Vector2(30, 32), GlossColor, 3.0f);

		// Side mirrors
		Round(canvas, Shift(o, 2, 31, 7, 6), 2, colors.Body);
		Round(canvas, Shift(o, 51, 31, 7, 6), 2, colors.Body);

		// Headlights (front) and taillights (rear)
		Round(canvas, Shift(o, 11, 2, 11, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 38, 2, 11, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 11, 103, 11, 5), 2, TaillightColor);
		Round(canvas, Shift(o, 38, 103, 11, 5), 2, TaillightColor);

		// Gloss along the left side and shade along the right side: makes the body look curved
		canvas.DrawRect(Shift(o, 15, 10, 5, 92), GlossColor);
		canvas.DrawRect(Shift(o, 43, 10, 6, 92), ShadeColor);
	}

	// A rectangle measured from the top-left corner of the car, moved by the offset
	private static Rect2 Shift(Vector2 o, float x, float y, float w, float h) => new Rect2(o + new Vector2(x, y), new Vector2(w, h));

	// Fills a rectangle with rounded corners out of two rectangles and four circles
	private static void Round(CanvasItem canvas, Rect2 rect, float radius, Color color)
	{
		radius = Mathf.Min(radius, Mathf.Min(rect.Size.X, rect.Size.Y) / 2.0f);
		canvas.DrawRect(new Rect2(rect.Position.X + radius, rect.Position.Y, rect.Size.X - 2 * radius, rect.Size.Y), color);
		canvas.DrawRect(new Rect2(rect.Position.X, rect.Position.Y + radius, rect.Size.X, rect.Size.Y - 2 * radius), color);
		Vector2 corner = new Vector2(radius, radius);
		canvas.DrawCircle(rect.Position + corner, radius, color);
		canvas.DrawCircle(new Vector2(rect.End.X - radius, rect.Position.Y + radius), radius, color);
		canvas.DrawCircle(new Vector2(rect.Position.X + radius, rect.End.Y - radius), radius, color);
		canvas.DrawCircle(rect.End - corner, radius, color);
	}
}
