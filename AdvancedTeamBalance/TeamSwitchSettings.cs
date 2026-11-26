using System;
using System.Collections.Generic;

namespace AdvancedTeamBalance;

public class TeamSwitchSettings
{
	public List<string> BalanceTriggers { get; set; }

	public int MaxTeamSizeDifference { get; set; }

	public bool AlwaysEnforceTeamSizes { get; set; }

	public int MinRoundsBeforeSwitch { get; set; }

	public int SwitchImmunityTime { get; set; }

	public int MaxSkillSwapsPerRound { get; set; }

	public bool BalanceDuringWarmup { get; set; }

	public TeamSwitchSettings()
	{
		BalanceTriggers = new List<string> { "OnRoundStart", "OnPlayerJoin" };
		MaxTeamSizeDifference = 1;
		AlwaysEnforceTeamSizes = true;
		MinRoundsBeforeSwitch = 2;
		SwitchImmunityTime = 60;
		MaxSkillSwapsPerRound = 2;
	}
}
