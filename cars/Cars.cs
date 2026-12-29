using System;
using System.Collections.Generic;
using Godot;

// The other cars on the road. They drive in their lanes and never change lanes:
// the lanes left of the yellow line carry oncoming traffic (driving down the screen, seen from the front),
// the lanes right of it carry cars going the same way as the player (slower than the player, so they slide down).
// Cars enter at the top of the screen and are removed when they have left it at the bottom.
// A new car is only placed when the lanes next to it are free at that spot, so there is always a way through.
// The node's origin is the top-left corner of the screen, the same as the road's.
public partial class Cars : Node2D
{
	// Slowest and fastest speed of a traffic car on the road (pixels per second), independent of the player
	[Export] public float MinTrafficSpeed { get; set; } = 120.0f;
	[Export] public float MaxTrafficSpeed { get; set; } = 220.0f;

	// Shortest and longest time (seconds) between two cars in the same lane passing one spot
	[Export] public float MinGapTime { get; set; } = 2.6f;
	[Export] public float MaxGapTime { get; set; } = 5.2f;

	// A new car keeps at least this far (pixels) from cars in the lanes beside it
	[Export] public float SideClearance { get; set; } = 340.0f;

	// Shortest distance (pixels) between the centers of two cars in one lane
	private static readonly float MinGap = CarPainter.Size.Y + 120.0f;

	// How many pixels the car bodies may overlap before it counts as a crash
	private const float CrashTolerance = 6.0f;

	// Distance (pixels) the last car in a lane has to move down before the next one may follow.
	// Indexed by lane number.
	private readonly float[] _laneGap = new float[32];
	private readonly List<Car> _cars = new List<Car>();
	private readonly Random _random = new Random();
	private Road _road;

	private struct Car
	{
		public int Lane;
		// Center of the car, in the parent's coordinates
		public Vector2 Position;
		// True if the car drives toward the player (front pointing down)
		public bool Oncoming;
		// Speed of the car on the road (pixels per second)
		public float Speed;
		public CarColors Colors;
	}

	// Number of cars currently on the road
	public int CarCount => _cars.Count;

	// Centers of all traffic cars on the road, in the parent's coordinates
	public Vector2[] TrafficPositions()
	{
		Vector2[] positions = new Vector2[_cars.Count];
		for (int i = 0; i < _cars.Count; i++)
		{
			positions[i] = _cars[i].Position;
		}

		return positions;
	}

	// Has to be called once by the scene that owns the road, before the first frame
	public void Setup(Road road)
	{
		_road = road;

		// Fill the upper part of the road sparsely with cars so the game does not start on an empty road.
		// The lower part stays clear, so the player has time to get going.
		float fillUntil = GetViewportRect().Size.Y * 0.38f;
		for (int lane = 0; lane < _road.LaneCount; lane++)
		{
			// Neighbouring lanes are staggered, so the player always finds a gap to slip through
			float y = -CarPainter.HalfLength - lane * MinGap * 0.5f;
			for (; y < fillUntil; y += NextGap(lane))
			{
				_cars.Add(MakeCar(lane, new Vector2(_road.LaneCenterX(lane), y)));
			}

			// The first new car waits until this distance behind the last filled one
			_laneGap[lane] = NextGap(lane);
		}
	}

	// Returns true if the car at "position" (its center) touches one of the traffic cars
	public bool Hits(Vector2 position, Vector2 size)
	{
		Vector2 inset = Vector2.One * CrashTolerance;
		Rect2 box = new Rect2(position - size / 2.0f + inset, size - inset * 2.0f);
		Vector2 trafficSize = CarPainter.Size - inset * 2.0f;

		foreach (Car car in _cars)
		{
			Rect2 other = new Rect2(car.Position - CarPainter.Size / 2.0f + inset, trafficSize);
			if (box.Intersects(other))
			{
				return true;
			}
		}

		return false;
	}

	public override void _Process(double delta)
	{
		float step = (float)delta;
		float screenBottom = GetViewportRect().Size.Y;

		for (int i = _cars.Count - 1; i >= 0; i--)
		{
			Car car = _cars[i];

			// The screen speed is read fresh every frame, so cars keep their true speed
			// relative to the road while the road keeps accelerating
			car.Position.Y += ScreenSpeedOf(car.Speed, car.Oncoming) * step;

			if (car.Position.Y - CarPainter.HalfLength > screenBottom)
			{
				_cars.RemoveAt(i);
			}
			else
			{
				_cars[i] = car;
			}
		}

		for (int lane = 0; lane < _road.LaneCount; lane++)
		{
			TrySpawn(lane);
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (Car car in _cars)
		{
			CarPainter.Draw(this, car.Position, car.Oncoming ? Mathf.Pi : 0.0f, car.Colors);
		}
	}

	// Picks the gap to the next car in the lane and stores it. The gap is a time gap turned into a distance,
	// so the cars keep their rhythm as the player gets faster. Never shorter than MinGap.
	private float NextGap(int lane)
	{
		float time = Mathf.Lerp(MinGapTime, MaxGapTime, _random.NextSingle());
		float speed = ScreenSpeedOf(_random.NextSingle() < 0.5f ? MinTrafficSpeed : MaxTrafficSpeed, _road.IsOncoming(lane));
		_laneGap[lane] = Mathf.Max(speed * time, MinGap);
		return _laneGap[lane];
	}

	// How fast a car moves down the screen. The player's own speed (the road's scroll speed)
	// carries every car downward; a car's own speed either adds to that (oncoming) or works against it.
	private float ScreenSpeedOf(float speed, bool oncoming)
	{
		return oncoming ? _road.ScrollSpeed + speed : _road.ScrollSpeed - speed;
	}

	// True if no car in the lanes right next to "lane" is close to "spot" vertically
	private bool IsSideClear(int lane, Vector2 spot)
	{
		foreach (Car car in _cars)
		{
			if (Mathf.Abs(car.Lane - lane) == 1 && Mathf.Abs(car.Position.Y - spot.Y) < SideClearance)
			{
				return false;
			}
		}

		return true;
	}

	private Car MakeCar(int lane, Vector2 position)
	{
		bool oncoming = _road.IsOncoming(lane);
		float speed = Mathf.Lerp(MinTrafficSpeed, MaxTrafficSpeed, _random.NextSingle());

		return new Car
		{
			Lane = lane,
			Position = position,
			Oncoming = oncoming,
			Speed = speed,
			Colors = CarPainter.RandomPalette(_random),
		};
	}

	// Adds a car at the top of the lane if the last car in it has moved far enough down
	// and the lanes next to it are free there.
	private void TrySpawn(int lane)
	{
		// Find the car closest to the top of the screen in this lane
		float topmost = float.PositiveInfinity;
		foreach (Car car in _cars)
		{
			if (car.Lane == lane && car.Position.Y < topmost)
			{
				topmost = car.Position.Y;
			}
		}

		Vector2 spot = new Vector2(_road.LaneCenterX(lane), -CarPainter.HalfLength - 24.0f);

		// The last car in the lane has to have moved far enough down first
		if (topmost < spot.Y + _laneGap[lane])
		{
			return;
		}

		// Leave a way around the new car: no car in the lanes beside it at the same spot
		if (!IsSideClear(lane, spot))
		{
			return;
		}

		NextGap(lane);
		_cars.Add(MakeCar(lane, spot));
	}
}
