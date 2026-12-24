using RimWorld;
using Verse;

namespace VanillaGravshipExpanded;

public class CompFacility_Astropurifier : CompFacility
{
    private CompBreakdownable compBreakdownable;
    private bool active = true;

    // Vanilla only checks for power, which the astropurifier doesn't use, so there's no need to call base.
    // Updated when ticking, so the linked synthesizers are always notified when it changes.
    public override bool CanBeActive => active;

    private bool ShouldBeActive => compBreakdownable is not { BrokenDown: true };

    public override void PostPostMake()
    {
        base.PostPostMake();
        InitializeComps();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            InitializeComps();
    }

    private void InitializeComps() => compBreakdownable = parent.GetComp<CompBreakdownable>();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        OnLinkAdded += Notify_LinkAdded;
        OnLinkRemoved += Notify_LinkRemoved;

        // Base links the buildings, so the state needs to be correct before that.
        active = ShouldBeActive;
        base.PostSpawnSetup(respawningAfterLoad);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // Unlinks all buildings, so unsubscribe only after it's done.
        base.PostDeSpawn(map, mode);

        OnLinkAdded -= Notify_LinkAdded;
        OnLinkRemoved -= Notify_LinkRemoved;
    }

    public override void CompTickInterval(int delta)
    {
        base.CompTickInterval(delta);

        var shouldBeActive = ShouldBeActive;
        if (active == shouldBeActive)
            return;

        active = shouldBeActive;
        foreach (var building in LinkedBuildings)
            building.TryGetComp<CompResourceTrader_AstrofuelSynthesizer>()?.UpdateBaseConsumption();
    }

    private void Notify_LinkAdded(CompFacility facility, Thing link) => link.TryGetComp<CompResourceTrader_AstrofuelSynthesizer>()?.Notify_LinkAdded(this);

    private void Notify_LinkRemoved(CompFacility facility, Thing link) => link.TryGetComp<CompResourceTrader_AstrofuelSynthesizer>()?.Notify_LinkRemoved(this);
}