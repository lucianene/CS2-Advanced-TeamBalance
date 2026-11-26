using CounterStrikeSharp.API.Core;

namespace AdvancedTeamBalance;

public class PluginConfig : BasePluginConfig
{
	public GeneralSettings General { get; set; } = new GeneralSettings();

	public TeamSwitchSettings TeamSwitch { get; set; } = new TeamSwitchSettings();

	public BalancingSettings Balancing { get; set; } = new BalancingSettings();

	public ScrambleSettings Scramble { get; set; } = new ScrambleSettings();

	public MessageSettings Messages { get; set; } = new MessageSettings();

	public AdminSettings Admin { get; set; } = new AdminSettings();

	public PluginConfig()
	{
		((BasePluginConfig)this).Version = 2;
	}
}
