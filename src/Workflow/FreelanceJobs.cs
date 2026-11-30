using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

/// <summary>Additional demand providers publish through the existing recurring-demand and job lifecycle.</summary>
public interface IFreelanceDemandProvider
{
    EconomyTransition Configure(EconomyWorld world, DateTimeOffset utc);
}

public sealed class CareerFreelanceDemandProvider(EmployerDestinationCatalogue destinations) : IFreelanceDemandProvider
{
    public const string Broker="freelance-regional-exchange";
    public static bool IsExchange(string id)=>id==Broker||id.StartsWith(Broker+"-",StringComparison.Ordinal);
    public EconomyTransition Configure(EconomyWorld world,DateTimeOffset utc)
    {
        world.EnsureValid();
        var businesses=world.Businesses.ToList();var locations=world.Locations.ToList();var resources=world.Resources.ToList();
        var needs=world.Needs.ToList();var definitions=world.RecurringDemand.ToList();
        if(!businesses.Any(x=>x.Id==Broker))businesses.Add(new(Broker,"Regional freelance exchange",EconomicOwnerKind.System));
        var enabled=new HashSet<string>();
        foreach(var employer in CareerCatalogue.Employers)
        {
            var broker=Broker+"-"+employer.Category.ToLowerInvariant();
            if(!businesses.Any(x=>x.Id==broker))businesses.Add(new(broker,employer.Name+" · freelance",EconomicOwnerKind.System));
            var source=CompanyEmployment.Create(employer,destinations,utc);
            foreach(var l in source.Locations)if(!locations.Any(x=>x.Id==l.Id))locations.Add(l);
            foreach(var r in source.Resources)if(!resources.Any(x=>x.Id==r.Id))resources.Add(r);
            foreach(var d in source.RecurringDemand.Where(x=>x.IsEnabled))
            {
                var need="freelance-"+d.NeedId;var id="freelance-"+d.Id;enabled.Add(id);
                var quantity=Math.Min(10,d.PreferredShipmentQuantity); // Entry aircraft can carry one offer; larger aircraft combine consignments.
                var original=source.Needs.Single(x=>x.Id==d.NeedId);
                if(!needs.Any(x=>x.Id==need))needs.Add(original with {Id=need,TargetQuantity=quantity});
                var a=destinations.Find(d.OriginLocationId)?.ApproximateCoordinates;
                var b=destinations.Find(d.DestinationLocationId)?.ApproximateCoordinates;
                var hours=a is null||b is null ? .5 : Geodesy.Inverse(new(a.Latitude,a.Longitude),new(b.Latitude,b.Longitude)).DistanceMeters/1852/120;
                var reward=decimal.Round(Math.Max(350,(decimal)hours*700),2);
                var offer=d with {Id=id,NeedId=need,IdStem="freelance-"+d.IdStem,PreferredShipmentQuantity=quantity,
                    PaymentAmount=reward,FundingBusinessId=broker,EmployerBusinessId=broker,DesiredAvailableOffers=1};
                var index=definitions.FindIndex(x=>x.Id==id);
                if(index<0)definitions.Add(offer);else definitions[index]=offer;
            }
        }
        for(var i=0;i<definitions.Count;i++)if(definitions[i].Id.StartsWith("freelance-",StringComparison.Ordinal))definitions[i]=definitions[i] with {IsEnabled=enabled.Contains(definitions[i].Id)};
        if(businesses.SequenceEqual(world.Businesses)&&locations.SequenceEqual(world.Locations)&&resources.SequenceEqual(world.Resources)&&needs.SequenceEqual(world.Needs)&&definitions.SequenceEqual(world.RecurringDemand))return new(world,false);
        return new((world with {Revision=world.Revision+1,Businesses=businesses,Locations=locations,Resources=resources,Needs=needs,RecurringDemand=definitions}).EnsureValid(),true);
    }
}

public sealed class FreelanceJobsService(IEconomyStateStore store, EmployedCargoJobsService presentation,
    Func<Guid?> aircraft, IEnumerable<IFreelanceDemandProvider> providers) : IEmployedCargoJobs
{
    public string StoragePath=>store.StoragePath;
    public async Task<EmployedCargoJobsSnapshot> LoadAsync(CancellationToken token=default)
    {
        var configured=false;
        foreach(var provider in providers)configured|=(await store.ApplyAsync(w=>provider.Configure(w,DateTimeOffset.UtcNow),token).ConfigureAwait(false)).Changed;
        await store.ApplyAsync(w=>EconomyJobBoard.Maintain(w,DateTimeOffset.UtcNow,scheduledGeneration:configured),token).ConfigureAwait(false);
        return presentation.Present((await store.LoadAsync(token).ConfigureAwait(false))!,true);
    }
    public async Task<EmployedCargoJobsSnapshot> AcceptAsync(string id,CancellationToken token=default)
    {
        await store.ApplyAsync(w=>Accept(w,id,aircraft(),DateTimeOffset.UtcNow),token).ConfigureAwait(false);
        return presentation.Present((await store.LoadAsync(token).ConfigureAwait(false))!,true);
    }
    public static EconomyTransition Accept(EconomyWorld w,string id,Guid? aircraft,DateTimeOffset utc)
    {
        var job=w.Jobs.Single(x=>x.Id==id);
        if(job.State==EconomyJobState.Accepted)
        {
            if(job.IndependentAirframeId!=aircraft)throw new InvalidOperationException("This commitment is assigned to another aircraft.");
            return new(w,false);
        }
        if(aircraft is not {} airframe||!AircraftMarketKernel.HasAccess(w,airframe))throw new InvalidOperationException("Purchase or rent an aircraft and select it in Aircraft / Fleet. Employer access does not unlock freelance flying.");
        if(w.Businesses.Single(b=>b.Id==job.EmployerBusinessId).PilotHourlyRate is not null)throw new InvalidOperationException("This offer is salaried employment, not a freelance contract.");
        var access=w.IndependentAircraft.Single(x=>x.AirframeId==airframe);
        var listing=w.AircraftListings.Single(x=>x.Id==access.ListingId);
        var quantity=w.Requirements.Single(x=>x.Id==job.RequirementId).Quantity;
        if(!listing.Enabled||listing.CargoBudget<quantity)throw new InvalidOperationException("The selected aircraft cannot carry this offer's cargo budget.");
        var accepted=EconomyKernel.AcceptJob(w,id,utc);
        return new((accepted.World with {Jobs=accepted.World.Jobs.Select(j=>j.Id==id?j with {IndependentAirframeId=airframe}:j).ToArray()}).EnsureValid(),accepted.Changed);
    }
}
