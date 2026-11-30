using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VanillaGravshipExpanded
{
	[HarmonyPatch(typeof(ThoughtWorker_Precept_HasAutomatedTurrets), nameof(ThoughtWorker_Precept_HasAutomatedTurrets.ResetStaticData))]
	public static class ThoughtWorker_Precept_HasAutomatedTurrets_ResetStaticData_Patch
	{
		public static readonly HashSet<ThingDef> CrewedOnlyGravTurretDefs = [];

		public static void Postfix()
		{
			CrewedOnlyGravTurretDefs.Clear();
			for (var i = ThoughtWorker_Precept_HasAutomatedTurrets.automatedTurretDefs.Count - 1; i >= 0; i--)
			{
				var def = ThoughtWorker_Precept_HasAutomatedTurrets.automatedTurretDefs[i];
				if (def.thingClass is null || !def.thingClass.SameOrSubclassOf<Building_GravshipTurret>())
				{
					continue;
				}
				CrewedOnlyGravTurretDefs.Add(def);
				ThoughtWorker_Precept_HasAutomatedTurrets.automatedTurretDefs.RemoveAt(i);
			}
		}
	}
}
