using System;
using System.Collections.Generic;
using System.Linq;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public static class EventManager
{
	private static PluginConfig _config;

	private static CCSGameRulesProxy? _gameRules;

	private static bool _balanceInProgress;

	private static bool _joinBalanceQueued;

	private static bool _scramblePending;

	public static int TWinStreak { get; private set; }

	public static int CtWinStreak { get; private set; }

	public static bool IsScramblePending => _scramblePending;

	public static void Initialize(PluginConfig config)
	{
		_config = config;
	}

	public static void ApplyEngineBalanceCvars()
	{
		Server.ExecuteCommand("mp_autoteambalance 0");
		Server.ExecuteCommand("mp_limitteams 0");
	}

	public static void OnMapStart(string mapName)
	{
		ApplyEngineBalanceCvars();
	}

	public static HookResult OnRoundPrestart(EventRoundPrestart @event, GameEventInfo info)
	{
		ApplyEngineBalanceCvars();
		bool flag = IsWarmup();
		if (!flag)
		{
			foreach (CCSPlayerController teamPlayer in PlayerManager.GetTeamPlayers())
			{
				PlayerData orAdd = PlayerManager.GetOrAdd(teamPlayer);
				orAdd.RoundsOnCurrentTeam++;
				orAdd.Stats.RoundsPlayed++;
			}
		}
		if (flag && !_config.TeamSwitch.BalanceDuringWarmup)
		{
			return (HookResult)0;
		}
		if (_scramblePending)
		{
			_scramblePending = false;
			ExecuteScramble();
			return (HookResult)0;
		}
		if (HasTrigger("OnRoundStart") || HasTrigger("OnRoundEnd"))
		{
			RunPrestartBalance();
		}
		return (HookResult)0;
	}

	public static HookResult OnRoundEnd(EventRoundEnd @event, GameEventInfo info)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Invalid comparison between Unknown and I4
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Invalid comparison between Unknown and I4
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		if (!IsWarmup())
		{
			CsTeam val = (CsTeam)(byte)@event.Winner;
			if ((int)val == 2)
			{
				TWinStreak++;
				CtWinStreak = 0;
				CreditRoundWin((CsTeam)2);
			}
			else
			{
				if ((int)val != 3)
				{
					return (HookResult)0;
				}
				CtWinStreak++;
				TWinStreak = 0;
				CreditRoundWin((CsTeam)3);
			}
			Log.Debug($"Round end: winner {val}, streaks T {TWinStreak} / CT {CtWinStreak}");
			int afterWinStreak = _config.Scramble.AfterWinStreak;
			if (afterWinStreak > 0 && !_scramblePending)
			{
				if (TWinStreak >= afterWinStreak)
				{
					QueueScramble("scramble.winstreak.t", TWinStreak);
				}
				else if (CtWinStreak >= afterWinStreak)
				{
					QueueScramble("scramble.winstreak.ct", CtWinStreak);
				}
			}
			if (!_scramblePending)
			{
				AnnounceUpcomingBoost();
			}
			return (HookResult)0;
		}
		return (HookResult)0;
	}

	public static HookResult OnAnnouncePhaseEnd(EventAnnouncePhaseEnd @event, GameEventInfo info)
	{
		int ctWinStreak = CtWinStreak;
		int tWinStreak = TWinStreak;
		TWinStreak = ctWinStreak;
		CtWinStreak = tWinStreak;
		Log.Debug("Halftime: sides swapped, win streaks follow the players");
		if (_config.Scramble.AfterHalftime)
		{
			QueueScramble("scramble.halftime");
		}
		return (HookResult)0;
	}

	public static HookResult OnPlayerConnectFull(EventPlayerConnectFull @event, GameEventInfo info)
	{
		CCSPlayerController userid = @event.Userid;
		if (PlayerManager.IsHumanPlayer(userid))
			PlayerManager.GetOrAdd(userid);
		return (HookResult)0;
	}

	public static HookResult OnPlayerTeam(EventPlayerTeam @event, GameEventInfo info)
	{
		if (@event.Disconnect || !HasTrigger("OnPlayerJoin"))
			return (HookResult)0;
		if (@event.Team is not (2 or 3))
			return (HookResult)0;

		QueueJoinBalance();
		return (HookResult)0;
	}

	public static HookResult OnPlayerDisconnect(EventPlayerDisconnect @event, GameEventInfo info)
	{
		CCSPlayerController userid = @event.Userid;
		if (!((CEntityInstance)(object)userid == (CEntityInstance)null) && ((CEntityInstance)userid).IsValid && !userid.IsBot && !((CBasePlayerController)userid).IsHLTV)
		{
			if (HasTrigger("OnPlayerDisconnect"))
			{
				Server.NextFrame((Action)EnforceTeamSizes);
			}
			return (HookResult)0;
		}
		return (HookResult)0;
	}

	public static HookResult OnPlayerDeath(EventPlayerDeath @event, GameEventInfo info)
	{
		if (!IsWarmup())
		{
			CCSPlayerController userid = @event.Userid;
			CCSPlayerController attacker = @event.Attacker;
			CCSPlayerController assister = @event.Assister;
			var victimIsPlayer = PlayerManager.IsTeamPlayer(userid);
			if (victimIsPlayer)
				PlayerManager.GetOrAdd(userid).Stats.Deaths++;
			if (PlayerManager.IsTeamPlayer(attacker) && (!victimIsPlayer || attacker.Slot != userid.Slot))
				PlayerManager.GetOrAdd(attacker).Stats.Kills++;
			if (PlayerManager.IsTeamPlayer(assister))
				PlayerManager.GetOrAdd(assister).Stats.Assists++;
			return (HookResult)0;
		}
		return (HookResult)0;
	}

	public static void QueueScramble(string? reasonKey = null, params object[] args)
	{
		if (_scramblePending)
		{
			return;
		}
		_scramblePending = true;
		Log.Debug("Scramble queued (" + (reasonKey ?? "no reason given") + ")");
		if (_config.Messages.AnnounceBalancing)
		{
			if (reasonKey != null && _config.Messages.ExplainBalanceReason)
			{
				ChatHelper.PrintLocalizedChatAll(includePrefix: true, reasonKey, args);
			}
			else
			{
				ChatHelper.PrintLocalizedChatAll(true, "scramble.queued");
			}
		}
	}

	public static void ResetStreaks()
	{
		TWinStreak = 0;
		CtWinStreak = 0;
	}

	public static void ResetMatchState()
	{
		ResetStreaks();
		_scramblePending = false;
		_joinBalanceQueued = false;
		_gameRules = null;
		PlayerManager.Clear();
	}

	public static BalancePlan ComputePrestartPlan(List<PlayerSnapshot> snapshot)
	{
		bool flag = snapshot.Count >= _config.General.MinimumPlayers;
		if (!flag && !_config.TeamSwitch.AlwaysEnforceTeamSizes)
		{
			return new BalancePlan();
		}
		bool sizeOnly = _config.Balancing.OnlyBalanceByTeamSize || !flag;
		return BalanceManager.ComputeBalancePlan(snapshot, TWinStreak, CtWinStreak, allowAliveMoves: true, sizeOnly);
	}

	private static bool HasTrigger(string trigger)
	{
		return _config.TeamSwitch.BalanceTriggers.Contains(trigger, StringComparer.OrdinalIgnoreCase);
	}

	private static void RunPrestartBalance()
	{
		if (_balanceInProgress)
		{
			return;
		}
		_balanceInProgress = true;
		try
		{
			List<PlayerSnapshot> list = PlayerManager.Snapshot();
			BalancePlan balancePlan = ComputePrestartPlan(list);
			if (!balancePlan.IsEmpty)
			{
				int num = Enumerable.Count(list, (PlayerSnapshot p) =>
				{
					//IL_0001: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Invalid comparison between Unknown and I4
					return (int)p.Team == 2;
				});
				int ctBefore = list.Count - num;
				if (ApplyPlan(balancePlan, allowAliveMoves: true, allowAliveBotMoves: true) > 0)
				{
					AnnounceBalance(balancePlan, num, ctBefore);
				}
			}
		}
		finally
		{
			_balanceInProgress = false;
		}
	}

	private static void EnforceTeamSizes()
	{
		BalanceNow(allowAliveMoves: false, allowAliveBotMoves: false);
	}

	private static void QueueJoinBalance()
	{
		if (_joinBalanceQueued)
			return;

		_joinBalanceQueued = true;
		Server.NextFrame(() =>
		{
			_joinBalanceQueued = false;
			BalanceOnJoin();
		});
	}

	private static void BalanceOnJoin()
	{
		BalanceNow(allowAliveMoves: false, allowAliveBotMoves: true);
	}

	private static void BalanceNow(bool allowAliveMoves, bool allowAliveBotMoves)
	{
		if (_balanceInProgress)
			return;

		_balanceInProgress = true;
		try
		{
			List<PlayerSnapshot> list = PlayerManager.Snapshot();
			if (list.Count < _config.General.MinimumPlayers && !_config.TeamSwitch.AlwaysEnforceTeamSizes)
				return;

			var sizeOnly = !list.Exists(p => p.IsBot);
			BalancePlan balancePlan = BalanceManager.ComputeBalancePlan(list, 0, 0, allowAliveMoves || allowAliveBotMoves, sizeOnly);
			if (balancePlan.IsEmpty)
				return;

			int tBefore = list.Count(p => p.Team == CsTeam.Terrorist);
			int ctBefore = list.Count - tBefore;
			if (ApplyPlan(balancePlan, allowAliveMoves, allowAliveBotMoves) > 0)
				AnnounceBalance(balancePlan, tBefore, ctBefore);
		}
		finally
		{
			_balanceInProgress = false;
		}
	}

	private static void ExecuteScramble()
	{
		List<PlayerSnapshot> list = PlayerManager.Snapshot();
		if (list.Count < 2)
		{
			Log.Debug("Scramble skipped: fewer than 2 players on teams");
			return;
		}
		bool flag = _config.Scramble.Mode.Equals("Skill", StringComparison.OrdinalIgnoreCase);
		int value = ApplyPlan(BalanceManager.ComputeScramblePlan(list, _config.Scramble.Mode), allowAliveMoves: true, allowAliveBotMoves: true);
		ResetStreaks();
		if (_config.Scramble.ResetStats)
		{
			PlayerManager.ResetAllStats();
		}
		if (_config.Messages.AnnounceBalancing)
		{
			ChatHelper.PrintLocalizedChatAll(true, flag ? "scramble.skill" : "scramble.random");
		}
		Log.Debug($"Scramble applied ({_config.Scramble.Mode}): {value} players reassigned");
	}

	private static int ApplyPlan(BalancePlan plan, bool allowAliveMoves, bool allowAliveBotMoves = false)
	{
		if (plan.IsEmpty)
			return 0;

		var bySlot = new Dictionary<int, CCSPlayerController>();
		foreach (var teamPlayer in PlayerManager.GetTeamPlayers())
			bySlot[teamPlayer.Slot] = teamPlayer;

		var byMoveSlot = new Dictionary<int, PlannedMove>();
		foreach (var move in plan.Moves)
			byMoveSlot[move.Player.Slot] = move;

		int num = 0;
		foreach (var value2 in byMoveSlot.Values)
		{
			if (!bySlot.TryGetValue(value2.Player.Slot, out var value) || !value.IsValid || value.Team == value2.To)
				continue;
			if (value.PawnIsAlive && !allowAliveMoves && !(allowAliveBotMoves && value.IsBot))
				continue;

			value.SwitchTeam(value2.To);
			PlayerManager.GetOrAdd(value).OnSwitchedByPlugin();
			num++;
			Log.Debug($"Moved {value2.Player.Name} to {value2.To} ({value2.Reason})");
			if (_config.Messages.NotifySwitchedPlayers && value2.Reason != MoveReason.Scramble && !value.IsBot)
				ChatHelper.PrintLocalizedChat(value, true, value2.To == CsTeam.Terrorist ? "player.moved.t" : "player.moved.ct");
		}
		return num;
	}

	private static void AnnounceBalance(BalancePlan plan, int tBefore, int ctBefore)
	{
		if (!_config.Messages.AnnounceBalancing)
		{
			return;
		}
		if (plan.SizeMoves > 0)
		{
			if (_config.Messages.ExplainBalanceReason)
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.size.moved.reason", plan.SizeMoves, tBefore, ctBefore);
			}
			else
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.size.moved", plan.SizeMoves);
			}
		}
		if (plan.SkillSwaps > 0)
		{
			if (_config.Messages.ExplainBalanceReason)
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.skill.swapped.reason", plan.SkillSwaps, _config.Balancing.BalanceMode, plan.ProjectedGap.ToString("F2"));
			}
			else
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.skill.swapped", plan.SkillSwaps);
			}
		}
		if (plan.BotMoves > 0)
		{
			if (_config.Messages.ExplainBalanceReason)
				ChatHelper.PrintLocalizedChatAll(true, "balance.kills.moved.reason", plan.BotMoves);
			else
				ChatHelper.PrintLocalizedChatAll(true, "balance.kills.moved", plan.BotMoves);
		}
	}

	private static void AnnounceUpcomingBoost()
	{
		if (!_config.Balancing.OnlyBalanceByTeamSize && _config.Balancing.BoostAfterLoseStreak > 0 && _config.Messages.AnnounceBalancing && _config.Messages.ExplainBalanceReason && (HasTrigger("OnRoundStart") || HasTrigger("OnRoundEnd")))
		{
			int boostAfterLoseStreak = _config.Balancing.BoostAfterLoseStreak;
			if (TWinStreak >= boostAfterLoseStreak)
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.boost.losestreak.ct", TWinStreak);
			}
			else if (CtWinStreak >= boostAfterLoseStreak)
			{
				ChatHelper.PrintLocalizedChatAll(true, "balance.boost.losestreak.t", CtWinStreak);
			}
		}
	}

	private static void CreditRoundWin(CsTeam winner)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		foreach (CCSPlayerController teamPlayer in PlayerManager.GetTeamPlayers())
		{
			if (teamPlayer.Team == winner)
			{
				PlayerManager.GetOrAdd(teamPlayer).Stats.RoundsWon++;
			}
		}
	}

	private static bool IsWarmup()
	{
		CCSGameRulesProxy? gameRules = _gameRules;
		if ((!((gameRules != null) ? new bool?(((CEntityInstance)gameRules).IsValid) : ((bool?)null))) ?? true)
		{
			_gameRules = Utilities.FindAllEntitiesByDesignerName<CCSGameRulesProxy>("cs_gamerules").FirstOrDefault();
		}
		CCSGameRulesProxy? gameRules2 = _gameRules;
		bool? flag;
		if (gameRules2 == null)
		{
			flag = null;
		}
		else
		{
			CCSGameRules gameRules3 = gameRules2.GameRules;
			flag = ((gameRules3 != null) ? new bool?(gameRules3.WarmupPeriod) : ((bool?)null));
		}
		bool? flag2 = flag;
		return flag2 == true;
	}
}
