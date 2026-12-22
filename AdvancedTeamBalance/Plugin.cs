using System;
using System.Collections.Generic;
using System.Linq;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Localization;

namespace AdvancedTeamBalance;

public sealed class Plugin : BasePlugin, IPluginConfig<PluginConfig>
{
	public override string ModuleName => "Advanced Team Balance";

	public override string ModuleAuthor => "Mesharsky";

	public override string ModuleDescription => "Team balancing for CS2 servers";

	public override string ModuleVersion => "6.1.3";

	public PluginConfig Config { get; set; } = new PluginConfig();

	public static Plugin? Instance { get; private set; }

	public static IStringLocalizer? Localization { get; private set; }

	public override void Load(bool hotReload)
	{
		Instance = this;
		Localization = ((BasePlugin)this).Localizer;
		InitializeManagers();
		RegisterEventHandlers();
		RegisterCommands();
		EventManager.ApplyEngineBalanceCvars();
		Log.Info("Plugin loaded (version " + ((BasePlugin)this).ModuleVersion + ")");
	}

	public override void OnAllPluginsLoaded(bool isReload)
	{
		Localization = ((BasePlugin)this).Localizer;
	}

	public override void Unload(bool hotReload)
	{
		EventManager.ResetMatchState();
		Instance = null;
		Localization = null;
	}

	public void OnConfigParsed(PluginConfig config)
	{
		Config = config;
		ValidateConfiguration();
		InitializeManagers();
	}

	private void InitializeManagers()
	{
		Log.DebugEnabled = Config.General.EnableDebug;
		PlayerManager.Initialize(Config);
		BalanceManager.Initialize(Config);
		EventManager.Initialize(Config);
	}

