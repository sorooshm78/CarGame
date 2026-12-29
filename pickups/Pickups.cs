using System;
using System.Collections.Generic;
using Godot;

// The pickups lying on the road. Each one is a glowing orb that grants one charge
// of the ghost ability when the player drives over it. The orbs scroll down with
// the road, exactly like the traffic, and are removed when they leave the screen.
// The node's origin is the top-left corner of the screen, the same as the road's.
public partial class Pickups : Node2D
{
	// Shortest and longest time (seconds) between two pickups appearing
	[Export] public float MinSpawnTime { get; set; } = 9.0f;
	[Export] public float MaxSpawnTime { get; set; } = 16.0f;

	// The first pickup shows up after this many seconds, so the player learns the
	// basic game before the ability enters the picture
	[Export] public float FirstSpawnTime { get; set; } = 6.0f;

	// An orb only appears where no traffic is within this distance (pixels) along the
	// road, in its own lane and the lanes next to it, so it is never hidden under a car
	// or boxed in. If no lane is clear, the orb waits and tries again next frame.
	[Export] public float ClearZone { get; set; } = 200.0f;

	// Radius of the orb (pixels). Collecting needs the car's box to touch this circle.
	[Export] public float Radius { get; set; } = 18.0f;

	// How long the orb pulses (seconds) and how much the glow breathes
	private const float PulsePeriod = 1.2f;
	private const float PulseAmount = 0.18f;

	private static readonly Color OrbColor = new Color(0.45f, 0.80f, 1.00f);
	private static readonly Color CoreColor = new Color(0.90f, 0.98f, 1.00f);
	private static readonly Color GlowColor = new Color(0.45f, 0.80f, 1.00f, 0.28f);
	private static readonly Color RingColor = new Color(1.0f, 1.0f, 1.0f, 0.75f);

	private readonly List<Orb> _orbs = new List<Orb>();
	private readonly Random _random = new Random();
	private Road _road;
	private Cars _cars;
	private float _timeToNext;
	private float _pulse;

	// Center of one orb, in the parent's coordinates
	private struct Orb
	{
		public Vector2 Position;
	}

	// Number of orbs currently on the road
	public int OrbCount => _orbs.Count;

	// Has to be called once by the scene that owns the road, before the first frame.
	// Needs the traffic so orbs can be kept out from under the cars.
	public void Setup(Road road, Cars cars)
	{
		_road = road;
		_cars = cars;
		_timeToNext = FirstSpawnTime;
	}

	// Removes and returns the orb the car at "position" touches, or false if it touches none.
	// Call this once per frame after moving; it consumes the orb so it can be granted once.
	public bool TryCollect(Vector2 position, Vector2 size)
	{
		Rect2 box = new Rect2(position - size / 2.0f, size);
		for (int i = 0; i < _orbs.Count; i++)
		{
			if (box.Intersects(new Rect2(_orbs[i].Position - Vector2.One * Radius, Vector2.One * Radius * 2.0f)))
			{
				_orbs.RemoveAt(i);
				return true;
			}
		}

		return false;
	}

	public override void _Process(double delta)
	{
		float step = (float)delta;
		float screenBottom = GetViewportRect().Size.Y;

		// Orbs sit on the road, so they slide down at the road's scroll speed
		for (int i = _orbs.Count - 1; i >= 0; i--)
		{
			Orb orb = _orbs[i];
			orb.Position.Y += _road.ScrollSpeed * step;
			if (orb.Position.Y - Radius > screenBottom)
			{
				_orbs.RemoveAt(i);
			}
			else
			{
				_orbs[i] = orb;
			}
		}

		_timeToNext -= step;
		if (_timeToNext <= 0.0f && TrySpawn())
		{
			_timeToNext = Mathf.Lerp(MinSpawnTime, MaxSpawnTime, _random.NextSingle());
		}

		_pulse = Mathf.PosMod(_pulse + step, PulsePeriod);
		QueueRedraw();
	}

	// Places a new orb at the top of a lane, above the screen so it slides in.
	// Tries a few lanes and only takes one that is clear of traffic; returns false
	// if none is, in which case the caller tries again next frame.
	private bool TrySpawn()
	{
		Vector2[] traffic = _cars.TrafficPositions();
		for (int attempt = 0; attempt < 8; attempt++)
		{
			int lane = _random.Next(_road.LaneCount);
			if (IsClear(lane, traffic))
			{
				_orbs.Add(new Orb { Position = new Vector2(_road.LaneCenterX(lane), -Radius * 2.0f) });
				return true;
			}
		}

		return false;
	}

	// True if no traffic car is within ClearZone of the top of the screen in this lane
	// or the lanes right next to it. Cars are checked where they will be once they
	// have scrolled down to the orb, so an orb never gets run over from behind.
	private bool IsClear(int lane, Vector2[] traffic)
	{
		float x = _road.LaneCenterX(lane);
		foreach (Vector2 car in traffic)
		{
			// Same lane or a neighbouring one
			if (Mathf.Abs(car.X - x) > _road.LaneWidth * 1.5f)
			{
				continue;
			}

			// Near the spawn spot now, or close enough that it is about to arrive there
			if (car.Y < ClearZone)
			{
				return false;
			}
		}

		return true;
	}

	public override void _Draw()
	{
		// The glow breathes with the pulse; the core stays solid so it reads on any lane
		float breath = 1.0f + Mathf.Sin(_pulse / PulsePeriod * Mathf.Tau) * PulseAmount;

		foreach (Orb orb in _orbs)
		{
			DrawCircle(orb.Position, Radius * 1.9f * breath, GlowColor);
			DrawCircle(orb.Position, Radius * breath, OrbColor);
			DrawCircle(orb.Position, Radius * 0.45f, CoreColor);

			// A thin ring so the orb reads as a collectible rather than a light on the road
			DrawArc(orb.Position, Radius * breath, 0.0f, Mathf.Tau, 32, RingColor, 2.0f);
		}
	}
}
