using Godot;

// The panel shown after a crash. It keeps working while the rest of the game is paused,
// and fades in with a short pop animation.
public partial class GameOver : CanvasLayer
{
	[Signal] public delegate void RestartEventHandler();
	[Signal] public delegate void MenuEventHandler();

	private Control _root;
	private Control _panel;
	private Label _scoreLabel;
	private Label _bestLabel;
	private Label _newBestLabel;
	private Tween _newBestPunch;
	private Button _restartButton;

	public override void _Ready()
	{
		_root = GetNode<Control>("Root");
		_panel = GetNode<Control>("Root/Panel");
		const string layout = "Root/Panel/Margin/Layout/";
		_scoreLabel = GetNode<Label>(layout + "Stats/ScoreBox/ScoreValue");
		_bestLabel = GetNode<Label>(layout + "Stats/BestBox/BestValue");
		_newBestLabel = GetNode<Label>(layout + "NewBest");
		_restartButton = GetNode<Button>(layout + "Buttons/Restart");
		GetNode<Button>(layout + "Buttons/Menu").Pressed += OnMenuPressed;
		_restartButton.Pressed += OnRestartPressed;
	}

	public void Open(int score, bool isNewBest)
	{
		_scoreLabel.Text = score.ToString();
		_bestLabel.Text = Save.BestScore.ToString();
		_newBestLabel.Visible = isNewBest;
		Visible = true;

		// Fade in and pop the panel into place
		_panel.PivotOffset = _panel.Size / 2.0f;
		Tween fade = CreateTween();
		fade.TweenProperty(_root, "modulate:a", 1.0f, 0.25f).From(0.0f);
		Tween pop = CreateTween();
		pop.TweenProperty(_panel, "scale", Vector2.One, 0.3f).From(new Vector2(0.88f, 0.88f))
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

		// A new record makes the badge pulse a few times
		_newBestPunch?.Kill();
		_newBestLabel.Scale = Vector2.One;
		if (isNewBest)
		{
			_newBestLabel.PivotOffset = _newBestLabel.Size / 2.0f;
			_newBestPunch = CreateTween();
			_newBestPunch.SetLoops(3);
			_newBestPunch.TweenProperty(_newBestLabel, "scale", new Vector2(1.14f, 1.14f), 0.28f)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			_newBestPunch.TweenProperty(_newBestLabel, "scale", Vector2.One, 0.28f)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		}

		_restartButton.GrabFocus();
	}

	// The buttons have the focus, so they also work with the keyboard (Enter, arrow keys)
	private void OnRestartPressed()
	{
		EmitSignal(SignalName.Restart);
	}

	private void OnMenuPressed()
	{
		EmitSignal(SignalName.Menu);
	}
}
