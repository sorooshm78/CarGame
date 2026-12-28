using Godot;

// Shows the player's score at the top of the screen.
public partial class Score : Label
{
	private int _shownScore = -1;

	// Updates the number on screen. Nothing happens while the score stays the same.
	public void ShowScore(int score)
	{
		if (score == _shownScore)
		{
			return;
		}

		_shownScore = score;
		Text = score.ToString();
	}
}
