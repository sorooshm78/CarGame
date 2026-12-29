using System;
using Godot;

// Colors of one car, used by CarPainter.
public readonly record struct CarColors(Color Body, Color Hood, Color Roof, Color Window)
{
	// Builds a full color set from one paint color: a slightly lighter hood and trunk,
	// a darker roof, and the dark tinted glass every car shares
	public CarColors(Color body)
		: this(body, body.Lightened(0.12f), body.Darkened(0.20f), new Color(0.11f, 0.15f, 0.20f))
	{
	}
}

// Draws a car seen from above, with the front pointing up, in the style of a real
// sedan: tires tucked under the body, a windshield and rear window whose pillars
// slant inward, side windows with a B-pillar, mirrors at the A-pillars, dark light
// housings with amber corner indicators, and a grille between the headlights.
// The car is 60 by 110 pixels and is centered on the given point.
// Every car in the game (the player and the traffic) is drawn by this class,
// so they all share one look.
public static class CarPainter
{
	// Size of the car's bounding box (pixels), including wheels and mirrors
	public static readonly Vector2 Size = new Vector2(60.0f, 110.0f);

	// Half of the car's length. The front bumper is at -HalfLength, the rear bumper at +HalfLength.
	public static readonly float HalfLength = Size.Y / 2.0f;

	private static readonly Color ShadowColor = new Color(0.0f, 0.0f, 0.0f, 0.26f);
	private static readonly Color TireColor = new Color(0.08f, 0.08f, 0.09f);
	private static readonly Color HeadlightColor = new Color(0.97f, 0.94f, 0.78f);
	private static readonly Color TaillightColor = new Color(0.88f, 0.12f, 0.12f);
	private static readonly Color IndicatorColor = new Color(0.95f, 0.62f, 0.10f);
	private static readonly Color HousingColor = new Color(0.0f, 0.0f, 0.0f, 0.32f);
	private static readonly Color GlossColor = new Color(1.0f, 1.0f, 1.0f, 0.13f);
	private static readonly Color StreakColor = new Color(1.0f, 1.0f, 1.0f, 0.30f);
	private static readonly Color ShadeColor = new Color(0.0f, 0.0f, 0.0f, 0.16f);
	private static readonly Color RoofLightColor = new Color(1.0f, 1.0f, 1.0f, 0.10f);

