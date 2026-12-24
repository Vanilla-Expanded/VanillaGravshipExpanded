using RimWorld;
using Verse;
using System.Collections.Generic;
using UnityEngine;

namespace VanillaGravshipExpanded
{
    public class CompGravMaintainable : ThingComp
    {
        public const float MaintenanceAfterBreakdown = 0.05f;

        public CompProperties_GravMaintainable Props => props as CompProperties_GravMaintainable;

        public float maintenance = 1;
        public CompBreakdownable compBreakdownable;
        public bool maintenanceFalls;
        public bool maintenanceEnabled = true;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref this.maintenance, "maintenance", 1, false);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
                InitializeComps();
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            InitializeComps();
        }

        private void InitializeComps()
        {
            // Initialize comps from ExposeData and PostMake to best handle minifiable stuff, handling it the same way as vanilla does it.
            // This ensures we only need to grab the comp once (when building is made or game loaded), rather than every time it spawns.
            compBreakdownable = this.parent.GetComp<CompBreakdownable>();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);


            FleckSystem system = parent.Map.flecks.CreateFleckSystemFor(VGEDefOf.VGE_MaintenanceSmoke);
            system.Prewarm(VGEDefOf.VGE_MaintenanceSmoke.Lifetime, null, delegate
            {
                EmissionTick(system);
            });
            parent.Map.flecks.HandOverSystem(system);

            if (parent.Map != null)
            {
                MaintenanceAndDeterioration_MapComponent.GetCompFast(parent.Map)?.AddMaintainableToMap(this.parent);
            }

            LongEventHandler.ExecuteWhenFinished(UpdateRequiresMaintenance);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            // Handles destroying, uninstalling, and leaving on a gravship. The parent's map is already null here.
            MaintenanceAndDeterioration_MapComponent.GetCompFast(map)?.RemoveMaintainableFromMap(this.parent);
        }

        public override void CompTickInterval(int delta)
        {
            if (!parent.Spawned)
                return;

            if (this.parent.IsHashIntervalTick(GenTicks.TickLongInterval, delta))
            {
                TickInterval();
            }
        }

        public override void CompTick()
        {
            if (!parent.Spawned)
                return;

            EmissionTick(parent.Map.flecks);
        }

        public override void CompTickRare()
        {
            if (!parent.Spawned)
                return;

            if (this.parent.IsHashIntervalTick(GenTicks.TickLongInterval, GenTicks.TickRareInterval))
            {
                TickInterval();
            }
            EmissionTick(parent.Map.flecks);
        }


        public override void CompTickLong()
        {
            if (!parent.Spawned)
                return;

            TickInterval();
            EmissionTick(parent.Map.flecks);
        }

        protected virtual void TickInterval()
        {
            if (parent.IsHashIntervalTick(GenDate.TicksPerDay / 2, GenTicks.TickLongInterval))
                UpdateRequiresMaintenance();

            if (!maintenanceFalls)
                return;

            if (maintenance > 0)
            {
                maintenance -= (1f / 1800) * this.parent.GetStatValue(VGEDefOf.VGE_MaintenanceSensitivity) * GravshipsMod_Settings.maintenanceLossMultiplier;


            }

            if (maintenance <= 0)
            {
                maintenance = MaintenanceAfterBreakdown;
                Signal_Breakdown();
            }
        }

        public void Signal_Breakdown()
        {
            if (compBreakdownable != null)
            {
                compBreakdownable.DoBreakdown();
            }
          
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (Props.toggleMaintainGizmoEnabled && (maintenanceFalls || Props.toggleMaintainGizmoAlwaysEnabled))
            {
                yield return new Command_Toggle
                {
                    defaultLabel = Props.toggleMaintainLabelKey.Translate(),
                    defaultDesc = Props.toggleMaintainDescKey.Translate(),
                    icon = Props.ToggleMaintainGizmoIcon,
                    isActive = () => maintenanceEnabled,
                    toggleAction = () => maintenanceEnabled = !maintenanceEnabled,
                };
            }

            if (DebugSettings.ShowDevGizmos)
            {

                Command_Action command_Action_Debug = new Command_Action();
                command_Action_Debug.defaultLabel = "Set maintenance to 2%";
                command_Action_Debug.action = delegate
                {
                    maintenance = 0.02f;
                };
                yield return command_Action_Debug;

                Command_Action command_Action_Debug2 = new Command_Action();
                command_Action_Debug2.defaultLabel = "Reduce maintenance by 10%";
                command_Action_Debug2.action = delegate
                {
                    maintenance -= 0.1f;
                };
                yield return command_Action_Debug2;

            }



        }

        public override string CompInspectStringExtra()
        {
            if (maintenanceFalls)
                return "VGE_Maintenance".Translate(maintenance.ToStringPercent("F2"));
            return null;
        }

       

        private void EmissionTick(IFleckCreator fleckDestination)
        {
            if (maintenance >= Props.minMaintenanceForAlert || !maintenanceFalls)
            {
                return;
            }
            if (!(Rand.Value < Props.fleckEmissionRate))
            {
                return;
            }

            Vector3 vector = parent.TrueCenter() + new Vector3(0.5f, 0.0f, 0.5f) + Rand.InsideUnitCircleVec3 * 0.2f;
            if (vector.ToIntVec3().ShouldSpawnMotesAt(parent.Map))
            {
                FleckCreationData dataStatic = FleckMaker.GetDataStatic(vector, parent.Map, VGEDefOf.VGE_MaintenanceSmoke, 4);
                dataStatic.rotationRate = Rand.Range(-10, 10);
                dataStatic.velocityAngle = Rand.Range(-20, 20);
                dataStatic.velocitySpeed = Rand.Range(0.5f, 0.7f);
                if (fleckDestination is FleckSystem)
                {
                    dataStatic.spawnPosition.y = dataStatic.def.altitudeLayer.AltitudeFor(dataStatic.def.altitudeLayerIncOffset);
                }
                fleckDestination.CreateFleck(dataStatic);
            }
        }


        protected virtual void UpdateRequiresMaintenance()
        {
            if (!Props.maintenanceFallsOutsideSubstructure && parent.Spawned)
            {
                foreach (var pos in parent.OccupiedRect())
                {
                    if (!pos.SupportsStructureType(parent.Map, VGEDefOf.Substructure))
                    {
                        maintenanceFalls = false;
                        return;
                    }
                }
            }

            maintenanceFalls = true;
        }

        public virtual bool CanMaintain(Pawn pawn, bool forced)
        {
            return maintenanceEnabled || forced;
        }


    }


}

