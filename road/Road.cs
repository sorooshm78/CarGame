using Godot;

// Draws a vertical two-way road seen from above:
// grass with trees on both sides, sidewalks, asphalt in the middle, white edge lines,
// a double yellow center line that separates the two directions
// and dashed white lines between the lanes of the same direction.
// Everything on the road scrolls downward, so the car looks like it is driving forward.
// The more distance the car has driven, the faster the road scrolls, until MaxScrollSpeed.
public partial class Road : Node2D
{
	// Number of lanes in each direction
	[Export] public int LanesPerDirection { get; set; } = 3;

	// Width of a single lane (pixels)
	[Export] public float LaneWidth { get; set; } = 80.0f;

	// Strip of asphalt between the outer lane and the sidewalk (pixels)
	[Export] public float ShoulderWidth { get; set; } = 12.0f;

	// How fast the road slides down the screen when the game starts (pixels per second).
	// This is the apparent driving speed of the car. 0 stops the road.
	[Export] public float ScrollSpeed { get; set; } = 300.0f;

	// Fastest the road ever scrolls (pixels per second)
	[Export] public float MaxScrollSpeed { get; set; } = 900.0f;

	// How much the scrolling speeds up every second (pixels per second per second)
	[Export] public float SpeedGain { get; set; } = 6.0f;

	// Distance driven so far (pixels)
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
	private const float SidewalkWidth = 18.0f;
	private const float SidewalkSeamPeriod = 60.0f;  // Distance between the joints of the sidewalk
	private const float TreeCell = 120.0f;           // Grid cell that holds up to one tree
	private const float SpeckleCell = 64.0f;         // Grid cell that holds a few grains of asphalt

	private static readonly Color GrassColor = new Color(0.20f, 0.47f, 0.22f);
	private static readonly Color GrassStripeColor = new Color(0.22f, 0.51f, 0.24f);
	private static readonly Color SidewalkColor = new Color(0.78f, 0.77f, 0.73f);
	private static readonly Color CurbColor = new Color(0.60f, 0.59f, 0.56f);
	private static readonly Color SidewalkSeamColor = new Color(0.66f, 0.65f, 0.62f);
	private static readonly Color AsphaltColor = new Color(0.24f, 0.24f, 0.27f);
	private static readonly Color WearColor = new Color(0.0f, 0.0f, 0.0f, 0.08f);
	private static readonly Color WhiteLineColor = new Color(0.93f, 0.93f, 0.93f);
	private static readonly Color CenterLineColor = new Color(0.98f, 0.80f, 0.15f);

	private static readonly Color[] LeafColors =
	{
		new Color(0.11f, 0.40f, 0.16f),
		new Color(0.16f, 0.47f, 0.18f),
		new Color(0.24f, 0.54f, 0.20f),
	};
	private static readonly Color LeafLightColor = new Color(0.40f, 0.66f, 0.30f, 0.55f);
	private static readonly Color FlowerColor = new Color(0.96f, 0.90f, 0.60f, 0.8f);
	private static readonly Color TreeShadowColor = new Color(0.0f, 0.0f, 0.0f, 0.22f);

	// How far the repeating patterns have slid down so far.
	// Each one wraps around at its own period, so the numbers never grow large.
	private float _dashOffset;
	private float _grassOffset;
	private float _seamOffset;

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

	// True if cars in this lane drive toward the player (the lanes left of the yellow line)
	public bool IsOncoming(int lane) => lane < LanesPerDirection;

	public override void _Ready()
	{
		// Redraw the road when the window is resized
		GetViewport().SizeChanged += QueueRedraw;
	}

	public override void _Process(double delta)
	{
		// The car keeps accelerating, but never past MaxScrollSpeed
		ScrollSpeed = Mathf.Min(ScrollSpeed + SpeedGain * (float)delta, MaxScrollSpeed);

		// Slide the patterns down and ask Godot to draw the road again
		float step = ScrollSpeed * (float)delta;
		DistanceDriven += step;
		_dashOffset = Mathf.PosMod(_dashOffset + step, DashPeriod);
		_grassOffset = Mathf.PosMod(_grassOffset + step, GrassPeriod);
		_seamOffset = Mathf.PosMod(_seamOffset + step, SidewalkSeamPeriod);
		QueueRedraw();
	}

