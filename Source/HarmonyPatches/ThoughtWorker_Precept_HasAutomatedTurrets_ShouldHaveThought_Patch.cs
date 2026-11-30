using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaGravshipExpanded
{
	[HarmonyPatch(typeof(ThoughtWorker_Precept_HasAutomatedTurrets), nameof(ThoughtWorker_Precept_HasAutomatedTurrets.ShouldHaveThought))]
	public static class ThoughtWorker_Precept_HasAutomatedTurrets_ShouldHaveThought_Patch
	{
		public static void Postfix(Pawn p, ref ThoughtState __result)
		{
			if (__result.Active || p.Faction is null || p.IsSlave)
			{
				return;
			}
			foreach (var map in Find.Maps)
			{
				foreach (var def in ThoughtWorker_Precept_HasAutomatedTurrets_ResetStaticData_Patch.CrewedOnlyGravTurretDefs)
				{
					foreach (var thing in map.listerThings.ThingsOfDef(def))
					{
						if (thing.Faction == p.Faction && thing is Building_GravshipTurret turret
							&& turret.linkedTerminal is Building_AutonomousTargeting core && core.MannedByPlayer)
						{
							__result = ThoughtState.ActiveDefault;
							return;
						}
					}
				}
			}
		}
	}
}
