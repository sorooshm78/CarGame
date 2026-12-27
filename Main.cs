using Godot;

// The main scene of the game. It puts the road and the player together:
// it decides where the player starts and which area the player may drive in.
public partial class Main : Node2D
{
	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	private Player _player;
	private Road _road;

	public override void _Ready()
	{
		_player = GetNode<Player>("Player");
		_road = GetNode<Road>("Road");

		// The road follows the window size, so the driving area has to follow it too
		GetViewport().SizeChanged += UpdatePlayerBounds;
		UpdatePlayerBounds();

		// Start in the middle of the rightmost lane (the player's own direction),
		// as far back as the driving area allows
		float startX = _road.LaneCenterX(_road.LaneCount - 1);
		float startY = _player.MovementBounds.End.Y - Player.Size.Y / 2.0f;
		_player.Position = new Vector2(startX, startY);
	}

	// The player may drive on the asphalt, from the top of the screen
	// down to BottomMargin above the bottom edge
	private void UpdatePlayerBounds()
	{
		float height = GetViewportRect().Size.Y - BottomMargin;
		_player.MovementBounds = new Rect2(_road.LeftEdge, 0.0f, _road.RoadWidth, height);
	}
}
