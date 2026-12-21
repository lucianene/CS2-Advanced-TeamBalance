using System.Collections.Generic;

namespace AdvancedTeamBalance;

public class BalancingSettings
{
	public string BalanceMode { get; set; } = "KDA";

	public double SkillDifferenceThreshold { get; set; } = 0.2;

	public bool OnlyBalanceByTeamSize { get; set; }

	public int KillDifferenceThreshold { get; set; } = 4;

	public int BoostAfterLoseStreak { get; set; } = 5;

	public int BoostPercentage { get; set; } = 20;

	public bool ProgressiveBoost { get; set; }

	public Dictionary<int, int> BoostTiers { get; set; } = new Dictionary<int, int>
	{
		{ 3, 10 },
		{ 5, 20 },
		{ 7, 30 }
	};
}
