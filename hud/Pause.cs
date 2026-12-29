using Godot;

// The pause menu. It keeps working while the rest of the game is frozen;
// Esc resumes just like the Resume button.
public partial class Pause : CanvasLayer
{
	[Signal] public delegate void ResumeEventHandler();
	[Signal] public delegate void RestartEventHandler();
	[Signal] public delegate void MenuEventHandler();

	private Control _root;
	private Control _panel;
	private Button _resumeButton;

	public override void _Ready()
	{
		_root = GetNode<Control>("Root");
		_panel = GetNode<Control>("Root/Panel");
		const string layout = "Root/Panel/Margin/Layout/";
		_resumeButton = GetNode<Button>(layout + "Resume");
		GetNode<Button>(layout + "Restart").Pressed += () => EmitSignal(SignalName.Restart);
		GetNode<Button>(layout + "Menu").Pressed += () => EmitSignal(SignalName.Menu);
		_resumeButton.Pressed += OnResumePressed;
	}

	// Esc resumes while the menu is open. This node keeps processing while the game
	// is paused, so it gets input even though the rest of the tree is frozen.
	public override void _Input(InputEvent @event)
	{
		if (Visible && @event.IsActionPressed("ui_cancel"))
		{
			GetViewport().SetInputAsHandled();
			OnResumePressed();
		}
	}

	public void Open()
	{
		Visible = true;
		_panel.PivotOffset = _panel.Size / 2.0f;
		Tween fade = CreateTween();
		fade.TweenProperty(_root, "modulate:a", 1.0f, 0.2f).From(0.0f);
		Tween pop = CreateTween();
		pop.TweenProperty(_panel, "scale", Vector2.One, 0.25f).From(new Vector2(0.9f, 0.9f))
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		_resumeButton.GrabFocus();
	}

	public void Close()
	{
		Visible = false;
	}

	// The buttons have the focus, so they also work with the keyboard (Enter, arrow keys)
	private void OnResumePressed()
	{
		EmitSignal(SignalName.Resume);
	}
}