	private void ValidateConfiguration()
	{
		GeneralSettings general = Config.General;
		TeamSwitchSettings teamSwitch = Config.TeamSwitch;
		BalancingSettings balancing = Config.Balancing;
		ScrambleSettings scramble = Config.Scramble;
		if (general.MinimumPlayers < 0)
		{
			Log.Warning("MinimumPlayers cannot be negative, using 0");
			general.MinimumPlayers = 0;
		}
		if (teamSwitch.MaxTeamSizeDifference < 0)
		{
			Log.Warning("MaxTeamSizeDifference cannot be negative, using 1");
			teamSwitch.MaxTeamSizeDifference = 1;
		}
		if (teamSwitch.MinRoundsBeforeSwitch < 0)
		{
			teamSwitch.MinRoundsBeforeSwitch = 0;
		}
		if (teamSwitch.SwitchImmunityTime < 0)
		{
			teamSwitch.SwitchImmunityTime = 0;
		}
		if (teamSwitch.MaxSkillSwapsPerRound < 0)
		{
			teamSwitch.MaxSkillSwapsPerRound = 0;
		}
		if (balancing.BalanceMode.StartsWith("Scramble", StringComparison.OrdinalIgnoreCase))
		{
			scramble.Mode = (balancing.BalanceMode.Contains("Skill", StringComparison.OrdinalIgnoreCase) ? "Skill" : "Random");
			balancing.BalanceMode = "KDA";
			Log.Warning("BalanceMode 'Scramble*' is no longer supported. Scramble.Mode set to '" + scramble.Mode + "', BalanceMode set to 'KDA'. See the Scramble config section.");
		}
		if (!new string[4] { "KD", "KDA", "Score", "WinRate" }.Contains(balancing.BalanceMode, StringComparer.OrdinalIgnoreCase))
		{
			Log.Warning("Invalid BalanceMode '" + balancing.BalanceMode + "', using 'KDA'");
			balancing.BalanceMode = "KDA";
		}
		double skillDifferenceThreshold = balancing.SkillDifferenceThreshold;
		if ((skillDifferenceThreshold < 0.0 || skillDifferenceThreshold > 1.0) ? true : false)
		{
			Log.Warning("SkillDifferenceThreshold must be between 0.0 and 1.0, using 0.2");
			balancing.SkillDifferenceThreshold = 0.2;
		}
		int boostPercentage = balancing.BoostPercentage;
		if ((boostPercentage < 0 || boostPercentage > 100) ? true : false)
		{
			Log.Warning("BoostPercentage must be between 0 and 100, using 20");
			balancing.BoostPercentage = 20;
		}
		if (balancing.BoostAfterLoseStreak < 0)
		{
			balancing.BoostAfterLoseStreak = 0;
		}
		if (balancing.KillDifferenceThreshold < 0)
		{
			balancing.KillDifferenceThreshold = 0;
		}
		foreach (KeyValuePair<int, int> item in balancing.BoostTiers.Where((KeyValuePair<int, int> t) =>
		{
			bool flag = t.Key < 0;
			if (!flag)
			{
				int value = t.Value;
				bool flag2 = ((value < 0 || value > 100) ? true : false);
				flag = flag2;
			}
			return flag;
		}).ToList())
		{
			Log.Warning($"Removing invalid BoostTier [{item.Key}: {item.Value}]");
			balancing.BoostTiers.Remove(item.Key);
		}
		if (!new string[2] { "Random", "Skill" }.Contains(scramble.Mode, StringComparer.OrdinalIgnoreCase))
		{
			Log.Warning("Invalid Scramble.Mode '" + scramble.Mode + "', using 'Random'");
			scramble.Mode = "Random";
		}
		if (scramble.AfterWinStreak < 0)
		{
			scramble.AfterWinStreak = 0;
		}
		string[] validTriggers = new string[4] { "OnRoundStart", "OnRoundEnd", "OnPlayerJoin", "OnPlayerDisconnect" };
		List<string> list = teamSwitch.BalanceTriggers.Where((string t) => !validTriggers.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
		if (list.Count > 0)
		{
			Log.Warning("Removing invalid BalanceTriggers: " + string.Join(", ", list));
			teamSwitch.BalanceTriggers = teamSwitch.BalanceTriggers.Where((string t) => validTriggers.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
		}
	}

	private void RegisterEventHandlers()
	{
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Obj, but got Unknown
		((BasePlugin)this).RegisterEventHandler<EventRoundPrestart>((GameEventHandler<EventRoundPrestart>)EventManager.OnRoundPrestart, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventRoundEnd>((GameEventHandler<EventRoundEnd>)EventManager.OnRoundEnd, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventAnnouncePhaseEnd>((GameEventHandler<EventAnnouncePhaseEnd>)EventManager.OnAnnouncePhaseEnd, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventPlayerConnectFull>((GameEventHandler<EventPlayerConnectFull>)EventManager.OnPlayerConnectFull, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventPlayerTeam>((GameEventHandler<EventPlayerTeam>)EventManager.OnPlayerTeam, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventPlayerDisconnect>((GameEventHandler<EventPlayerDisconnect>)EventManager.OnPlayerDisconnect, (HookMode)1);
		((BasePlugin)this).RegisterEventHandler<EventPlayerDeath>((GameEventHandler<EventPlayerDeath>)EventManager.OnPlayerDeath, (HookMode)1);
		((BasePlugin)this).RegisterListener<Listeners.OnMapStart>(EventManager.OnMapStart);
		((BasePlugin)this).RegisterListener<Listeners.OnMapEnd>(EventManager.ResetMatchState);
	}

	private void RegisterCommands()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected Obj, but got Unknown
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Expected Obj, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected Obj, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Expected Obj, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected Obj, but got Unknown
		((BasePlugin)this).AddCommand("css_tbstats", "Show your team balance statistics", (CommandInfo.CommandCallback)CommandStats);
		((BasePlugin)this).AddCommand("css_balancepreview", "Preview what the next balance pass would do", (CommandInfo.CommandCallback)CommandPreviewBalance);
		((BasePlugin)this).AddCommand("css_scramble", "Queue a team scramble for the next round", (CommandInfo.CommandCallback)CommandScramble);
		((BasePlugin)this).AddCommand("css_tbreset", "Reset balance statistics and win streaks", (CommandInfo.CommandCallback)CommandReset);
		((BasePlugin)this).AddCommandListener("jointeam", (CommandInfo.CommandListenerCallback)CommandJoinTeam, (HookMode)0);
	}

	private bool HasCommandAccess(CCSPlayerController? player)
	{
		if (!((CEntityInstance)(object)player == (CEntityInstance)null))
		{
			return AdminManager.PlayerHasPermissions(player, new string[1] { Config.Admin.AdminCommandFlag });
		}
		return true;
	}

	[CommandHelper(/*Could not decode attribute arguments.*/)]
	private void CommandStats(CCSPlayerController? player, CommandInfo info)
	{
		if (!((CEntityInstance)(object)player == (CEntityInstance)null) && ((CEntityInstance)player).IsValid && !player.IsBot)
		{
			PlayerData orAdd = PlayerManager.GetOrAdd(player);
			PlayerStats stats = orAdd.Stats;
			ChatHelper.PrintLocalizedChat(player, true, "stats.header");
			ChatHelper.PrintLocalizedChat(player, true, "stats.kd", stats.KDRatio.ToString("F2"));
			ChatHelper.PrintLocalizedChat(player, true, "stats.kda", stats.KDARatio.ToString("F2"));
			ChatHelper.PrintLocalizedChat(player, true, "stats.score", stats.Score);
			ChatHelper.PrintLocalizedChat(player, true, "stats.winrate", (stats.WinRate * 100.0).ToString("F1"));
			ChatHelper.PrintLocalizedChat(player, true, "stats.rounds", stats.RoundsPlayed);
			ChatHelper.PrintLocalizedChat(player, true, "stats.switches", orAdd.TimesSwitched);
		}
	}

	[CommandHelper(/*Could not decode attribute arguments.*/)]
	private void CommandPreviewBalance(CCSPlayerController? player, CommandInfo info)
	{
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Invalid comparison between Unknown and I4
		if ((CEntityInstance)(object)player == (CEntityInstance)null || !((CEntityInstance)player).IsValid || player.IsBot)
		{
			return;
		}
		if (!HasCommandAccess(player))
		{
			ChatHelper.PrintLocalizedChat(player, true, "command.nopermission");
			return;
		}
		List<PlayerSnapshot> list = PlayerManager.Snapshot();
		List<PlayerSnapshot> list2 = list.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team == 2;
		}).ToList();
		List<PlayerSnapshot> list3 = list.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team == 3;
		}).ToList();
		double num = ((list2.Count > 0) ? list2.Average((PlayerSnapshot p) => p.Rating) : 0.0);
		double num2 = ((list3.Count > 0) ? list3.Average((PlayerSnapshot p) => p.Rating) : 0.0);
		BalancePlan balancePlan = EventManager.ComputePrestartPlan(list);
		ChatHelper.PrintLocalizedChat(player, true, "preview.header");
		ChatHelper.PrintLocalizedChat(player, true, "preview.current", list2.Count, num.ToString("F2"), list3.Count, num2.ToString("F2"));
		if (balancePlan.IsEmpty)
		{
			ChatHelper.PrintLocalizedChat(player, true, "preview.none");
			return;
		}
		foreach (PlannedMove move in balancePlan.Moves)
		{
			ChatHelper.PrintLocalizedChat(player, true, "preview.move", move.Player.Name, ((int)move.To == 2) ? "T" : "CT");
		}
		ChatHelper.PrintLocalizedChat(player, true, "preview.moves", balancePlan.SizeMoves, balancePlan.SkillSwaps, balancePlan.BotMoves);
	}

	[CommandHelper(/*Could not decode attribute arguments.*/)]
	private void CommandScramble(CCSPlayerController? player, CommandInfo info)
	{
		if (!HasCommandAccess(player))
		{
			ChatHelper.PrintLocalizedChat(player, true, "command.nopermission");
			return;
		}
		if (EventManager.IsScramblePending)
		{
			if ((CEntityInstance)(object)player != (CEntityInstance)null)
			{
				ChatHelper.PrintLocalizedChat(player, true, "scramble.already_queued");
			}
			else
			{
				info.ReplyToCommand("[TeamBalance] A scramble is already queued.");
			}
			return;
		}
		EventManager.QueueScramble(null);
		if ((CEntityInstance)(object)player == (CEntityInstance)null)
		{
			info.ReplyToCommand("[TeamBalance] Scramble queued for the next round.");
		}
	}

	[CommandHelper(/*Could not decode attribute arguments.*/)]
	private void CommandReset(CCSPlayerController? player, CommandInfo info)
	{
		if (!HasCommandAccess(player))
		{
			ChatHelper.PrintLocalizedChat(player, true, "command.nopermission");
			return;
		}
		PlayerManager.ResetAllStats();
		EventManager.ResetStreaks();
		if ((CEntityInstance)(object)player != (CEntityInstance)null)
		{
			ChatHelper.PrintLocalizedChat(player, true, "admin.reset.done");
		}
		else
		{
			info.ReplyToCommand("[TeamBalance] Balance statistics and win streaks were reset.");
		}
	}

	private HookResult CommandJoinTeam(CCSPlayerController? player, CommandInfo info)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Invalid comparison between Unknown and I4
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Invalid comparison between Unknown and I4
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Invalid comparison between Unknown and I4
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Invalid comparison between Unknown and I4
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Invalid comparison between Unknown and I4
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Invalid comparison between Unknown and I4
		if (!((CEntityInstance)(object)player == (CEntityInstance)null) && ((CEntityInstance)player).IsValid && !player.IsBot && !((CBasePlayerController)player).IsHLTV)
		{
			if (info.ArgCount >= 2 && int.TryParse(info.GetArg(1), out var result))
			{
				CsTeam val = (CsTeam)(byte)result;
				if ((int)val != 2 && (int)val != 3)
				{
					return (HookResult)0;
				}
				CsTeam team = player.Team;
				if (team != val)
				{
					int num = 0;
					int num2 = 0;
					var botsPresent = false;
					foreach (CCSPlayerController teamPlayer in PlayerManager.GetTeamPlayers())
					{
						if (teamPlayer.IsBot)
						{
							botsPresent = true;
							continue;
						}
						if (teamPlayer.Slot != player.Slot)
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
					}
					// Bots are restacked separately. Counting them here traps
					// humans on one side after the bot teams are uneven.
					if (botsPresent)
					{
						PlayerManager.GetOrAdd(player).OnVoluntarySwitch();
						return (HookResult)0;
					}
					int num3 = num + (((int)val == 2) ? 1 : 0);
					int num4 = num2 + (((int)val == 3) ? 1 : 0);
					int num5 = Math.Max(Config.TeamSwitch.MaxTeamSizeDifference, (num3 + num4) % 2);
					if (Math.Abs(num3 - num4) <= num5)
					{
						PlayerManager.GetOrAdd(player).OnVoluntarySwitch();
						return (HookResult)0;
					}
					CsTeam val2 = (CsTeam)((num <= num2) ? 2 : 3);
					if (team == val2)
					{
						ChatHelper.PrintLocalizedChat(player, true, "jointeam.already_balanced");
						return (HookResult)3;
					}
					if (player.PawnIsAlive)
					{
						ChatHelper.PrintLocalizedChat(player, true, "jointeam.imbalance");
						return (HookResult)3;
					}
					player.ChangeTeam(val2);
					PlayerManager.GetOrAdd(player).OnVoluntarySwitch();
					ChatHelper.PrintLocalizedChat(player, true, ((int)val2 == 2) ? "jointeam.forced.t" : "jointeam.forced.ct");
					return (HookResult)3;
				}
				return (HookResult)0;
			}
			return (HookResult)0;
		}
		return (HookResult)0;
	}
}
