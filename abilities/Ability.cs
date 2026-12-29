using Godot;

// The abilities the player can pick up on the road. Each orb grants one charge of
// one ability; Shift activates the charge that is held.
// Every ability is one of three kinds:
//   Timed   - lasts for a duration and is applied every frame while it runs
//             (Ghost, SlowMo, Turbo, Shrink)
//   Instant - fires once on activation and is done (Shockwave)
//   Shield  - waits passively until it absorbs one crash (Shield)
public enum Ability
{
	Ghost,
	SlowMo,
	Turbo,
	Shrink,
	Shockwave,
	Shield,
}

// Display data for each ability: the name shown in the HUD and the color of its orb,
// pill and effects, so players learn to read a pickup before they collect it.
public static class AbilityInfo
{
	public const int Count = 6;

	// Short name shown in the HUD pill
	public static string Name(Ability ability) => ability switch
	{
		Ability.Ghost => "GHOST",
		Ability.SlowMo => "SLOW-MO",
		Ability.Turbo => "TURBO",
		Ability.Shrink => "SHRINK",
		Ability.Shockwave => "SHOCKWAVE",
		Ability.Shield => "SHIELD",
		_ => "",
	};

	// How the ability behaves once activated
	public enum Kind { Timed, Instant, Shield }

	public static Kind Behavior(Ability ability) => ability switch
	{
		Ability.Shockwave => Kind.Instant,
		Ability.Shield => Kind.Shield,
		_ => Kind.Timed,
	};

	// Color of the orb, the HUD pill and the effect
	public static Color Color(Ability ability) => ability switch
	{
		Ability.Ghost => new Color(0.45f, 0.80f, 1.00f),  // cyan
		Ability.SlowMo => new Color(0.72f, 0.58f, 0.98f), // violet
		Ability.Turbo => new Color(0.98f, 0.70f, 0.18f),  // amber
		Ability.Shrink => new Color(0.60f, 0.94f, 0.46f), // lime
		Ability.Shockwave => new Color(0.98f, 0.42f, 0.30f), // coral
		Ability.Shield => new Color(0.96f, 0.94f, 0.60f), // pale gold
		_ => Colors.White,
	};

	// Picks a random ability (uniform over all of them)
	public static Ability Random(System.Random random) => (Ability)random.Next(Count);
}
