using System.Collections.Generic;
using System.Linq;
using RimWorld;
using VEF.CacheClearing;
using Verse;

namespace VanillaGravshipExpanded
{
    public static class GravheatUtility
    {
		private static readonly Dictionary<Room, bool> protectedByAbsorberCache = [];
		private static int protectedByAbsorberCacheTick = -1;

		static GravheatUtility() => ClearCaches.clearCacheTypes.Add(typeof(GravheatUtility));

		public static bool IsRoomProtectedByGravheatAbsorber(Room room)
		{
			if (protectedByAbsorberCacheTick != Find.TickManager.TicksGame)
			{
				protectedByAbsorberCacheTick = Find.TickManager.TicksGame;
				protectedByAbsorberCache.Clear();
			}
			if (protectedByAbsorberCache.TryGetValue(room, out var cached))
			{
				return cached;
			}

			cached = ComputeIsRoomProtectedByGravheatAbsorber(room);
			protectedByAbsorberCache[room] = cached;
			return cached;
		}

		private static bool ComputeIsRoomProtectedByGravheatAbsorber(Room room)
		{
			if (room == null || room.UsesOutdoorTemperature)
				return false;

			var map = room.Map;
			if (map == null || !map.Biome.inVacuum)
				return false;

			if (!map.gameConditionManager.ConditionIsActive(VGEDefOf.VGE_SpaceSolarFlare))
				return false;

			foreach (var thing in map.listerThings.ThingsOfDef(VGEDefOf.VGE_GravheatAbsorber))
			{
				var absorber = thing.TryGetComp<CompGravheatAbsorber>();
				if (absorber != null && absorber.CanBeOn(out Building_GravEngine engine)
					&& engine.ValidSubstructure.Contains(room.Cells.First()))
				{
					return true;
				}
			}
			return false;
		}
    }
}
