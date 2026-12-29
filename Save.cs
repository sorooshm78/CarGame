using Godot;

// Keeps the best score between runs of the game in a small file next to the game's other user data.
public static class Save
{
	private const string SavePath = "user://highscore.cfg";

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
		if (file.Load(SavePath) != Error.Ok)
		{
			return 0;
		}

		return file.GetValue("score", "best", 0).AsInt32();
	}
}
