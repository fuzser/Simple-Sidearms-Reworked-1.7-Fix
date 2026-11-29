using HarmonyLib;
using RimWorld;
using RimWorld.Planet;

namespace Dreadarm.SimpleSidearms.Intercepts;

[HarmonyPatch(typeof(TradeDeal), "TryExecute")]
public static class TradeDeal_TryExecute
{
	[HarmonyPostfix]
	public static void Postfix(bool actuallyTraded)
	{
		if (actuallyTraded && SimpleSidearms.Settings.HideSidearmsInCaravanDialogs)
		{
			Caravan caravan = TradeSession.playerNegotiator?.GetCaravan();
			if (caravan != null)
			{
				CaravanUtility.TransferWeaponsToCorrectInventory(caravan.PawnsListForReading);
			}
		}
	}
}
