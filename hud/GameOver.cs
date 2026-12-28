using Godot;

// The panel shown after a crash. It keeps working while the rest of the game is paused.
public partial class GameOver : CanvasLayer
{
	[Signal] public delegate void RestartEventHandler();

	private Label _scoreLabel;
	private Button _restartButton;

	public override void _Ready()
	{
		_scoreLabel = GetNode<Label>("Panel/Margin/Layout/Score");
		_restartButton = GetNode<Button>("Panel/Margin/Layout/Restart");
		_restartButton.Pressed += OnRestartPressed;
	}

	public void Open(int score)
	{
		_scoreLabel.Text = $"Score  {score}";
		Visible = true;
		_restartButton.GrabFocus();
	}

	// Restart also works with the Enter key, because the button has the focus
	private void OnRestartPressed()
	{
		EmitSignal(SignalName.Restart);
	}
}
