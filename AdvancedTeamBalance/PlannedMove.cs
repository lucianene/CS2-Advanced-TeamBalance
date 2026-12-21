using CounterStrikeSharp.API.Modules.Utils;

namespace AdvancedTeamBalance;

public sealed record PlannedMove(PlayerSnapshot Player, CsTeam To, MoveReason Reason);
