using System;
using System.Collections.Generic;
using Godot;

// The other cars on the road. They all drive the same way as the player, in their own lanes,
// and never change lanes. They are slower than the player, so they slide down the screen.
// Cars enter at the top of the screen and are removed when they have left it at the bottom.
// A new car is only placed when the lanes next to it are free at that spot, so there is always a way through.
// Traffic starts sparse and gets denser the further the player has driven (see DensityRamp).
// The node's origin is the top-left corner of the screen, the same as the road's.
public partial class Cars : Node2D
{
	// Slowest and fastest speed of a traffic car on the road (pixels per second), independent of the player
	[Export] public float MinTrafficSpeed { get; set; } = 120.0f;
	[Export] public float MaxTrafficSpeed { get; set; } = 220.0f;

	// Shortest and longest time (seconds) between two cars in the same lane passing one spot
	// once the traffic has reached its full density
	[Export] public float MinGapTime { get; set; } = 2.6f;
	[Export] public float MaxGapTime { get; set; } = 5.2f;

	// How sparse the traffic is at the very start, as a multiple of the gap times above.
	// 3 means the first cars are three times as far apart as they end up.
	[Export] public float StartGapScale { get; set; } = 3.0f;

	// Distance (pixels) over which the traffic goes from its starting sparseness to full density.
	// At half this distance the gap is about 60% of the way to its final value.
	[Export] public float DensityRampDistance { get; set; } = 20000.0f;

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
		// Speed of the car on the road (pixels per second)
		public float Speed;
		public CarColors Colors;
	}

	// How far the gap times are still stretched at the current distance: StartGapScale at
	// the start, easing down to 1 (full density). Exponential so the change is felt early
	// and settles smoothly instead of snapping at the end.
	private float GapScale => 1.0f + (StartGapScale - 1.0f) * Mathf.Exp(-_road.DistanceDriven / DensityRampDistance);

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

	// Removes the traffic car whose center is closest to "position". Used by the shield
	// ability, which destroys the one car it collided with. Returns false if no car is on the road.
	public bool RemoveNearest(Vector2 position)
	{
		int best = -1;
		float bestDistance = float.PositiveInfinity;
		for (int i = 0; i < _cars.Count; i++)
		{
			float distance = (_cars[i].Position - position).LengthSquared();
			if (distance < bestDistance)
			{
				bestDistance = distance;
				best = i;
			}
		}

		if (best < 0)
		{
			return false;
		}

		_cars.RemoveAt(best);
		return true;
	}

	// Removes every traffic car whose center lies within "radius" of "center".
	// Returns how many were removed. Used by the shockwave ability.
	public int ClearAround(Vector2 center, float radius)
	{
		int removed = 0;
		float radiusSquared = radius * radius;
		for (int i = _cars.Count - 1; i >= 0; i--)
		{
			if ((_cars[i].Position - center).LengthSquared() <= radiusSquared)
			{
				_cars.RemoveAt(i);
				removed++;
			}
		}

		return removed;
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

		// Sort by lane, then top to bottom, so every car's leader (the car ahead in
		// its lane) is simply the previous entry with the same lane number.
		_cars.Sort((a, b) => a.Lane != b.Lane ? a.Lane.CompareTo(b.Lane) : a.Position.Y.CompareTo(b.Position.Y));

		Car leader = default;
		bool hasLeader = false;
		for (int i = 0; i < _cars.Count; i++)
		{
			Car car = _cars[i];

			// The leader is only valid within the same lane
			hasLeader = hasLeader && leader.Lane == car.Lane;

			// The screen speed is read fresh every frame, so cars keep their true speed
			// relative to the road while the road keeps accelerating
			float speed = ScreenSpeedOf(car.Speed);

			// Car following: a car never drives through the car ahead of it. When it has
			// closed to within MinGap it matches the leader's screen speed, and it is
			// clamped so a big frame step can never push it past.
			if (hasLeader)
			{
				float gap = car.Position.Y - leader.Position.Y;
				if (gap < MinGap)
				{
					speed = Mathf.Min(speed, ScreenSpeedOf(leader.Speed));
					car.Position.Y = leader.Position.Y + MinGap;
				}
			}

			car.Position.Y += speed * step;
			_cars[i] = car;
			leader = car;
			hasLeader = true;
		}

		// Remove cars that have left the screen at the bottom
		for (int i = _cars.Count - 1; i >= 0; i--)
		{
			if (_cars[i].Position.Y - CarPainter.HalfLength > screenBottom)
			{
				_cars.RemoveAt(i);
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
			CarPainter.Draw(this, car.Position, 0.0f, car.Colors);
		}
	}

	// Picks the gap to the next car in the lane and stores it. The gap is a time gap turned into a distance,
	// so the cars keep their rhythm as the player gets faster. Never shorter than MinGap.
	private float NextGap(int lane)
	{
		float time = Mathf.Lerp(MinGapTime, MaxGapTime, _random.NextSingle()) * GapScale;
		float speed = ScreenSpeedOf(_random.NextSingle() < 0.5f ? MinTrafficSpeed : MaxTrafficSpeed);
		_laneGap[lane] = Mathf.Max(speed * time, MinGap);
		return _laneGap[lane];
	}

	// How fast a car moves down the screen. The player's own speed (the road's scroll speed)
	// carries every car downward; a car's own speed works against it, as all cars drive
	// the same way as the player. Always positive: traffic is slower than the player.
	// The whole result is scaled by the road's speed multiplier, so the traffic slows down
	// and speeds up together with the road during slow-mo and turbo.
	private float ScreenSpeedOf(float speed)
	{
		return (_road.ScrollSpeed - speed) * _road.SpeedMultiplier;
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
		float speed = Mathf.Lerp(MinTrafficSpeed, MaxTrafficSpeed, _random.NextSingle());

		return new Car
		{
			Lane = lane,
			Position = position,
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
