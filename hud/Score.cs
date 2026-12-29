using Godot;

// The heads-up display during play: a pill at the top-left shows the score,
// one at the top-right the best score. The pills pop a little each time the
// score changes, and the best pill pops once a run passes the old record.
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

	public override void _Ready()
	{
		_valueLabel = GetNode<Label>("Root/ScorePill/Margin/Layout/Value");
		_bestLabel = GetNode<Label>("Root/BestPill/Margin/Layout/Value");
		_scorePill = GetNode<Control>("Root/ScorePill");
		_bestPill = GetNode<Control>("Root/BestPill");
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
