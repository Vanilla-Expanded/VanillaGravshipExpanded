using PipeSystem;
using Verse;

namespace VanillaGravshipExpanded;

public class CompResourceTrader_AstrofuelSynthesizer : CompResourceTrader
{
    public CompFacility_Astropurifier astropurifier;

    public void Notify_LinkAdded(CompFacility_Astropurifier facility)
    {
        if (astropurifier == facility)
            return;

        astropurifier = facility;
        UpdateBaseConsumption();
    }

    public void Notify_LinkRemoved(CompFacility_Astropurifier facility)
    {
        if (astropurifier != facility)
            return;

        astropurifier = null;
        UpdateBaseConsumption();
    }

    public void UpdateBaseConsumption()
    {
        BaseConsumption = astropurifier is { CanBeActive: true } ? Props.consumptionPerTick / 2f : Props.consumptionPerTick;

        // Update display stats
        // The net is null if the synthesizer is despawning, as it's unregistered from the net before its facilities are unlinked.
        // No need to dirty anything then, since registering to a net again will dirty its producers.
        PipeNet?.producersDirty = true;
    }

    protected override void HandleRefuelableTicking(float baseFuelConsumptionRate)
    {
        if (astropurifier is { CanBeActive: true })
            baseFuelConsumptionRate /= 4f;

        base.HandleRefuelableTicking(baseFuelConsumptionRate);
    }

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

    private void InitializeComps()
    {
        ((CompRefuelable_AstrofuelSynthesizer)compRefuelable).synthesizer = this;
    }
}