	public override void _Draw()
	{
		Vector2 screen = GetViewportRect().Size;
		float sidewalkLeft = LeftEdge - SidewalkWidth;
		float sidewalkRight = RightEdge + SidewalkWidth;

		// Grass covering the whole screen
		DrawRect(new Rect2(Vector2.Zero, screen), GrassColor);

		// Lighter bands of grass, like a mowed lawn. They start above the screen so a new band slides in smoothly.
		for (float y = _grassOffset - GrassPeriod; y < screen.Y; y += GrassPeriod)
		{
			DrawRect(new Rect2(0, y, screen.X, GrassStripeHeight), GrassStripeColor);
		}

		DrawTrees(screen, sidewalkLeft, sidewalkRight);

		// Sidewalks with a darker curb along the road
		DrawRect(new Rect2(sidewalkLeft, 0, SidewalkWidth, screen.Y), SidewalkColor);
		DrawRect(new Rect2(sidewalkRight, 0, SidewalkWidth, screen.Y), SidewalkColor);
		DrawRect(new Rect2(sidewalkLeft, 0, 2, screen.Y), CurbColor);
		DrawRect(new Rect2(LeftEdge - 2, 0, 2, screen.Y), CurbColor);
		DrawRect(new Rect2(sidewalkRight, 0, 2, screen.Y), CurbColor);
		DrawRect(new Rect2(RightEdge, 0, 2, screen.Y), CurbColor);

		// Joints across the sidewalks
		for (float y = _seamOffset - SidewalkSeamPeriod; y < screen.Y; y += SidewalkSeamPeriod)
		{
			DrawRect(new Rect2(sidewalkLeft, y, SidewalkWidth, 2), SidewalkSeamColor);
			DrawRect(new Rect2(sidewalkRight, y, SidewalkWidth, 2), SidewalkSeamColor);
		}

		// Asphalt
		DrawRect(new Rect2(LeftEdge, 0, RoadWidth, screen.Y), AsphaltColor);
		DrawAsphaltGrain(screen);
		DrawTireWear(screen);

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

	// Two darker bands per lane where the wheels of many cars have worn the asphalt down
	private void DrawTireWear(Vector2 screen)
	{
		for (int lane = 0; lane < LaneCount; lane++)
		{
			float center = LaneCenterX(lane);
			DrawRect(new Rect2(center - 24, 0, 12, screen.Y), WearColor);
			DrawRect(new Rect2(center + 12, 0, 12, screen.Y), WearColor);
		}
	}

	// Small light and dark grains on the asphalt. Their places come from the grid cell they lie in,
	// so every grain scrolls with the road instead of flickering around.
	private void DrawAsphaltGrain(Vector2 screen)
	{
		int firstRow = Mathf.FloorToInt(DistanceDriven / SpeckleCell) - 1;

		for (int row = firstRow; ; row++)
		{
			float y = row * SpeckleCell - DistanceDriven;
			if (y > screen.Y)
			{
				break;
			}

			for (int i = 0; i < 4; i++)
			{
				float across = Random01(row, i * 3);
				float down = Random01(row, i * 3 + 1);
				Color grain = i % 2 == 0
					? new Color(1.0f, 1.0f, 1.0f, 0.06f)
					: new Color(0.0f, 0.0f, 0.0f, 0.12f);
				float size = 1.0f + Random01(row, i * 3 + 2) * 2.0f;
				DrawRect(new Rect2(LeftEdge + across * (RoadWidth - size), y + down * SpeckleCell, size, size), grain);
			}
		}
	}

	// Trees and flower patches on the grass. Each grid cell decides with a hash whether
	// it holds something, what it holds and where exactly, so the scenery scrolls by without changing.
	private void DrawTrees(Vector2 screen, float sidewalkLeft, float sidewalkRight)
	{
		int columns = Mathf.CeilToInt(screen.X / TreeCell) + 1;
		int firstRow = Mathf.FloorToInt(DistanceDriven / TreeCell) - 1;
		int lastRow = Mathf.FloorToInt((DistanceDriven + screen.Y) / TreeCell) + 1;

		for (int row = firstRow; row <= lastRow; row++)
		{
			for (int column = 0; column < columns; column++)
			{
				float y = row * TreeCell - DistanceDriven + Random01(row, column * 7 + 100) * TreeCell;

				// Trees keep away from the sidewalk: the gap is wide enough for the whole crown
				float x = column * TreeCell + Random01(row, column * 7 + 101) * TreeCell;
				bool onLeftSide = x < sidewalkLeft;
				bool onRightSide = x > sidewalkRight;
				if (!onLeftSide && !onRightSide)
				{
					continue;
				}

				float kind = Random01(row, column * 7 + 102);
				if (kind < 0.14f)
				{
					continue;
				}

				Vector2 spot = new Vector2(x, y);
				if (kind < 0.30f)
				{
					// A patch of flowers
					for (int i = 0; i < 5; i++)
					{
						Vector2 dot = spot + new Vector2(Random01(row, column * 7 + 110 + i) * 26.0f, Random01(row, column * 7 + 120 + i) * 26.0f) - new Vector2(13, 13);
						DrawCircle(dot, 2.0f, FlowerColor);
					}
					continue;
				}

				float radius = 20.0f + Random01(row, column * 7 + 103) * 16.0f;
				Color leaves = LeafColors[Mathf.FloorToInt(Random01(row, column * 7 + 104) * LeafColors.Length)];
				DrawTree(spot, radius, leaves, row * 31 + column * 7);
			}
		}
	}

	// A tree seen from above: its shadow, a dark crown, a few leafy clumps and a sunlit spot
	private void DrawTree(Vector2 center, float radius, Color leaves, int seed)
	{
		DrawCircle(center + new Vector2(8, 10), radius, TreeShadowColor);
		DrawCircle(center, radius, leaves.Darkened(0.25f));

		for (int i = 0; i < 4; i++)
		{
			Vector2 direction = Vector2.FromAngle(Random01(seed, i) * Mathf.Tau);
			DrawCircle(center + direction * radius * 0.45f, radius * 0.55f, leaves);
		}

		Vector2 sun = Vector2.FromAngle(Random01(seed, 9) * Mathf.Tau);
		DrawCircle(center + sun * radius * 0.4f - new Vector2(0, 4), radius * 0.42f, LeafLightColor);
	}

	// A stable pseudo-random number between 0 and 1 for a pair of integers.
	// The same pair always gives the same number, which is what keeps the scenery in place while it scrolls.
	private static float Random01(int a, int b)
	{
		uint h = unchecked((uint)(a * 374761393) ^ (uint)(b * 668265263)) * 1274126177u;
		h ^= h >> 13;
		h *= 1274126177u;
		h ^= h >> 16;
		return (h & 0xFFFF) / 65535.0f;
	}
}
