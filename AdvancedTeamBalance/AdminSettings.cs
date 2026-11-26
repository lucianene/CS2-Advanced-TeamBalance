namespace AdvancedTeamBalance;

public class AdminSettings
{
	public bool ExcludeAdmins { get; set; } = true;

	public string AdminExemptFlag { get; set; } = "@css/ban";

	public string AdminCommandFlag { get; set; } = "@css/generic";
}
