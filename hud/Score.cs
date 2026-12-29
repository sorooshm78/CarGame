using Godot;

// The heads-up display during play: a pill at the top-left shows the score,
// one at the top-right the best score, and a pill at the bottom-right the held
// ability (hidden until the first pickup is collected), in that ability's color.
// The pills pop a little each time the score changes, and the best pill pops
// once a run passes the old record.
public partial class Score : CanvasLayer
{
	private Label _valueLabel;
	private Label _bestLabel;
	private Control _scorePill;
	private Control _bestPill;
	private Tween _scorePunch;
	private Tween _bestPunch;
	private int _shownScore = -1;
	private int _best;
	private bool _beatBest;

	private Control _abilityPill;
	private ProgressBar _abilityBar;
	private Label _abilityKey;
	private Label _abilityName;
	private Label _abilityIcon;
	private StyleBoxFlat _barFill;
	private Tween _abilityPunch;

	public override void _Ready()
	{
		_valueLabel = GetNode<Label>("Root/ScorePill/Margin/Layout/Value");
		_bestLabel = GetNode<Label>("Root/BestPill/Margin/Layout/Value");
		_scorePill = GetNode<Control>("Root/ScorePill");
		_bestPill = GetNode<Control>("Root/BestPill");
		_abilityPill = GetNode<Control>("Root/AbilityPill");
		_abilityBar = _abilityPill.GetNode<ProgressBar>("Margin/Layout/Bar");
		_abilityKey = _abilityPill.GetNode<Label>("Margin/Layout/Row/Key");
		_abilityName = _abilityPill.GetNode<Label>("Margin/Layout/Row/Name");
		_abilityIcon = _abilityPill.GetNode<Label>("Margin/Layout/Row/Icon");
		// The bar's fill style is shared with the scene file, so tint a private copy
		_barFill = (StyleBoxFlat)_abilityBar.GetThemeStylebox("fill").Duplicate();
		_abilityBar.AddThemeStyleboxOverride("fill", _barFill);
	}

	// Colors every part of the pill in the ability's color
	private void TintPill(Ability ability)
	{
		Color color = AbilityInfo.Color(ability);
		_abilityName.Text = AbilityInfo.Name(ability);
		_abilityName.AddThemeColorOverride("font_color", color.Lightened(0.35f));
		_abilityIcon.AddThemeColorOverride("font_color", color);
		_abilityKey.AddThemeColorOverride("font_color", color);
		_barFill.BgColor = color;
	}

	// Shows the pill with a full bar: one charge of this ability is ready and Shift activates it
	public void ShowAbilityReady(Ability ability)
	{
		TintPill(ability);
		_abilityPill.Visible = true;
		_abilityBar.Value = 1.0;
		_abilityKey.Text = "SHIFT";
		Punch(_abilityPill, ref _abilityPunch);
	}

	// Switches the pill to "active" when a timed ability starts
	public void ShowAbilityStarted()
	{
		_abilityKey.Text = "ACTIVE";
	}

	// Updates the bar while a timed ability runs (remaining = 0..1)
	public void ShowAbilityActive(float remaining)
	{
		_abilityBar.Value = remaining;
	}

	// The ability is spent: the pill stays visible as an empty slot until the next
	// pickup, so the player can see there is no charge left
	public void ShowAbilitySpent()
	{
		_abilityBar.Value = 0.0;
		_abilityKey.Text = "EMPTY";
	}

	public void ShowBest(int best)
	{
		_best = best;
		_bestLabel.Text = best.ToString();
	}

	// Updates the number on screen. Nothing happens while the score stays the same.
	public void ShowScore(int score)
	{
		if (score == _shownScore)
		{
			return;
		}

		bool first = _shownScore < 0;
		_shownScore = score;
		_valueLabel.Text = score.ToString();

		if (!first)
		{
			Punch(_scorePill, ref _scorePunch);
		}

		// One little celebration when this run passes the old record
		if (!_beatBest && _best > 0 && score > _best)
		{
			_beatBest = true;
			_bestLabel.Text = $"{_best} ▲";
			Punch(_bestPill, ref _bestPunch);
		}
	}

	// A quick pop: the pill jumps to 115% and springs back
	private void Punch(Control pill, ref Tween tween)
	{
		tween?.Kill();
		pill.PivotOffset = pill.Size / 2.0f;
		pill.Scale = new Vector2(1.15f, 1.15f);
		tween = CreateTween();
		tween.TweenProperty(pill, "scale", Vector2.One, 0.22f)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}
}
