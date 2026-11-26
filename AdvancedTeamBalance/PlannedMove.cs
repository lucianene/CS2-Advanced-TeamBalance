using System.Runtime.CompilerServices;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public sealed record PlannedMove(PlayerSnapshot Player, CsTeam To, MoveReason Reason)
{
	[CompilerGenerated]
	public void Deconstruct(out PlayerSnapshot Player, out CsTeam To, out MoveReason Reason)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected I4, but got Unknown
		Player = this.Player;
		To = (CsTeam)(int)this.To;
		Reason = this.Reason;
	}
}
