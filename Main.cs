using Godot;

// The main scene of the game. It puts the road, the traffic, the player and the score together:
// it decides where the player starts, which area the player may drive in,
// shows the score on screen and ends the game when the player crashes into another car.
// Esc opens the pause menu while driving.
// Orbs on the road each grant one charge of one ability (see Ability.cs); one charge can
// be held at a time and Shift activates it. Main owns the whole ability engine:
// timed effects (ghost, slow-mo, turbo, shrink), instant ones (shockwave) and the shield.
public partial class Main : Node2D
{
	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	// How long each timed ability lasts once activated (seconds)
	[Export] public float GhostDuration { get; set; } = 4.0f;
	[Export] public float SlowMoDuration { get; set; } = 4.0f;
	[Export] public float TurboDuration { get; set; } = 3.0f;
	[Export] public float ShrinkDuration { get; set; } = 5.0f;

	// How much the road slows down during slow-mo, and speeds up during turbo (multipliers)
	[Export] public float SlowMoMultiplier { get; set; } = 0.5f;
	[Export] public float TurboMultiplier { get; set; } = 1.6f;

	// Points are multiplied by this while turbo is active
	[Export] public float TurboScoreMultiplier { get; set; } = 2.0f;

	// Radius (pixels) around the car that the shockwave clears of traffic
	[Export] public float ShockwaveRadius { get; set; } = 250.0f;

	private Player _player;
	private Road _road;
	private Cars _cars;
	private Pickups _pickups;
	private Score _score;
	private GameOver _gameOver;
	private Pause _pause;
	private bool _crashed;

	// The ability charge the player is holding (null = none). A new pickup replaces it.
	private Ability? _held;

	// The timed ability currently running and how long it has left
	private Ability? _active;
	private float _timer;

	// The score is kept separately from the distance so turbo can multiply it
	private int _points;
	private float _lastDistance;

	// True once the player has crashed; the game is paused from then on
	public bool IsCrashed => _crashed;

	public override void _Ready()
	{
		_player = GetNode<Player>("Player");
		_road = GetNode<Road>("Road");
		_cars = GetNode<Cars>("Cars");
		_pickups = GetNode<Pickups>("Pickups");
		_score = GetNode<Score>("Score");
		_gameOver = GetNode<GameOver>("GameOver");
		_pause = GetNode<Pause>("Pause");

		// The road follows the window size, so the driving area has to follow it too
		GetViewport().SizeChanged += UpdatePlayerBounds;
		UpdatePlayerBounds();

		// Start in the middle of the rightmost lane (the player's own direction),
		// as far back as the driving area allows
		float startX = _road.LaneCenterX(_road.LaneCount - 1);
		float startY = _player.MovementBounds.End.Y - Player.Size.Y / 2.0f;
		_player.Position = new Vector2(startX, startY);

		_cars.Setup(_road);
		_pickups.Setup(_road, _cars);
		_lastDistance = _road.DistanceDriven;
		_score.ShowBest(Save.BestScore);
		_gameOver.Restart += Restart;
		_gameOver.Menu += OpenMenu;
		_pause.Resume += OnResume;
		_pause.Restart += Restart;
		_pause.Menu += OpenMenu;
	}

	public override void _Process(double delta)
	{
		if (_crashed)
		{
			return;
		}

		// Every pixel driven forward is one point, doubled while turbo is running
		float travelled = _road.DistanceDriven - _lastDistance;
		_lastDistance = _road.DistanceDriven;
		_points += (int)(travelled * (_active == Ability.Turbo ? TurboScoreMultiplier : 1.0f));
		_score.ShowScore(_points);

		// Driving over an orb grants its ability. A new pickup replaces the held charge,
		// but never interrupts an ability that is currently running.
		if (_pickups.TryCollect(_player.Position, _player.CurrentSize, out Ability picked))
		{
			_held = picked;
			_score.ShowAbilityReady(picked);
		}

		// Timed abilities run down; each one applies its effect while it lasts
		if (_active.HasValue)
		{
			_timer = Mathf.Max(0.0f, _timer - (float)delta);
			_score.ShowAbilityActive(_timer / DurationOf(_active.Value));
			if (_timer <= 0.0f)
			{
				EndActive();
			}
		}

		// Crashing into another car ends the game, unless the car is a ghost.
		// A shield absorbs the crash instead: the car that was hit is destroyed
		// and the shield is spent.
		if (!_player.IsGhost && _cars.Hits(_player.Position, _player.CurrentSize))
		{
			if (_player.IsShielded)
			{
				_cars.RemoveNearest(_player.Position);
				_player.SetShield(false);
				_score.ShowAbilitySpent();
			}
			else
			{
				_crashed = true;
				bool isNewBest = Save.Record(_points);
				_score.ShowBest(Save.BestScore);
				GetTree().Paused = true;
				_gameOver.Open(_points, isNewBest);
			}
		}
		}

