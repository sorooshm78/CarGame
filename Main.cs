using Godot;

public partial class Main : Node2D
{
	// Movement speed of the car (pixels per second)
	[Export] public float Speed { get; set; } = 400.0f;

	// Gap between the car and the bottom edge of the screen (pixels)
	[Export] public float BottomMargin { get; set; } = 20.0f;

	private Car _car;
	private Road _road;

	public override void _Ready()
	{
		_car = GetNode<Car>("Player");
		_road = GetNode<Road>("Road");

		// Place the car in the middle of the rightmost lane (its own direction),
		// near the bottom of the screen
		float startX = _road.LaneCenterX(_road.LaneCount - 1) - Car.CarWidth / 2.0f;
		float startY = GetViewportRect().Size.Y - Car.CarHeight - BottomMargin;
		_car.Position = new Vector2(startX, startY);
	}

	public override void _Process(double delta)
	{
		// ui_left, ui_right, ui_up and ui_down are built-in Godot actions
		// bound to the arrow keys.
		// GetVector returns the pressed direction: X is -1 for left and +1 for right,
		// Y is -1 for up (forward) and +1 for down (backward).
		// Its length is never more than 1, so moving diagonally is not faster.
		Vector2 direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");

		Vector2 pos = _car.Position + direction * Speed * (float)delta;

		// Keep the car on the road (left/right)
		float minX = _road.LeftEdge;
		float maxX = Mathf.Max(minX, _road.RightEdge - Car.CarWidth);
		pos.X = Mathf.Clamp(pos.X, minX, maxX);

		// Keep the car on the screen (forward/backward),
		// leaving the gap at the bottom edge
		float maxY = Mathf.Max(0.0f, GetViewportRect().Size.Y - Car.CarHeight - BottomMargin);
		pos.Y = Mathf.Clamp(pos.Y, 0.0f, maxY);

		_car.Position = pos;
	}
}
