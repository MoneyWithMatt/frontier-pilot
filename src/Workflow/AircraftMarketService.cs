using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

public sealed class AircraftMarketService(IEconomyStateStore store, AircraftFleetViewModel fleet,
    Func<IReadOnlyList<AircraftTypeBinding>> bindings, AircraftMarketPolicy? configured = null, Func<DateTimeOffset>? clock = null)
{
    private DateTimeOffset Now=>clock?.Invoke()??DateTimeOffset.UtcNow;
    private readonly AircraftMarketPolicy policy = configured ?? new();
    public AircraftMarketPolicy Policy => policy;
    public EconomyWorld? World { get; private set; }
    public async Task RefreshAsync(CancellationToken token = default)
    {
        policy.Validate();
        var w = await store.LoadAsync(token).ConfigureAwait(false);
        if(w is null)return; // Career initialization owns the opening economy.
        if(w.AircraftListings.Count==0)
        {
            var listings=new List<AircraftMarketListing>();
            foreach(var type in CompanyAircraft.Types)
            {
                var scale=type.Id switch {"c152"=>1m,"savage-cub"=>1.2m,"pa28"=>1.6m,"bonanza"=>2.5m,"baron-g58"=>3.5m,"c208"=>4m,"vision-jet"=>12m,_=>5m};
                foreach(var kind in Enum.GetValues<AircraftOfferKind>())
                {
                    var id="market-"+type.Id+"-"+kind.ToString().ToLowerInvariant();
                    listings.Add(new(id,Guid.NewGuid(),type.Id,type.Name,kind,
                        decimal.Round(policy.EntryUsedPrice*scale*policy.PriceMultiplier*(kind==AircraftOfferKind.New?1.8m:1),2),
                        decimal.Round(policy.EntryHourlyRate*(decimal)Math.Sqrt((double)scale)*policy.PriceMultiplier,2),
                        kind==AircraftOfferKind.New?0:350+(double)scale*120,kind==AircraftOfferKind.New?1:.78+(double)(scale%3)/100,
                        type.PrototypeDispatchKilograms,null,type.Enabled,
                        type.Enabled?"Installation unverified. Confirm the exact loaded type in Career / Settings before acquiring. Cargo budget is a game dispatch limit; passenger capacity requires a reviewed configuration. Condition is a game estimate; native failures unavailable.":"Coming Soon: no qualified cargo/platform mission integration. Acquisition disabled."));
                }
            }
            await store.ApplyAsync(world=>AircraftMarketKernel.Initialize(world,listings),token).ConfigureAwait(false);
        }
        w=await store.LoadAsync(token).ConfigureAwait(false) ?? throw new IOException("Market state disappeared.");
        fleet.ReconcileIndependentAircraft(w);
        foreach(var a in w.IndependentAircraft.Where(x=>x.Rental&&x.ReturnedUtc is null))
        {
            var seconds=fleet.FindAirframe(a.AirframeId)?.ObservedAirborneSeconds??a.BilledSeconds;
            await store.ApplyAsync(current=>AircraftMarketKernel.Bill(current,a.AirframeId,seconds,Now),token).ConfigureAwait(false);
        }
        World=await store.LoadAsync(token).ConfigureAwait(false);
        fleet.ReconcileIndependentAircraft(World!);
    }
    public async Task AcquireAsync(string listingId,CancellationToken token=default,string? companyId=null)
    {
        await RefreshAsync(token).ConfigureAwait(false);
        var l=World!.AircraftListings.Single(x=>x.Id==listingId);
        if(!bindings().Any(b=>b.AircraftTypeId==l.TypeId))throw new InvalidOperationException("Load this aircraft in MSFS and confirm its exact type in Career / Settings first. No installation or compatibility is inferred.");
        await store.ApplyAsync(w=>AircraftMarketKernel.Acquire(w,listingId,EmployedCargoPrototype.PlayerId,Now,policy.EntryDeposit,companyId),token).ConfigureAwait(false);
        await RefreshAsync(token).ConfigureAwait(false);
    }
    public async Task ReturnAsync(Guid id,CancellationToken token=default)
    {
        await RefreshAsync(token).ConfigureAwait(false);
        if(fleet.FindAirframe(id)?.Latest?.Telemetry.IsOnGround==false || fleet.Selected?.Id==id&&fleet.IsSelectedAirborne)throw new InvalidOperationException("Land before returning this rental.");
        await store.ApplyAsync(w=>AircraftMarketKernel.Return(w,id,Now),token).ConfigureAwait(false);
        await RefreshAsync(token).ConfigureAwait(false);
    }
}
