using System;

namespace AdvancedTeamBalance;

public class PlayerStats
{
	public int Kills { get; set; }

	public int Deaths { get; set; }

	public int Assists { get; set; }

	public int Score { get; set; }

	public int RoundsPlayed { get; set; }

	public int RoundsWon { get; set; }

	public double KDRatio => (double)Kills / (double)Math.Max(1, Deaths);

	public double KDARatio => ((double)Kills + (double)Assists * 0.5) / (double)Math.Max(1, Deaths);

	public double WinRate
	{
		get
		{
			if (RoundsPlayed != 0)
			{
				return (double)RoundsWon / (double)RoundsPlayed;
			}
			return 0.0;
		}
	}

	public void Reset()
	{
		Kills = 0;
		Deaths = 0;
		Assists = 0;
		Score = 0;
		RoundsPlayed = 0;
		RoundsWon = 0;
	}
}
