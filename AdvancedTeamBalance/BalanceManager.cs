using System;
using System.Collections.Generic;
using System.Linq;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public static class BalanceManager
{
	private const double Epsilon = 0.0001;
	private const int HumanBotValue = 3;
	private const int MaxBotStackGap = 2;

	private static PluginConfig _config;

	public static void Initialize(PluginConfig config)
	{
		_config = config;
	}

	public static double GetRating(PlayerStats stats, string balanceMode)
	{
		return balanceMode.ToLowerInvariant() switch
		{
			"kd" => stats.KDRatio, 
			"score" => stats.Score, 
			"winrate" => stats.WinRate, 
			_ => stats.KDARatio, 
		};
	}

	public static BalancePlan ComputeBalancePlan(List<PlayerSnapshot> players, int tWinStreak, int ctWinStreak, bool allowAliveMoves, bool sizeOnly)
	{
		BalancePlan balancePlan = new BalancePlan();
		List<PlayerSnapshot> list = players.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team == 2;
		}).ToList();
		List<PlayerSnapshot> list2 = players.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team == 3;
		}).ToList();
		var hasBots = players.Exists(p => p.IsBot);
		var humansDiffer = HumanCount(list) != HumanCount(list2);
		if (hasBots && humansDiffer)
			PlanStrengthBotMoves(balancePlan, list, list2, allowAliveMoves);

		if (hasBots && !humansDiffer)
			PlanKillBotMoves(balancePlan, list, list2, allowAliveMoves);

		if (hasBots)
			PlanCarryBotMoves(balancePlan, list, list2, allowAliveMoves);

		if (!hasBots)
			PlanSizeMoves(balancePlan, list, list2, allowAliveMoves, sizeOnly, keepKillGapSmall: false);

		if (!sizeOnly && !hasBots)
			PlanSkillSwaps(balancePlan, list, list2, tWinStreak, ctWinStreak, allowAliveMoves);

		balancePlan.ProjectedGap = Math.Abs(Average(list) - Average(list2));
		return balancePlan;
	}

	public static BalancePlan ComputeScramblePlan(List<PlayerSnapshot> players, string mode)
	{
		BalancePlan balancePlan = new BalancePlan();
		List<PlayerSnapshot> list = players.Where((PlayerSnapshot p) => !p.IsExempt).ToList();
		if (list.Count < 2)
		{
			return balancePlan;
		}
		int num = (players.Count + 1) / 2;
		int num2 = Enumerable.Count(players, (PlayerSnapshot p) =>
		{
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Invalid comparison between Unknown and I4
			return p.IsExempt && (int)p.Team == 2;
		});
		int num3 = Math.Clamp(num - num2, 0, list.Count);
		List<PlayerSnapshot> source;
		List<PlayerSnapshot> source2;
		if (mode.Equals("Skill", StringComparison.OrdinalIgnoreCase))
		{
			(source, source2) = DealBySkill(players, list, num3);
		}
		else
		{
			PlayerSnapshot[] array = list.ToArray();
			Random.Shared.Shuffle(array);
			source = array.Take(num3).ToList();
			source2 = array.Skip(num3).ToList();
		}
		foreach (PlayerSnapshot item in source.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team != 2;
		}))
		{
			balancePlan.Moves.Add(new PlannedMove(item, (CsTeam)2, MoveReason.Scramble));
		}
		foreach (PlayerSnapshot item2 in source2.Where((PlayerSnapshot p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			return (int)p.Team != 3;
		}))
		{
			balancePlan.Moves.Add(new PlannedMove(item2, (CsTeam)3, MoveReason.Scramble));
		}
		return balancePlan;
	}

	private static (List<PlayerSnapshot> ToT, List<PlayerSnapshot> ToCt) DealBySkill(List<PlayerSnapshot> all, List<PlayerSnapshot> movable, int slotsT)
	{
		List<PlayerSnapshot> list = new List<PlayerSnapshot>();
		List<PlayerSnapshot> list2 = new List<PlayerSnapshot>();
		int num = movable.Count - slotsT;
		double num2 = all.Where((PlayerSnapshot p) =>
		{
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Invalid comparison between Unknown and I4
			return p.IsExempt && (int)p.Team == 2;
		}).Sum((PlayerSnapshot p) => p.Rating);
		double num3 = all.Where((PlayerSnapshot p) =>
		{
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Invalid comparison between Unknown and I4
			return p.IsExempt && (int)p.Team == 3;
		}).Sum((PlayerSnapshot p) => p.Rating);
		foreach (PlayerSnapshot item in from p in movable
			orderby p.Rating descending, p.SteamId
			select p)
		{
			if (slotsT > 0 && (num == 0 || num2 <= num3))
			{
				list.Add(item);
				num2 += item.Rating;
				slotsT--;
			}
			else
			{
				list2.Add(item);
				num3 += item.Rating;
				num--;
			}
		}
		return (ToT: list, ToCt: list2);
	}

	private static int EffectiveMaxDifference(int totalPlayers)
	{
		return Math.Max(_config.TeamSwitch.MaxTeamSizeDifference, totalPlayers % 2);
	}

	private static void PlanSizeMoves(BalancePlan plan, List<PlayerSnapshot> t, List<PlayerSnapshot> ct, bool allowAliveMoves, bool sizeOnly, bool keepKillGapSmall)
	{
		int num = EffectiveMaxDifference(t.Count + ct.Count);
		while (Math.Abs(t.Count - ct.Count) > num)
		{
			CsTeam dest;
			List<PlayerSnapshot> smaller;
			List<PlayerSnapshot> larger;
			if (t.Count <= ct.Count)
			{
				smaller = t;
				larger = ct;
				dest = CsTeam.Terrorist;
			}
			else
			{
				smaller = ct;
				larger = t;
				dest = CsTeam.CounterTerrorist;
			}
			PlayerSnapshot? playerSnapshot = PickSizeMoveCandidate(larger, smaller, allowAliveMoves, sizeOnly, keepKillGapSmall);
			if (playerSnapshot == null)
			{
				Log.Debug("Size balance: no movable candidates left, teams stay uneven");
				break;
			}
			larger.Remove(playerSnapshot);
			smaller.Add(playerSnapshot with { Team = dest });
			plan.Moves.Add(new PlannedMove(playerSnapshot, dest, MoveReason.TeamSize));
			plan.SizeMoves++;
		}
	}

	private static PlayerSnapshot? PickSizeMoveCandidate(List<PlayerSnapshot> source, List<PlayerSnapshot> dest, bool allowAliveMoves, bool sizeOnly, bool keepKillGapSmall)
	{
		List<PlayerSnapshot> list = source.Where((PlayerSnapshot p) => p.IsMovable && (allowAliveMoves || !p.IsAlive)).ToList();
		if (list.Count == 0)
		{
			list = source.Where((PlayerSnapshot p) => !p.IsExempt && (allowAliveMoves || !p.IsAlive)).ToList();
			if (list.Count == 0)
				return null;
			Log.Debug("Size balance: overriding switch protection to satisfy the size limit");
		}

		if (keepKillGapSmall)
		{
			var threshold = KillThreshold();
			var sourceKills = TeamKills(source);
			var destKills = TeamKills(dest);
			list = list.Where(p => Math.Abs((sourceKills - p.Kills) - (destKills + p.Kills)) < threshold).ToList();
			if (list.Count == 0)
				return null;
		}

		if (sizeOnly)
		{
			return (from p in list
				orderby (p.IsBot ? 0 : 1), p.RoundsOnTeam, p.Slot
				select p).First();
		}
		return (from p in list
			orderby SimulatedGapAfterMove(source, dest, p), p.RoundsOnTeam, p.Slot
			select p).First();
	}

	private static bool CanShiftBot(List<PlayerSnapshot> source, List<PlayerSnapshot> dest) =>
		Math.Abs((source.Count - 1) - (dest.Count + 1)) <= MaxBotStackGap;

	private static int HumanCount(List<PlayerSnapshot> team)
	{
		var count = 0;
		foreach (var player in team)
		{
			if (!player.IsBot)
				count++;
		}
		return count;
	}

	private static int TeamStrength(List<PlayerSnapshot> team)
	{
		var strength = 0;
		foreach (var player in team)
			strength += player.IsBot ? 1 : HumanBotValue;
		return strength;
	}

	private static void PlanStrengthBotMoves(BalancePlan plan, List<PlayerSnapshot> t, List<PlayerSnapshot> ct, bool allowAliveMoves)
	{
		while (Math.Abs(TeamStrength(t) - TeamStrength(ct)) > 1)
		{
			var tStronger = TeamStrength(t) > TeamStrength(ct);
			var strong = tStronger ? t : ct;
			var weak = tStronger ? ct : t;
			var dest = tStronger ? CsTeam.CounterTerrorist : CsTeam.Terrorist;
			if (!CanShiftBot(strong, weak))
				break;
			var bot = PickStrengthBot(strong, allowAliveMoves);
			if (bot == null)
				break;

			strong.Remove(bot);
			weak.Add(bot with { Team = dest });
			plan.Moves.Add(new PlannedMove(bot, dest, MoveReason.Kills));
			plan.BotMoves++;
		}
	}

	private static PlayerSnapshot? PickStrengthBot(List<PlayerSnapshot> strong, bool allowAliveMoves)
	{
		if (strong.Count <= 1)
			return null;

		PlayerSnapshot? best = null;
		foreach (var player in strong)
		{
			if (!player.IsBot || !player.IsMovable)
				continue;
			if (!allowAliveMoves && player.IsAlive)
				continue;
			if (best == null
				|| player.Kills < best.Kills
				|| (player.Kills == best.Kills && player.Slot < best.Slot))
				best = player;
		}
		return best;
	}

	private static int KillThreshold() => Math.Max(0, _config.Balancing.KillDifferenceThreshold);

	private static int KillGap(List<PlayerSnapshot> t, List<PlayerSnapshot> ct) =>
		Math.Abs(TeamKills(t) - TeamKills(ct));

	private static int TeamKills(List<PlayerSnapshot> team)
	{
		var kills = 0;
		foreach (var player in team)
			kills += player.Kills;
		return kills;
	}

	private static void PlanKillBotMoves(BalancePlan plan, List<PlayerSnapshot> t, List<PlayerSnapshot> ct, bool allowAliveMoves)
	{
		var threshold = KillThreshold();
		if (threshold <= 0)
			return;

		while (KillGap(t, ct) >= threshold)
		{
			if (TeamKills(t) == TeamKills(ct))
				break;

			var tAhead = TeamKills(t) > TeamKills(ct);
			var strong = tAhead ? t : ct;
			var weak = tAhead ? ct : t;
			var dest = tAhead ? CsTeam.CounterTerrorist : CsTeam.Terrorist;
			if (!CanShiftBot(strong, weak))
				break;
			var bot = PickKillBot(strong, weak, allowAliveMoves);
			if (bot == null)
				break;

			strong.Remove(bot);
			weak.Add(bot with { Team = dest });
			plan.Moves.Add(new PlannedMove(bot, dest, MoveReason.Kills));
			plan.BotMoves++;
		}
	}

	private static PlayerSnapshot? PickKillBot(List<PlayerSnapshot> strong, List<PlayerSnapshot> weak, bool allowAliveMoves)
	{
		if (strong.Count <= 1)
			return null;

		PlayerSnapshot? best = null;
		var bestGap = int.MaxValue;
		var strongKills = TeamKills(strong);
		var weakKills = TeamKills(weak);

		foreach (var player in strong)
		{
			if (!player.IsBot || !player.IsMovable)
				continue;
			if (!allowAliveMoves && player.IsAlive)
				continue;

			var gap = Math.Abs((strongKills - player.Kills) - (weakKills + player.Kills));
			if (best == null
				|| gap < bestGap
				|| (gap == bestGap && player.Kills < best.Kills)
				|| (gap == bestGap && player.Kills == best.Kills && player.Slot < best.Slot))
			{
				best = player;
				bestGap = gap;
			}
		}

		return best;
	}

	private static int CarryLead(List<PlayerSnapshot> t, List<PlayerSnapshot> ct)
	{
		var topHuman = 0;
		var topBot = 0;
		var sawHuman = false;
		foreach (var player in t.Concat(ct))
		{
			if (player.IsBot)
				topBot = Math.Max(topBot, player.Kills);
			else
			{
				sawHuman = true;
				topHuman = Math.Max(topHuman, player.Kills);
			}
		}
		return sawHuman ? topHuman - topBot : 0;
	}

	private static void PlanCarryBotMoves(BalancePlan plan, List<PlayerSnapshot> t, List<PlayerSnapshot> ct, bool allowAliveMoves)
	{
		var threshold = KillThreshold();
		if (threshold <= 0)
			return;

		while (CarryLead(t, ct) >= threshold)
		{
			var carry = TopHuman(t, ct);
			if (carry == null)
				break;

			var strong = carry.Team == CsTeam.Terrorist ? t : ct;
			var weak = carry.Team == CsTeam.Terrorist ? ct : t;
			var dest = carry.Team == CsTeam.Terrorist ? CsTeam.CounterTerrorist : CsTeam.Terrorist;
			if (!CanShiftBot(strong, weak))
				break;
			var bot = PickKillBot(strong, weak, allowAliveMoves);
			if (bot == null)
				break;

			strong.Remove(bot);
			weak.Add(bot with { Team = dest });
			plan.Moves.Add(new PlannedMove(bot, dest, MoveReason.Kills));
			plan.BotMoves++;
		}
	}

	private static PlayerSnapshot? TopHuman(List<PlayerSnapshot> t, List<PlayerSnapshot> ct)
	{
		PlayerSnapshot? best = null;
		foreach (var player in t.Concat(ct))
		{
			if (player.IsBot)
				continue;
			if (best == null || player.Kills > best.Kills || (player.Kills == best.Kills && player.Slot < best.Slot))
				best = player;
		}
		return best;
	}

	private static double SimulatedGapAfterMove(List<PlayerSnapshot> source, List<PlayerSnapshot> dest, PlayerSnapshot mover)
	{
		double num = Average(source.Where((PlayerSnapshot p) => p.Slot != mover.Slot));
		double num2 = Average(dest.Append(mover));
		return Math.Abs(num - num2);
	}

	private static void PlanSkillSwaps(BalancePlan plan, List<PlayerSnapshot> t, List<PlayerSnapshot> ct, int tWinStreak, int ctWinStreak, bool allowAliveMoves)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		int maxSkillSwapsPerRound = _config.TeamSwitch.MaxSkillSwapsPerRound;
		if (maxSkillSwapsPerRound <= 0 || t.Count == 0 || ct.Count == 0 || Math.Abs(t.Count - ct.Count) > EffectiveMaxDifference(t.Count + ct.Count))
		{
			return;
		}
		(CsTeam LosingTeam, int Percent) tuple = ResolveBoost(tWinStreak, ctWinStreak);
		CsTeam item = tuple.LosingTeam;
		int item2 = tuple.Percent;
		double boostFactor = 1.0 + (double)item2 / 100.0;
		plan.BoostPercent = (((int)item != 0) ? item2 : 0);
		double num = Objective(Average(t), Average(ct), item, boostFactor, out var scale);
		if (num / scale <= _config.Balancing.SkillDifferenceThreshold)
		{
			return;
		}
		for (int i = 0; i < maxSkillSwapsPerRound; i++)
		{
			(PlayerSnapshot, PlayerSnapshot, double)? tuple2 = FindBestSwap(t, ct, item, boostFactor);
			if (!tuple2.HasValue || tuple2.Value.Item3 >= num - 0.0001)
			{
				break;
			}
			var (playerSnapshot, playerSnapshot2, _) = tuple2.Value;
			t.Remove(playerSnapshot);
			ct.Remove(playerSnapshot2);
			t.Add(playerSnapshot2 with
			{
				Team = (CsTeam)2
			});
			ct.Add(playerSnapshot with
			{
				Team = (CsTeam)3
			});
			plan.Moves.Add(new PlannedMove(playerSnapshot, (CsTeam)3, MoveReason.Skill));
			plan.Moves.Add(new PlannedMove(playerSnapshot2, (CsTeam)2, MoveReason.Skill));
			plan.SkillSwaps++;
			num = Objective(Average(t), Average(ct), item, boostFactor, out scale);
			if (num / scale <= _config.Balancing.SkillDifferenceThreshold)
			{
				break;
			}
		}
	}

	private static (PlayerSnapshot FromT, PlayerSnapshot FromCt, double NewGap)? FindBestSwap(List<PlayerSnapshot> t, List<PlayerSnapshot> ct, CsTeam losingTeam, double boostFactor)
	{
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		double num = t.Sum((PlayerSnapshot p) => p.Rating);
		double num2 = ct.Sum((PlayerSnapshot p) => p.Rating);
		(PlayerSnapshot, PlayerSnapshot, double)? result = null;
		foreach (PlayerSnapshot item in t)
		{
			if (!item.IsMovable)
			{
				continue;
			}
			foreach (PlayerSnapshot item2 in ct)
			{
				if (item2.IsMovable)
				{
					double avgT = (num - item.Rating + item2.Rating) / (double)t.Count;
					double avgCt = (num2 - item2.Rating + item.Rating) / (double)ct.Count;
					double num3 = Objective(avgT, avgCt, losingTeam, boostFactor, out var _);
					if (!result.HasValue || num3 < result.Value.Item3)
					{
						result = (item, item2, num3);
					}
				}
			}
		}
		return result;
	}

	private static double Objective(double avgT, double avgCt, CsTeam losingTeam, double boostFactor, out double scale)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Invalid comparison between Unknown and I4
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		if ((int)losingTeam == 2)
		{
			avgCt *= boostFactor;
		}
		else if ((int)losingTeam == 3)
		{
			avgT *= boostFactor;
		}
		scale = Math.Max(Math.Max(avgT, avgCt), 0.0001);
		return Math.Abs(avgT - avgCt);
	}

	private static (CsTeam LosingTeam, int Percent) ResolveBoost(int tWinStreak, int ctWinStreak)
	{
		int boostAfterLoseStreak = _config.Balancing.BoostAfterLoseStreak;
		if (boostAfterLoseStreak <= 0)
		{
			return (LosingTeam: (CsTeam)0, Percent: 0);
		}
		if (ctWinStreak >= boostAfterLoseStreak)
		{
			return (LosingTeam: (CsTeam)2, Percent: BoostPercentFor(ctWinStreak));
		}
		if (tWinStreak >= boostAfterLoseStreak)
		{
			return (LosingTeam: (CsTeam)3, Percent: BoostPercentFor(tWinStreak));
		}
		return (LosingTeam: (CsTeam)0, Percent: 0);
	}

	private static int BoostPercentFor(int loseStreak)
	{
		if (!_config.Balancing.ProgressiveBoost || _config.Balancing.BoostTiers.Count == 0)
		{
			return _config.Balancing.BoostPercentage;
		}
		int num = 0;
		foreach (KeyValuePair<int, int> item in _config.Balancing.BoostTiers.OrderBy((KeyValuePair<int, int> x) => x.Key))
		{
			if (loseStreak >= item.Key)
			{
				num = item.Value;
			}
		}
		if (num <= 0)
		{
			return _config.Balancing.BoostPercentage;
		}
		return num;
	}

	private static double Average(IEnumerable<PlayerSnapshot> players)
	{
		double num = 0.0;
		int num2 = 0;
		foreach (PlayerSnapshot player in players)
		{
			num += player.Rating;
			num2++;
		}
		if (num2 != 0)
		{
			return num / (double)num2;
		}
		return 0.0;
	}
}
