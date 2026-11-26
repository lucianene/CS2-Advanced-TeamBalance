using System;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Translations;
using Microsoft.Extensions.Localization;

namespace AdvancedTeamBalance;

public static class ChatHelper
{
	public static void PrintLocalizedChat(CCSPlayerController? player, bool includePrefix, string key, params object[] args)
	{
		if ((CEntityInstance)(object)player == (CEntityInstance)null || !((CEntityInstance)player).IsValid || player.IsBot || ((CBasePlayerController)player).IsHLTV)
		{
			return;
		}
		IStringLocalizer localization = Plugin.Localization;
		if (localization == null)
		{
			Log.Warning("Localizer not ready, dropped message '" + key + "'");
			return;
		}
		object[] array;
		if (!includePrefix)
		{
			array = args;
		}
		else
		{
			Plugin? instance = Plugin.Instance;
			object obj = ((instance != null) ? StringExtensions.ReplaceColorTags(instance.Config.General.PluginTag) : null) ?? string.Empty;
			int num = 0;
			object[] array2 = new object[1 + args.Length];
			array2[num] = obj;
			num++;
			ReadOnlySpan<object> readOnlySpan = new ReadOnlySpan<object>(args);
			readOnlySpan.CopyTo(new Span<object>(array2).Slice(num, readOnlySpan.Length));
			num += readOnlySpan.Length;
			array = array2;
		}
		object[] array3 = array;
		try
		{
			player.PrintToChat(LocalizerExtensions.ForPlayer(localization, player, key, array3));
		}
		catch (Exception ex)
		{
			Log.Warning("Failed to print translation '" + key + "': " + ex.Message);
		}
	}

	public static void PrintLocalizedChatAll(bool includePrefix, string key, params object[] args)
	{
		foreach (CCSPlayerController player in Utilities.GetPlayers())
		{
			PrintLocalizedChat(player, includePrefix, key, args);
		}
	}
}
