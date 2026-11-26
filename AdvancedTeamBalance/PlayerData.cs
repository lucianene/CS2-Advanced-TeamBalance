using System;

namespace AdvancedTeamBalance;

public class PlayerData(ulong steamId, string name)
{
	public ulong SteamId { get; } = steamId;

	public string Name { get; set; } = name;

	public bool IsExemptFromSwitching { get; set; }

	public PlayerStats Stats { get; } = new PlayerStats();

	public int RoundsOnCurrentTeam { get; set; }

	public int TimesSwitched { get; set; }

	public DateTime? LastPluginSwitch { get; set; }

	public bool IsImmune(int immunitySeconds)
	{
		DateTime? lastPluginSwitch = LastPluginSwitch;
		if (lastPluginSwitch.HasValue)
		{
			DateTime valueOrDefault = lastPluginSwitch.GetValueOrDefault();
			return (DateTime.UtcNow - valueOrDefault).TotalSeconds < (double)immunitySeconds;
		}
		return false;
	}

	public void OnSwitchedByPlugin()
	{
		TimesSwitched++;
		RoundsOnCurrentTeam = 0;
		LastPluginSwitch = DateTime.UtcNow;
	}

	public void OnVoluntarySwitch()
	{
		RoundsOnCurrentTeam = 0;
	}
}
