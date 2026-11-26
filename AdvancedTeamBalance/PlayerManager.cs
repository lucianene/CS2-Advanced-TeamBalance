using System.Collections.Generic;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public static class PlayerManager
{
	private static readonly Dictionary<ulong, PlayerData> _players = new Dictionary<ulong, PlayerData>();

	private static PluginConfig _config = null;

	public static void Initialize(PluginConfig config)
	{
		_config = config;
	}

	public static PlayerData GetOrAdd(CCSPlayerController controller)
	{
		if (_players.TryGetValue(((CBasePlayerController)controller).SteamID, out PlayerData value))
		{
			value.Name = ((CBasePlayerController)controller).PlayerName;
			return value;
		}
		PlayerData playerData = new PlayerData(((CBasePlayerController)controller).SteamID, ((CBasePlayerController)controller).PlayerName);
		_players[((CBasePlayerController)controller).SteamID] = playerData;
		return playerData;
	}

	public static bool IsHumanPlayer(CCSPlayerController? controller)
	{
		if ((CEntityInstance)(object)controller != (CEntityInstance)null && ((CEntityInstance)controller).IsValid && !controller.IsBot && !((CBasePlayerController)controller).IsHLTV)
		{
			return (int)((CBasePlayerController)controller).Connected == 0;
		}
		return false;
	}

	public static List<CCSPlayerController> GetTeamPlayers()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Invalid comparison between Unknown and I4
		List<CCSPlayerController> list = new List<CCSPlayerController>();
		foreach (CCSPlayerController player in Utilities.GetPlayers())
		{
			bool flag = IsHumanPlayer(player);
			if (flag && (player.Team == CsTeam.Terrorist || player.Team == CsTeam.CounterTerrorist))
			{
				list.Add(player);
			}
		}
		return list;
	}

	public static (int T, int Ct) GetTeamCounts()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Invalid comparison between Unknown and I4
		int num = 0;
		int num2 = 0;
		foreach (CCSPlayerController teamPlayer in GetTeamPlayers())
		{
			if ((int)teamPlayer.Team == 2)
			{
				num++;
			}
			else
			{
				num2++;
			}
		}
		return (T: num, Ct: num2);
	}

	public static List<PlayerSnapshot> Snapshot()
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		List<PlayerSnapshot> list = new List<PlayerSnapshot>();
		string balanceMode = _config.Balancing.BalanceMode;
		foreach (CCSPlayerController teamPlayer in GetTeamPlayers())
		{
			PlayerData orAdd = GetOrAdd(teamPlayer);
			orAdd.Stats.Score = teamPlayer.Score;
			bool flag = (orAdd.IsExemptFromSwitching = _config.Admin.ExcludeAdmins && AdminManager.PlayerHasPermissions(teamPlayer, new string[1] { _config.Admin.AdminExemptFlag }));
			bool isMovable = !flag && !orAdd.IsImmune(_config.TeamSwitch.SwitchImmunityTime) && orAdd.RoundsOnCurrentTeam >= _config.TeamSwitch.MinRoundsBeforeSwitch;
			list.Add(new PlayerSnapshot(((CBasePlayerController)teamPlayer).SteamID, ((CBasePlayerController)teamPlayer).PlayerName, teamPlayer.Team, BalanceManager.GetRating(orAdd.Stats, balanceMode), teamPlayer.PawnIsAlive, flag, isMovable, orAdd.RoundsOnCurrentTeam));
		}
		return list;
	}

	public static void ResetAllStats()
	{
		foreach (PlayerData value in _players.Values)
		{
			value.Stats.Reset();
		}
	}

	public static void Clear()
	{
		_players.Clear();
	}
}