		// How long a timed ability lasts
		private float DurationOf(Ability ability) => ability switch
		{
			Ability.Ghost => GhostDuration,
			Ability.SlowMo => SlowMoDuration,
			Ability.Turbo => TurboDuration,
			Ability.Shrink => ShrinkDuration,
			_ => 0.0f,
		};

		// Starts the held ability. What happens depends on its kind.
		private void Activate(Ability ability)
			{
				_held = null;

			switch (AbilityInfo.Behavior(ability))
			{
				case AbilityInfo.Kind.Shield:
					// No timer: the shield waits until it has absorbed one crash
					_player.SetShield(true);
					_score.ShowAbilityStarted();
					break;

				case AbilityInfo.Kind.Instant:
					// Fires once. The shockwave clears the road around the car.
					_cars.ClearAround(_player.Position, ShockwaveRadius);
					_score.ShowAbilitySpent();
					break;

				default:
					// Timed: only one timed ability at a time, so end the previous one cleanly
					EndActive();
					_active = ability;
					_timer = DurationOf(ability);
					ApplyTimedEffect(ability, true);
					_score.ShowAbilityStarted();
					break;
			}
		}

		// Turns a timed ability's effect on or off
		private void ApplyTimedEffect(Ability ability, bool on)
		{
			switch (ability)
			{
				case Ability.Ghost:
					_player.SetGhost(on);
					break;
				case Ability.SlowMo:
					_road.SpeedMultiplier = on ? SlowMoMultiplier : 1.0f;
					break;
				case Ability.Turbo:
					_road.SpeedMultiplier = on ? TurboMultiplier : 1.0f;
					break;
				case Ability.Shrink:
					_player.SetShrunk(on);
					break;
			}
		}

		// Ends the running timed ability and removes its effect
		private void EndActive()
		{
			if (!_active.HasValue)
			{
				return;
			}

			ApplyTimedEffect(_active.Value, false);
			_active = null;
			_timer = 0.0f;
			_score.ShowAbilitySpent();
		}

		// Esc pauses the game while driving. Main only receives input while the tree is
		// unpaused, so this can only open the menu; the pause menu itself (which keeps
		// processing while paused) handles Esc again to resume. Shift activates the
		// held ability.
		public override void _Input(InputEvent @event)
		{
			if (_crashed)
			{
				return;
			}

			if (@event.IsActionPressed("ui_cancel"))
			{
				GetTree().Paused = true;
				_pause.Open();
			}
			else if (@event.IsActionPressed("use_ability") && _held.HasValue)
			{
				Activate(_held.Value);
			}
		}

		// Goes back to the main menu
		private void OpenMenu()
		{
			GetTree().Paused = false;
			GetTree().ChangeSceneToFile("res://menu/menu.tscn");
		}

		// Loads the main scene again, which puts everything back to how it was at the start
		private void Restart()
		{
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}

		// Closes the pause menu and keeps driving
		private void OnResume()
		{
			_pause.Close();
			GetTree().Paused = false;
		}

		// The player may drive on the asphalt, from the top of the screen
		// down to BottomMargin above the bottom edge
		private void UpdatePlayerBounds()
		{
			float height = GetViewportRect().Size.Y - BottomMargin;
			_player.MovementBounds = new Rect2(_road.LeftEdge, 0.0f, _road.RoadWidth, height);
		}
	}
