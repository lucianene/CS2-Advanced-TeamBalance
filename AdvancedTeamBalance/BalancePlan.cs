using System.Collections.Generic;

namespace AdvancedTeamBalance;

public sealed class BalancePlan
{
	public List<PlannedMove> Moves { get; } = new List<PlannedMove>();

	public int SizeMoves { get; internal set; }

	public int SkillSwaps { get; internal set; }

	public int BotMoves { get; internal set; }

	public int BoostPercent { get; internal set; }

	public double ProjectedGap { get; internal set; }

	public bool IsEmpty => Moves.Count == 0;
}
