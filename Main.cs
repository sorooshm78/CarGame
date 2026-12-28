using Godot;

// The main scene of the game. It puts the road, the player and the score together:
// it decides where the player starts, which area the player may drive in
// and shows the score on screen.
public partial class Main : Node2D
{
	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	private Player _player;
	private Road _road;
	private Score _score;

	public override void _Ready()
	{
		_player = GetNode<Player>("Player");
		_road = GetNode<Road>("Road");
		_score = GetNode<Score>("Score");

		// The road follows the window size, so the driving area has to follow it too
		GetViewport().SizeChanged += UpdatePlayerBounds;
		UpdatePlayerBounds();

		// Start in the middle of the rightmost lane (the player's own direction),
		// as far back as the driving area allows
		float startX = _road.LaneCenterX(_road.LaneCount - 1);
		float startY = _player.MovementBounds.End.Y - Player.Size.Y / 2.0f;
		_player.Position = new Vector2(startX, startY);
	}

	public override void _Process(double delta)
	{
		// Every pixel driven forward is one point
		_score.ShowScore((int)_road.DistanceDriven);
	}

	// The player may drive on the asphalt, from the top of the screen
	// down to BottomMargin above the bottom edge
	private void UpdatePlayerBounds()
	{
		float height = GetViewportRect().Size.Y - BottomMargin;
		_player.MovementBounds = new Rect2(_road.LeftEdge, 0.0f, _road.RoadWidth, height);
	}
}
