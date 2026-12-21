using System.Collections.Generic;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public static class PlayerManager
{
	private static readonly Dictionary<ulong, PlayerData> Players = new();

	private static PluginConfig _config = null!;

	public static void Initialize(PluginConfig config)
	{
		_config = config;
	}

	public static PlayerData GetOrAdd(CCSPlayerController controller)
	{
		var key = KeyOf(controller);
		if (Players.TryGetValue(key, out var data))
		{
			data.Name = controller.PlayerName;
			return data;
		}

		data = new PlayerData(key, controller.PlayerName);
		Players[key] = data;
		return data;
	}

	public static bool IsHumanPlayer(CCSPlayerController? controller)
	{
		return controller is { IsValid: true, IsBot: false, IsHLTV: false }
			&& controller.Connected == PlayerConnectedState.Connected;
	}

	public static bool IsTeamPlayer(CCSPlayerController? controller)
	{
		if (controller is not { IsValid: true, IsHLTV: false })
			return false;
		if (controller.Team is not (CsTeam.Terrorist or CsTeam.CounterTerrorist))
			return false;
		return controller.IsBot || IsHumanPlayer(controller);
	}

	public static List<CCSPlayerController> GetTeamPlayers()
	{
		var players = new List<CCSPlayerController>();
		foreach (var player in Utilities.GetPlayers())
		{
			if (IsTeamPlayer(player))
				players.Add(player);
		}
		return players;
	}

	public static List<PlayerSnapshot> Snapshot()
	{
		var snapshots = new List<PlayerSnapshot>();
		var balanceMode = _config.Balancing.BalanceMode;
		foreach (var player in GetTeamPlayers())
		{
			var data = GetOrAdd(player);
			data.Stats.Score = player.Score;
			var exempt = !player.IsBot
				&& _config.Admin.ExcludeAdmins
				&& AdminManager.PlayerHasPermissions(player, _config.Admin.AdminExemptFlag);
			data.IsExemptFromSwitching = exempt;
			var movable = !exempt && (player.IsBot
				|| (!data.IsImmune(_config.TeamSwitch.SwitchImmunityTime)
					&& data.RoundsOnCurrentTeam >= _config.TeamSwitch.MinRoundsBeforeSwitch));
			snapshots.Add(new PlayerSnapshot(
				KeyOf(player),
				player.Slot,
				player.PlayerName,
				player.Team,
				BalanceManager.GetRating(data.Stats, balanceMode),
				KillsOf(player, data),
				player.IsBot,
				player.PawnIsAlive,
				exempt,
				movable,
				data.RoundsOnCurrentTeam));
		}
		return snapshots;
	}

	public static int KillsOf(CCSPlayerController player, PlayerData data)
	{
		try
		{
			var services = player.ActionTrackingServices;
			if (services != null)
				return services.MatchStats.Kills;
		}
		catch
		{
			// Match stats can disappear during a team switch.
		}
		return data.Stats.Kills;
	}

	public static void ResetAllStats()
	{
		foreach (var data in Players.Values)
			data.Stats.Reset();
	}

	public static void Clear()
	{
		Players.Clear();
	}

	private static ulong KeyOf(CCSPlayerController player)
	{
		if (player.SteamID != 0)
			return player.SteamID;
		return 0x100000000UL + (uint)player.Slot;
	}
}
