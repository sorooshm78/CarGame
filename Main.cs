using Godot;

// The main scene of the game. It puts the road, the traffic, the player and the score together:
// it decides where the player starts, which area the player may drive in,
// shows the score on screen and ends the game when the player crashes into another car.
// Esc opens the pause menu while driving. Ghost orbs on the road grant one charge of
// the ghost ability, which Shift activates: the car turns semi-transparent and
// passes through traffic for GhostDuration seconds.
public partial class Main : Node2D
{
	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	// How long the ghost ability lasts once activated (seconds)
	[Export] public float GhostDuration { get; set; } = 4.0f;

	private Player _player;
	private Road _road;
	private Cars _cars;
	private Pickups _pickups;
	private Score _score;
	private GameOver _gameOver;
	private Pause _pause;
	private bool _crashed;

	// Ghost ability: one charge can be held; while it runs, the timer counts down
	private bool _ghostCharge;
	private float _ghostTimer;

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

		// Every pixel driven forward is one point
		_score.ShowScore((int)_road.DistanceDriven);

		// Driving over a ghost orb grants a charge (if none is held)
		if (!_ghostCharge && _ghostTimer <= 0.0f && _pickups.TryCollect(_player.Position, Player.Size))
		{
			_ghostCharge = true;
			_score.ShowGhostReady();
		}

		// The ghost ability runs down and the car turns solid again when it ends
		if (_ghostTimer > 0.0f)
		{
			_ghostTimer = Mathf.Max(0.0f, _ghostTimer - (float)delta);
			_score.ShowGhostActive(_ghostTimer / GhostDuration);
			if (_ghostTimer <= 0.0f)
			{
				_player.SetGhost(false);
				_score.ShowGhostEmpty();
			}
		}

		// Crashing into another car ends the game, unless the car is a ghost
		if (!_player.IsGhost && _cars.Hits(_player.Position, Player.Size))
		{
			_crashed = true;
			int score = (int)_road.DistanceDriven;
			bool isNewBest = Save.Record(score);
			_score.ShowBest(Save.BestScore);
			GetTree().Paused = true;
			_gameOver.Open(score, isNewBest);
		}
	}

	// Esc pauses the game while driving. Main only receives input while the tree is
	// unpaused, so this can only open the menu; the pause menu itself (which keeps
	// processing while paused) handles Esc again to resume. Shift activates the
	// ghost ability when a charge is held.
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
		else if (@event.IsActionPressed("use_ghost") && _ghostCharge && _ghostTimer <= 0.0f)
		{
			_ghostCharge = false;
			_ghostTimer = GhostDuration;
			_player.SetGhost(true);
			_score.ShowGhostStarted();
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
