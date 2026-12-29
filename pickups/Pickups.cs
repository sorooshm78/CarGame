using System;
using System.Collections.Generic;
using Godot;

// The pickups lying on the road. Each one is a glowing orb that grants one charge
// of one ability (see Ability.cs) when the player drives over it; its color tells
// which one. The orbs scroll down with the road, exactly like the traffic, and are
// removed when they leave the screen.
// The node's origin is the top-left corner of the screen, the same as the road's.
public partial class Pickups : Node2D
{
	// Shortest and longest time (seconds) between two pickups appearing
	[Export] public float MinSpawnTime { get; set; } = 9.0f;
	[Export] public float MaxSpawnTime { get; set; } = 16.0f;

	// The first pickup shows up after this many seconds, so the player learns the
	// basic game before abilities enter the picture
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

	private static readonly Color RingColor = new Color(1.0f, 1.0f, 1.0f, 0.75f);

	private readonly List<Orb> _orbs = new List<Orb>();
	private readonly Random _random = new Random();
	private Road _road;
	private Cars _cars;
	private float _timeToNext;
	private float _pulse;

	// One orb on the road: where it is and which ability it grants
	public struct Orb
	{
		public Vector2 Position;
		public Ability Ability;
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

	// Removes the orb the car at "position" touches and returns the ability it granted.
	// Returns false if the car touches none. Call this once per frame after moving.
	public bool TryCollect(Vector2 position, Vector2 size, out Ability ability)
	{
		ability = default;
		Rect2 box = new Rect2(position - size / 2.0f, size);
		for (int i = 0; i < _orbs.Count; i++)
		{
			if (box.Intersects(new Rect2(_orbs[i].Position - Vector2.One * Radius, Vector2.One * Radius * 2.0f)))
			{
				ability = _orbs[i].Ability;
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
			orb.Position.Y += _road.EffectiveScrollSpeed * step;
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

	// Places a new orb of a random ability at the top of a lane, above the screen so
	// it slides in. Tries a few lanes and only takes one that is clear of traffic;
	// returns false if none is, in which case the caller tries again next frame.
	private bool TrySpawn()
	{
		Vector2[] traffic = _cars.TrafficPositions();
		for (int attempt = 0; attempt < 8; attempt++)
		{
			int lane = _random.Next(_road.LaneCount);
			if (IsClear(lane, traffic))
			{
				_orbs.Add(new Orb
				{
					Position = new Vector2(_road.LaneCenterX(lane), -Radius * 2.0f),
					Ability = AbilityInfo.Random(_random),
				});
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
			Color color = AbilityInfo.Color(orb.Ability);
			Color glow = new Color(color, 0.28f);
			Color core = color.Lightened(0.75f);

			DrawCircle(orb.Position, Radius * 1.9f * breath, glow);
			DrawCircle(orb.Position, Radius * breath, color);
			DrawCircle(orb.Position, Radius * 0.45f, core);

			// A thin ring so the orb reads as a collectible rather than a light on the road
			DrawArc(orb.Position, Radius * breath, 0.0f, Mathf.Tau, 32, RingColor, 2.0f);
		}
	}
}
