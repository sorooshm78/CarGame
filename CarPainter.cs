using System;
using Godot;

// Colors of one car, used by CarPainter.
public readonly record struct CarColors(Color Body, Color Hood, Color Roof, Color Window)
{
	// Builds a full color set from one paint color: a lighter hood and trunk,
	// a darker cabin and the same bluish glass for every car
	public CarColors(Color body)
		: this(body, body.Lightened(0.24f), body.Darkened(0.34f), new Color(0.52f, 0.68f, 0.86f))
	{
	}
}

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
	private static readonly Color StripeColor = new Color(1.0f, 1.0f, 1.0f, 0.20f);

	// Colors of the cars in traffic. The player's green is left out on purpose,
	// so the player can always tell their own car apart.
	private static readonly CarColors[] Palette =
	{
		new CarColors(new Color(0.85f, 0.16f, 0.18f)), // red
		new CarColors(new Color(0.15f, 0.38f, 0.85f)), // blue
		new CarColors(new Color(0.92f, 0.93f, 0.95f)), // white
		new CarColors(new Color(0.98f, 0.66f, 0.12f)), // amber
		new CarColors(new Color(0.20f, 0.22f, 0.28f)), // charcoal
		new CarColors(new Color(0.62f, 0.26f, 0.78f)), // purple
		new CarColors(new Color(0.08f, 0.66f, 0.80f)), // teal
		new CarColors(new Color(0.90f, 0.36f, 0.55f)), // rose
		new CarColors(new Color(0.76f, 0.77f, 0.80f)), // silver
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
		foreach (Rect2 wheel in new[] { new Rect2(0, 14, 10, 24), new Rect2(50, 14, 10, 24), new Rect2(0, 72, 10, 24), new Rect2(50, 72, 10, 24) })
		{
			Rect2 tire = wheel; tire.Position += o;
			Round(canvas, tire, 4, TireColor);
			canvas.DrawRect(new Rect2(tire.Position + new Vector2(3, 6), new Vector2(4, 12)), HubColor);
		}

		// Main body: a dark rim (the outline) with the painted body on top
		Round(canvas, Shift(o, 6, 1, 48, 108), 13, colors.Roof);
		Round(canvas, Shift(o, 8, 2, 44, 106), 11, colors.Body);

		// Hood (front) and trunk (rear) panels in the lighter color
		Round(canvas, Shift(o, 11, 6, 38, 21), 6, colors.Hood);
		Round(canvas, Shift(o, 11, 83, 38, 21), 6, colors.Hood);

		// A subtle racing stripe down the middle, running over hood and trunk.
		// The cabin and windows are drawn on top of it, so it only shows on the paint.
		Round(canvas, Shift(o, 26, 2, 8, 106), 3, StripeColor);

		// Windshield and rear window as trapezoids: the pillars slant inward toward the roof
		canvas.DrawColoredPolygon(WindshieldPoints(o), colors.Window);
		canvas.DrawColoredPolygon(RearWindowPoints(o), colors.Window);

		// Roof band between the windows, with thin side glass beside it
		Round(canvas, Shift(o, 13, 44, 34, 22), 4, colors.Roof);
		canvas.DrawRect(Shift(o, 9, 46, 3, 18), colors.Window);
		canvas.DrawRect(Shift(o, 48, 46, 3, 18), colors.Window);

		// Slanted streaks of light on both windows
		canvas.DrawLine(o + new Vector2(20, 42), o + new Vector2(28, 31), GlossColor, 2.5f);
		canvas.DrawLine(o + new Vector2(40, 68), o + new Vector2(32, 77), GlossColor, 2.5f);

		// Side mirrors
		Round(canvas, Shift(o, 2, 31, 7, 6), 2, colors.Body);
		Round(canvas, Shift(o, 51, 31, 7, 6), 2, colors.Body);

		// Headlights (front) and taillights (rear)
		Round(canvas, Shift(o, 11, 2, 12, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 37, 2, 12, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 10, 103, 13, 5), 2, TaillightColor);
		Round(canvas, Shift(o, 37, 103, 13, 5), 2, TaillightColor);

		// A small grille at the front, between the headlights
		Round(canvas, Shift(o, 24, 8, 12, 3), 1.5f, colors.Roof.Darkened(0.35f));

		// Gloss along the left side and shade along the right side: makes the body look curved
		canvas.DrawRect(Shift(o, 15, 10, 4, 92), GlossColor);
		canvas.DrawRect(Shift(o, 42, 10, 5, 92), ShadeColor);
	}

	// Windshield corners: wide at the cowl (front), narrower where it meets the roof
	private static Vector2[] WindshieldPoints(Vector2 o) => new[]
	{
		o + new Vector2(12, 30), o + new Vector2(48, 30), o + new Vector2(45, 45), o + new Vector2(15, 45),
	};

	// Rear window corners: wide where it meets the roof, narrower at the trunk
	private static Vector2[] RearWindowPoints(Vector2 o) => new[]
	{
		o + new Vector2(13, 66), o + new Vector2(47, 66), o + new Vector2(45, 79), o + new Vector2(15, 79),
	};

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