	// Colors of the cars in traffic, the way a real street looks: mostly white,
	// silver, gray and black, with a few colored ones. The player's green is left
	// out on purpose, so the player can always tell their own car apart.
	private static readonly CarColors[] Palette =
	{
		new CarColors(new Color(0.92f, 0.93f, 0.95f)), // white
		new CarColors(new Color(0.78f, 0.80f, 0.83f)), // silver
		new CarColors(new Color(0.52f, 0.54f, 0.57f)), // gray
		new CarColors(new Color(0.16f, 0.17f, 0.20f)), // black
		new CarColors(new Color(0.78f, 0.14f, 0.14f)), // red
		new CarColors(new Color(0.14f, 0.26f, 0.52f)), // dark blue
		new CarColors(new Color(0.82f, 0.74f, 0.58f)), // beige
		new CarColors(new Color(0.14f, 0.34f, 0.22f)), // dark green
		new CarColors(new Color(0.48f, 0.16f, 0.20f)), // maroon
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
		Round(canvas, Shift(o, 4, 6, 52, 110), 16, ShadowColor);

		// Tires tucked under the body: only a thin sliver peeks out on each side
		foreach (Rect2 tire in new[] { new Rect2(2, 8, 8, 24), new Rect2(50, 8, 8, 24), new Rect2(2, 72, 8, 24), new Rect2(50, 72, 8, 24) })
		{
			Rect2 t = tire; t.Position += o;
			Round(canvas, t, 3, TireColor);
		}

		// Body: a thin darker rim around the paint, then the painted body itself
		Round(canvas, Shift(o, 5, 0, 50, 110), 13, colors.Roof);
		Round(canvas, Shift(o, 6, 1, 48, 108), 12, colors.Body);

		// Hood (front) and trunk (rear) catch a little more light than the sides
		Round(canvas, Shift(o, 10, 5, 40, 24), 8, colors.Hood);
		Round(canvas, Shift(o, 10, 81, 40, 24), 8, colors.Hood);

		// Gloss along the left side and shade along the right: curved bodywork
		canvas.DrawRect(Shift(o, 9, 7, 3, 96), GlossColor);
		canvas.DrawRect(Shift(o, 48, 7, 4, 96), ShadeColor);

		// Windshield and rear window as trapezoids: the pillars slant inward toward the roof
		canvas.DrawColoredPolygon(WindshieldPoints(o), colors.Window);
		canvas.DrawColoredPolygon(RearWindowPoints(o), colors.Window);

		// Side windows along the cabin, with a B-pillar tick splitting front and rear doors
		Round(canvas, Shift(o, 9, 42, 7, 26), 3, colors.Window);
		Round(canvas, Shift(o, 44, 42, 7, 26), 3, colors.Window);
		canvas.DrawRect(Shift(o, 9, 53, 7, 3), colors.Roof);
		canvas.DrawRect(Shift(o, 44, 53, 7, 3), colors.Roof);

		// Roof panel between the windows, catching sunlight
		Round(canvas, Shift(o, 14, 44, 32, 22), 4, colors.Roof);
		canvas.DrawRect(Shift(o, 17, 46, 26, 3), RoofLightColor);

		// Slanted streaks of light on both windows
		canvas.DrawLine(o + new Vector2(19, 41), o + new Vector2(27, 32), StreakColor, 2.0f);
		canvas.DrawLine(o + new Vector2(41, 77), o + new Vector2(35, 71), StreakColor, 2.0f);

		// Side mirrors at the windshield base
		Round(canvas, Shift(o, 2, 28, 6, 5), 2, colors.Body);
		Round(canvas, Shift(o, 52, 28, 6, 5), 2, colors.Body);

		// Dark housings make the lights read on every paint color
		Round(canvas, Shift(o, 8, 0, 15, 7), 3, HousingColor);
		Round(canvas, Shift(o, 37, 0, 15, 7), 3, HousingColor);
		Round(canvas, Shift(o, 8, 103, 15, 7), 3, HousingColor);
		Round(canvas, Shift(o, 37, 103, 15, 7), 3, HousingColor);

		// Headlights (front), taillights (rear) and amber corner indicators
		Round(canvas, Shift(o, 9, 1, 13, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 38, 1, 13, 5), 2, HeadlightColor);
		Round(canvas, Shift(o, 9, 104, 13, 5), 2, TaillightColor);
		Round(canvas, Shift(o, 38, 104, 13, 5), 2, TaillightColor);
		canvas.DrawRect(Shift(o, 6, 2, 2, 3), IndicatorColor);
		canvas.DrawRect(Shift(o, 52, 2, 2, 3), IndicatorColor);
		canvas.DrawRect(Shift(o, 6, 105, 2, 3), IndicatorColor);
		canvas.DrawRect(Shift(o, 52, 105, 2, 3), IndicatorColor);

		// Grille between the headlights
		canvas.DrawRect(Shift(o, 24, 3, 12, 2), HousingColor);
	}

	// Windshield corners: wide at the cowl (front), narrower where it meets the roof
	private static Vector2[] WindshieldPoints(Vector2 o) => new[]
	{
		o + new Vector2(11, 30), o + new Vector2(49, 30), o + new Vector2(45, 44), o + new Vector2(15, 44),
	};

	// Rear window corners: wide where it meets the roof, narrower at the trunk
	private static Vector2[] RearWindowPoints(Vector2 o) => new[]
	{
		o + new Vector2(15, 66), o + new Vector2(45, 66), o + new Vector2(43, 79), o + new Vector2(17, 79),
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
