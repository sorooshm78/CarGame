using Godot;

// Draws a vertical two-way road seen from above:
// grass on both sides, asphalt in the middle, white edge lines,
// a double yellow center line that separates the two directions
// and dashed white lines between the lanes of the same direction.
// The dashes and the grass stripes scroll downward, so the car looks like it is driving forward.
public partial class Road : Node2D
{
	// Number of lanes in each direction
	[Export] public int LanesPerDirection { get; set; } = 3;

	// Width of a single lane (pixels)
	[Export] public float LaneWidth { get; set; } = 80.0f;

	// Strip of asphalt between the outer lane and the grass (pixels)
	[Export] public float ShoulderWidth { get; set; } = 12.0f;

	// How fast the road slides down the screen (pixels per second).
	// This is the apparent driving speed of the car. 0 stops the road.
	[Export] public float ScrollSpeed { get; set; } = 300.0f;

	public float DistanceDriven { get; private set; }

	private const float EdgeLineWidth = 4.0f;
	private const float CenterLineWidth = 4.0f;  // Width of each yellow line
	private const float CenterLineGap = 4.0f;    // Gap between the two yellow lines
	private const float LaneLineWidth = 4.0f;
	private const float DashLength = 26.0f;      // Length of one dash of a lane divider
	private const float DashGap = 22.0f;         // Empty space between two dashes
	private const float DashPeriod = DashLength + DashGap;
	private const float GrassStripeHeight = 60.0f;  // Height of one light or dark band of grass
	private const float GrassPeriod = GrassStripeHeight * 2.0f;

	private static readonly Color GrassColor = new Color(0.16f, 0.45f, 0.20f);
	private static readonly Color GrassStripeColor = new Color(0.19f, 0.50f, 0.23f);
	private static readonly Color AsphaltColor = new Color(0.22f, 0.22f, 0.24f);
	private static readonly Color WhiteLineColor = new Color(0.93f, 0.93f, 0.93f);
	private static readonly Color CenterLineColor = new Color(0.98f, 0.80f, 0.15f);

	// How far the repeating patterns have slid down so far.
	// Each one wraps around at its own period, so the numbers never grow large.
	private float _dashOffset;
	private float _grassOffset;

	// Total number of lanes, both directions together
	public int LaneCount => LanesPerDirection * 2;

	// Total width of the asphalt, both directions and both shoulders together
	public float RoadWidth => LaneCount * LaneWidth + ShoulderWidth * 2.0f;

	// X position of the left edge of the asphalt
	public float LeftEdge => (GetViewportRect().Size.X - RoadWidth) / 2.0f;

	// X position of the right edge of the asphalt
	public float RightEdge => LeftEdge + RoadWidth;

	// X position of the line between the two directions
	public float CenterX => LeftEdge + RoadWidth / 2.0f;

	// X position of the left side of a lane. Lanes are numbered from left to right, starting at 0.
	public float LaneLeftX(int lane) => LeftEdge + ShoulderWidth + lane * LaneWidth;

	// X position of the middle of a lane
	public float LaneCenterX(int lane) => LaneLeftX(lane) + LaneWidth / 2.0f;

	public override void _Ready()
	{
		// Redraw the road when the window is resized
		GetViewport().SizeChanged += QueueRedraw;
	}

	public override void _Process(double delta)
	{
		if (ScrollSpeed == 0.0f)
		{
			return;
		}

		// Slide the patterns down and ask Godot to draw the road again
		float step = ScrollSpeed * (float)delta;
		_dashOffset = Mathf.PosMod(_dashOffset + step, DashPeriod);
		_grassOffset = Mathf.PosMod(_grassOffset + step, GrassPeriod);
		DistanceDriven += 0.1f;
		QueueRedraw();
	}

	public override void _Draw()
	{
		Vector2 screen = GetViewportRect().Size;

		// Grass covering the whole screen
		DrawRect(new Rect2(Vector2.Zero, screen), GrassColor);

		// Lighter bands of grass. They start above the screen so a new band slides in smoothly.
		for (float y = _grassOffset - GrassPeriod; y < screen.Y; y += GrassPeriod)
		{
			DrawRect(new Rect2(0, y, screen.X, GrassStripeHeight), GrassStripeColor);
		}

		// Asphalt
		DrawRect(new Rect2(LeftEdge, 0, RoadWidth, screen.Y), AsphaltColor);

		// Solid white lines along both edges of the road
		DrawRect(new Rect2(LaneLeftX(0) - EdgeLineWidth, 0, EdgeLineWidth, screen.Y), WhiteLineColor);
		DrawRect(new Rect2(LaneLeftX(LaneCount), 0, EdgeLineWidth, screen.Y), WhiteLineColor);

		// Dashed white lines between lanes that go in the same direction
		for (int lane = 1; lane < LaneCount; lane++)
		{
			// The boundary in the middle belongs to the yellow center line
			if (lane == LanesPerDirection)
			{
				continue;
			}

			float x = LaneLeftX(lane) - LaneLineWidth / 2.0f;
			for (float y = _dashOffset - DashPeriod; y < screen.Y; y += DashPeriod)
			{
				DrawRect(new Rect2(x, y, LaneLineWidth, DashLength), WhiteLineColor);
			}
		}

		// Double yellow line in the middle: separates the two directions
		DrawRect(new Rect2(CenterX - CenterLineGap / 2.0f - CenterLineWidth, 0, CenterLineWidth, screen.Y), CenterLineColor);
		DrawRect(new Rect2(CenterX + CenterLineGap / 2.0f, 0, CenterLineWidth, screen.Y), CenterLineColor);
	}
}
