using Godot;

// The main menu. Behind the panel an empty road with traffic drives by,
// so the background moves while the player decides what to do.
public partial class Menu : Node2D
{
	public override void _Ready()
	{
		Road road = GetNode<Road>("Road");

		// The road behind the menu keeps a steady speed
		road.SpeedGain = 0.0f;
		GetNode<Cars>("Cars").Setup(road);

		const string layout = "UI/Root/Panel/Margin/Layout/";
		GetNode<Label>(layout + "Best").Text = $"BEST  {Save.BestScore}";

		Button play = GetNode<Button>(layout + "Play");
		play.Pressed += OnPlayPressed;

		// Play has the focus, so Enter starts the game
		play.GrabFocus();
		GetNode<Button>(layout + "Quit").Pressed += OnQuitPressed;

		// Fade the whole menu in and pop the panel into place
		Control root = GetNode<Control>("UI/Root");
		Control panel = GetNode<Control>("UI/Root/Panel");
		panel.PivotOffset = panel.Size / 2.0f;
		Tween fade = CreateTween();
		fade.TweenProperty(root, "modulate:a", 1.0f, 0.3f).From(0.0f);
		Tween pop = CreateTween();
		pop.TweenProperty(panel, "scale", Vector2.One, 0.35f).From(new Vector2(0.92f, 0.92f))
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private void OnPlayPressed()
	{
		GetTree().ChangeSceneToFile("res://main.tscn");
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
