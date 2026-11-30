using FrontierAirportBuilder.Core;
namespace FrontierAirportBuilder.Workflow;

public sealed class EnterpriseService(IEconomyStateStore store,Func<IReadOnlyList<SavedAirport>> airports,
    EmployedCargoJobsService jobs,EmployerDestinationCatalogue destinations,Func<DateTimeOffset>? clock=null)
{
    public EconomyWorld? World {get;private set;}
    private DateTimeOffset Now=>clock?.Invoke()??DateTimeOffset.UtcNow;
    public IReadOnlyList<SavedAirport> Airports=>airports();
    public async Task RefreshAsync()
    {
        var w=await store.LoadAsync();if(w is null)return;
        await store.ApplyAsync(current=>current.ConstructionEnrollmentUtc is not null?new(current,false):new((current with {Revision=current.Revision+1,ConstructionEnrollmentUtc=Now,LegacyAirportIds=airports().Select(a=>a.Id).ToArray()}).EnsureValid(),true));
        await store.ApplyAsync(PlayerCompanyKernel.MigrateOperations);
        if(w.Locations.Any(l=>l.Id==EmployedCargoPrototype.ErosId&&l.Kind==EconomicLocationKind.Gateway))
            await store.ApplyAsync(current=>PersistentEconomyKernel.EnsurePrototypeGatewayStock(current,new(),Now));
        await store.ApplyAsync(w=>AirportDevelopmentKernel.Advance(w,Now));
        World=await store.LoadAsync();
    }
    public Task Mutate(Func<EconomyWorld,EconomyTransition> mutation)=>Apply(mutation);
    private async Task Apply(Func<EconomyWorld,EconomyTransition> mutation){await store.ApplyAsync(mutation);await RefreshAsync();}
    public Task Create(string name,PlayerCompanyKind kind,PassengerEndpoint basis,decimal funding)=>Apply(w=>PlayerCompanyKernel.Create(w,"new-"+Guid.NewGuid().ToString("N"),name,kind,basis,funding,Now));
    public Task Transfer(string company,decimal amount,bool into)=>Apply(w=>PlayerCompanyKernel.Transfer(w,"move-"+Guid.NewGuid().ToString("N"),company,amount,into,Now));
    public Task Route(string company,PassengerEndpoint a,PassengerEndpoint b)=>Apply(w=>PlayerCompanyKernel.Route(w,company,a,b,Now));
    public Task Post(string company,string job,decimal pilot)=>Apply(w=>PlayerCompanyKernel.Post(w,company,job,pilot,Now));
    public IReadOnlyList<CargoJobDisplay> CargoDemand=>World is null?[]:jobs.Present(World,true).Offers;
    public IReadOnlyList<PassengerTransfer> PassengerDemand=>World?.PassengerTransfers.Where(t=>t.ContractPayment is not null&&t.State==PassengerTransferState.Offered&&t.ExpiresUtc>Now).ToArray()??[];
    public IReadOnlyList<PassengerEndpoint> Endpoints=>World is null?[]:KnownEndpoints(World,destinations,airports()).DistinctBy(e=>e.Id).OrderBy(e=>e.Name,StringComparer.Ordinal).ToArray();
    public static IEnumerable<PassengerEndpoint> KnownEndpoints(EconomyWorld w,EmployerDestinationCatalogue? destinations,IReadOnlyList<SavedAirport>? saved=null)
    {
        foreach(var l in w.Locations)
        {
            if(w.AirportDevelopments.LastOrDefault(d=>d.Endpoint.Id==l.Id) is {} d){yield return d.Endpoint;continue;}
            if(w.Sites.SingleOrDefault(s=>s.LocationId==l.Id) is {} s){yield return new(l.Id,s.Name,s.Latitude,s.Longitude);continue;}
            if(w.RegisteredAirports.SingleOrDefault(a=>a.Endpoint.Id==l.Id) is {} registered){yield return registered.Endpoint;continue;}
            var authored=destinations?.Find(l.Id)??NamibiaLocationCatalogue.Load().Locations.SingleOrDefault(x=>x.StableId==l.Id);
            if(authored?.ApproximateCoordinates is {} p)yield return new(l.Id,authored.Name,p.Latitude,p.Longitude);
        }
        foreach(var a in saved??[])
        {
            var site=w.Sites.SingleOrDefault(s=>s.AirportDefinitionId==a.Id.ToString("N"));
            if(site is not null)continue;
            if(w.AirportDevelopments.Any(d=>d.AirportId==a.Id))continue;
            yield return new("saved-"+a.Id.ToString("N"),a.Name,a.Definition.Latitude,a.Definition.Longitude);
        }
    }
    public Task Plan(Guid airport)=>Apply(w=>AirportDevelopmentKernel.Plan(w,airport,airports().Single(a=>a.Id==airport).Definition,Now));
    public Task Fund(string development)=>Apply(w=>AirportDevelopmentKernel.Fund(w,development,Now));
    public Task Order(string development,decimal quantity,bool ground,string? origin,decimal pilot)=>Apply(w=>AirportDevelopmentKernel.Order(w,"order-"+Guid.NewGuid().ToString("N"),development,quantity,ground,origin,pilot,Now));
    public Task Complete(string development)=>Apply(w=>AirportDevelopmentKernel.Complete(w,development,Now));
    public Task RequestPassengers(string company,PassengerEndpoint a,PassengerEndpoint b,int count,decimal payment,string purpose)=>Apply(w=>
    {
        var c=PlayerCompanyKernel.Owned(w,company);a.EnsureValid();b.EnsureValid();
        if(count is <1 or >1000||a.Id==b.Id||payment<=0||PlayerLogisticsKernel.AvailableFunds(w,c.Id,EmployedCargoPrototype.Currency)<payment)throw new InvalidOperationException("Choose a real journey and fund its customer transport budget from the company treasury.");
        var t=new PassengerTransfer("business-pax-"+Guid.NewGuid().ToString("N"),c.Id,c.OwnerId,a,b,count,CompanyAircraft.Types.Where(t=>t.Enabled).Select(t=>t.Id).ToArray(),1,Now,Now.AddDays(30),Purpose:purpose){ContractPayment=payment};
        return new((w with {Revision=w.Revision+1,PassengerTransfers=w.PassengerTransfers.Append(t).ToArray()}).EnsureValid(),true);
    });
    public Task RegisterAirport(string identifier,string name,double lat,double lon)=>Apply(w=>
    {
        identifier=identifier.Trim().ToUpperInvariant();if(!System.Text.RegularExpressions.Regex.IsMatch(identifier,"^[A-Z][A-Z0-9]{2,7}$"))throw new InvalidOperationException("Enter an airport identifier, name and declared coordinates. Unverified locations are labelled for pilot review.");
        var p=new PassengerEndpoint("world-"+identifier.ToLowerInvariant(),name.Trim(),lat,lon);p.EnsureValid();
        if(w.RegisteredAirports.Any(x=>x.Endpoint.Id==p.Id))throw new InvalidOperationException("This identifier is already registered; its coordinates were preserved.");
        return new((w with {Revision=w.Revision+1,RegisteredAirports=w.RegisteredAirports.Append(new(p,identifier,Now)).ToArray(),Locations=w.Locations.Append(new(p.Id,p.Name,EconomicLocationKind.Gateway,EconomicOwnerKind.System,EconomicLocationStatus.ActiveCustomer)).ToArray()}).EnsureValid(),true);
    });
    public async Task RequireConstructionAsync(Guid? airport,AirstripDefinition definition)
    {
        var w=await store.LoadAsync();if(w?.ConstructionEnrollmentUtc is null||!definition.HasRunway)return;
        if(airport is {} legacy&&w.LegacyAirportIds.Contains(legacy))return;
        if(!w.AirportDevelopments.Any(d=>d.AirportId==airport&&d.CompletedUtc is not null&&d.PlanHash==AirportDevelopmentKernel.Fingerprint(definition)))throw new InvalidOperationException("Save this surveyed plan, then open Airport development to quote, fund and deliver materials. Complete economic construction before compiling this new runway. Existing scenery installation safeguards still apply.");
    }
}
