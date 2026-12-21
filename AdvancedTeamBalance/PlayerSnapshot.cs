using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public sealed record PlayerSnapshot(
	ulong SteamId,
	int Slot,
	string Name,
	CsTeam Team,
	double Rating,
	int Kills,
	bool IsBot,
	bool IsAlive,
	bool IsExempt,
	bool IsMovable,
	int RoundsOnTeam);
