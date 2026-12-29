using Godot;

// Keeps the best score between runs of the game in a small file next to the game's other user data.
public static class Save
{
	private const string SavePath = "user://highscore.cfg";

	// The project used to be called "Green Box"; Godot keeps each project's user data
	// in a folder named after it, so the record set back then lives one level up.
	private const string LegacySavePath = "user://../Green Box/highscore.cfg";

	public static int BestScore { get; private set; } = LoadBest();

	// Remembers the score if it is higher than the best one so far. Returns true if it was a new record.
	public static bool Record(int score)
	{
		if (score <= BestScore)
		{
			return false;
		}

		BestScore = score;
		ConfigFile file = new ConfigFile();
		file.SetValue("score", "best", BestScore);
		file.Save(SavePath);
		return true;
	}

	private static int LoadBest()
	{
		ConfigFile file = new ConfigFile();
		if (file.Load(SavePath) == Error.Ok)
		{
			return file.GetValue("score", "best", 0).AsInt32();
		}

		// No record under the new name yet: carry over the one from before the rename
		if (file.Load(LegacySavePath) == Error.Ok)
		{
			return file.GetValue("score", "best", 0).AsInt32();
		}

		return 0;
	}
}
