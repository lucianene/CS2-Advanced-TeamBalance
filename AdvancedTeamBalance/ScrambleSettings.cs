namespace AdvancedTeamBalance;

public class ScrambleSettings
{
	public string Mode { get; set; } = "Random";

	public int AfterWinStreak { get; set; } = 5;

	public bool AfterHalftime { get; set; }

	public bool ResetStats { get; set; } = true;
}
