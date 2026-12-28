using Godot;

// The main scene of the game. It puts the road, the traffic, the player and the score together:
// it decides where the player starts, which area the player may drive in,
// shows the score on screen and ends the game when the player crashes into another car.
public partial class Main : Node2D
{
	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	private Player _player;
	private Road _road;
	private Cars _cars;
	private Score _score;
	private GameOver _gameOver;
	private bool _crashed;

	// True once the player has crashed; the game is paused from then on
	public bool IsCrashed => _crashed;

	public override void _Ready()
	{
		_player = GetNode<Player>("Player");
		_road = GetNode<Road>("Road");
		_cars = GetNode<Cars>("Cars");
		_score = GetNode<Score>("Score");
		_gameOver = GetNode<GameOver>("GameOver");

		// The road follows the window size, so the driving area has to follow it too
		GetViewport().SizeChanged += UpdatePlayerBounds;
		UpdatePlayerBounds();

		// Start in the middle of the rightmost lane (the player's own direction),
		// as far back as the driving area allows
		float startX = _road.LaneCenterX(_road.LaneCount - 1);
		float startY = _player.MovementBounds.End.Y - Player.Size.Y / 2.0f;
		_player.Position = new Vector2(startX, startY);

		_cars.Setup(_road);
		_gameOver.Restart += Restart;
	}

	public override void _Process(double delta)
	{
		if (_crashed)
		{
			return;
		}

		// Every pixel driven forward is one point
		_score.ShowScore((int)_road.DistanceDriven);

		// Crashing into another car ends the game
		if (_cars.Hits(_player.Position, Player.Size))
		{
			_crashed = true;
			_player.QueueRedraw();
			_score.ShowScore((int)_road.DistanceDriven);
			GetTree().Paused = true;
			_gameOver.Open((int)_road.DistanceDriven);
		}
	}

	// Loads the main scene again, which puts everything back to how it was at the start
	private void Restart()
	{
		GetTree().Paused = false;
		GetTree().ReloadCurrentScene();
	}

	// The player may drive on the asphalt, from the top of the screen
	// down to BottomMargin above the bottom edge
	private void UpdatePlayerBounds()
	{
		float height = GetViewportRect().Size.Y - BottomMargin;
		_player.MovementBounds = new Rect2(_road.LeftEdge, 0.0f, _road.RoadWidth, height);
	}
}
