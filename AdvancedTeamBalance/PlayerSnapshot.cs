using System.Runtime.CompilerServices;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public sealed record PlayerSnapshot(ulong SteamId, string Name, CsTeam Team, double Rating, bool IsAlive, bool IsExempt, bool IsMovable, int RoundsOnTeam)
{
	[CompilerGenerated]
	public void Deconstruct(out ulong SteamId, out string Name, out CsTeam Team, out double Rating, out bool IsAlive, out bool IsExempt, out bool IsMovable, out int RoundsOnTeam)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected I4, but got Unknown
		SteamId = this.SteamId;
		Name = this.Name;
		Team = (CsTeam)(int)this.Team;
		Rating = this.Rating;
		IsAlive = this.IsAlive;
		IsExempt = this.IsExempt;
		IsMovable = this.IsMovable;
		RoundsOnTeam = this.RoundsOnTeam;
	}
}
