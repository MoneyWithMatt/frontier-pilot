using FrontierAirportBuilder.Core;
using static FrontierAirportBuilder.Core.DollarDisplay;

namespace FrontierAirportBuilder.Workflow;

public enum DeskDestination { Jobs, Cargo, Passenger, Offshore, ContractCargo, ContractPassenger, ContractObservation, Market, Business, Sites }
public sealed record DeskFlight(string Id, DeskDestination Destination, string Kind, string Title, string Route,
    string Terms, string Action, bool Active);
public sealed record DeskGoal(string Title, string Detail, string Action, DeskDestination Destination, decimal Progress);
public sealed record DeskReceipt(string Label, string Amount, string When);
public sealed record FlightBriefing(string Pilot, string Employer, string Terms, string Aircraft, string Funds,
    DeskGoal Goal, IReadOnlyList<DeskFlight> Flights, IReadOnlyList<DeskReceipt> Receipts, string Empty)
{
    public string AircraftLabel => Aircraft.Length>32 && Aircraft.Contains("  ·  FP-")
        ? Aircraft[..(Aircraft.LastIndexOf("FP-",StringComparison.Ordinal)+3)]+"…"+Aircraft[^6..] : Aircraft;
    public string Heading => Flights.Any(x=>x.Active) ? "Continue your work" : "Choose your next flight";
    public string NoReceipts => Receipts.Count==0 ? "Your first payment will appear here after you complete a flight." : "";
}

// Adapts the Career Hub's cross-board projection. The source screens still own
// selection, mission acceptance and all flight, loading and financial actions.
public sealed class FlightDesk(IEconomyStateStore store, CareerProfile? profile, CareerEmployer? employer,
    AircraftMarketPolicy market, BuilderViewModel model)
{
    private const string Player = EmployedCargoPrototype.PlayerId;
    public async Task<FlightBriefing?> ReadAsync()
    {
        var world=await store.LoadAsync();
        if(world is null)return null;
        var basis=CareerCatalogue.Bases.FirstOrDefault(b=>b.Id==employer?.BaseId);
        var terms=employer is null ? "Independent pilot" :
            $"{basis?.Identifier}   /   {employer.Role}   /   {employer.WageDisplay}"+(employer.Category=="Safari"?" + tips":"");
        var aircraft=model.Fleet.AircraftRows.FirstOrDefault(a=>a.Id==model.Fleet.SelectedAirframeId);
        var flights=Collect(model).ToArray();
        var funds=PlayerLogisticsKernel.AvailableFunds(world,Player,EmployedCargoPrototype.Currency);
        return new(profile?.PilotName??"Pilot",employer?.Name??"Independent pilot",terms,
            aircraft is null?"Choose an aircraft":$"{aircraft.Type}  ·  {aircraft.Registration}",Format(funds),
            NextGoal(world,market,funds),flights,Recent(world),
            flights.Length>0?"":"No current offers. Connect Tracking with a flight loaded, then check destination availability in Career / Settings.");
    }

    private static IEnumerable<DeskFlight> Collect(BuilderViewModel m)
    {
        var freelance=m.Progression.CanFreelance;
        var options=new List<DeskFlight>();
        var now=DateTimeOffset.UtcNow;
        foreach(var flight in m.Offshore.Missions.Concat(m.FreelanceObservation.Missions))
        {
            var contract=flight.ContractPayment.HasValue;
            if(!flight.Active && (flight.State!=OffshoreMissionState.Offered || flight.ExpiresUtc<=now || contract&&!freelance))continue;
            options.Add(new(flight.Id,contract?DeskDestination.ContractObservation:DeskDestination.Offshore,
                contract?"SURVEY  /  CONTRACT":"OBSERVATION",flight.Area.Name,flight.Base.Name+"  →  patrol  →  base",
                $"{flight.Area.ObservationSeconds/60d:0.#} min on station  ·  {flight.WageDisplay}",
                flight.Active?"Resume patrol":"View patrol",flight.Active));
        }
        foreach(var p in m.Passengers.Transfers.Concat(m.FreelancePassengers.Transfers))
        {
            var active=p.State is PassengerTransferState.Reserved or PassengerTransferState.Boarded;
            var contract=p.ContractPayment.HasValue;
            if(!active && (p.State!=PassengerTransferState.Offered || p.ExpiresUtc<=now || contract&&!freelance))continue;
            options.Add(new(p.Id,contract?DeskDestination.ContractPassenger:DeskDestination.Passenger,
                contract?"PASSENGERS  /  CONTRACT":"PASSENGERS",p.Purpose??"Passenger transfer",p.Route,
                $"{p.PassengerCount} passengers  ·  {p.Pay}",active?"Open transfer":"View transfer",active));
        }
        var contracts=m.Progression.Offers.Select(c=>c.JobId).ToHashSet();
        var offers=m.Jobs.Offers.Where(c=>!contracts.Contains(c.JobId)).Concat(freelance?m.Progression.Offers:[]);
        foreach(var c in m.Jobs.ReservedJobs.Concat(offers).DistinctBy(c=>c.JobId))
        {
            var active=c.ShipmentState is ShipmentState.Reserved or ShipmentState.Loaded or ShipmentState.InTransit;
            if(!active && c.ExpiresUtc<=now)continue;
            var contract=contracts.Contains(c.JobId);
            var distance=c.OriginLatitude is {} a && c.OriginLongitude is {} b && c.DestinationLatitude is {} d && c.DestinationLongitude is {} e
                ? $"{WorldTracking.DistanceMeters(a,b,d,e)/1852:0} NM  ·  " : "";
            options.Add(new(c.JobId,active?DeskDestination.Cargo:contract?DeskDestination.ContractCargo:DeskDestination.Jobs,
                contract?"CARGO  /  CONTRACT":"CARGO",c.CargoCategory,c.Route,
                $"{c.CargoMassKilograms:0.##} kg  ·  {distance}{c.Payment}",active?"Open manifest":"View cargo",active));
        }
        return Suggestions(options);
    }

    public static IEnumerable<DeskFlight> Suggestions(IReadOnlyList<DeskFlight> options)
    {
        // Keep every commitment. Sample different boards and routes before
        // repeating a destination. The original boards still list every offer.
        var offers=options.Where(x=>!x.Active)
            .DistinctBy(x=>(x.Destination,x.Title,x.Route,x.Terms)).ToArray();
        var categories=offers.DistinctBy(x=>x.Destination).ToArray();
        var routes=offers.DistinctBy(x=>x.Route);
        return options.Where(x=>x.Active).Concat(categories.Concat(routes).Concat(offers)
            .DistinctBy(x=>(x.Destination,x.Id)).Take(Math.Max(4,categories.Length)));
    }

    public static DeskGoal NextGoal(EconomyWorld w, AircraftMarketPolicy policy, decimal cash)
    {
        DeskGoal Saving(string title,decimal price,string action,DeskDestination target,string ready) =>
            new(title,cash>=price?ready:$"{Format(price-cash)} to go  ·  {Format(price)} target",action,target,
                price<=0?100:Math.Clamp(cash/price*100,0,100));
        var debt=w.IndependentAircraft.Sum(a=>a.Debt);
        if(debt>0)return Saving("Settle rental charges",debt,"Review rental",DeskDestination.Market,"Review your outstanding rental charges.");
        var project=w.AirportDevelopments.FirstOrDefault(d=>d.CompletedUtc is null);
        if(project is not null)
        {
            if(project.FundedUtc is null)return Saving("Fund "+project.Identifier,project.EarthworksCost,"Review plan",DeskDestination.Business,"Earthworks are within your budget.");
            var delivered=w.Inventories.FirstOrDefault(i=>i.LocationId==project.Endpoint.Id && i.ResourceId==EmployedCargoPrototype.ResourceId)?.AvailableQuantity??0;
            return new("Build "+project.Identifier,$"{delivered:0.#} of {project.RequiredKilograms:0.#} kg delivered","Manage deliveries",
                DeskDestination.Business,project.RequiredKilograms>0?Math.Min(100,delivered/project.RequiredKilograms*100):100);
        }
        var stock=w.AircraftListings.Where(l=>l.Enabled&&!w.IndependentAircraft.Any(a=>a.ListingId==l.Id)).ToArray();
        if(!w.IndependentAircraft.Any(a=>a.ReturnedUtc is null) && stock.Any(l=>l.Kind==AircraftOfferKind.Rental))
            return Saving("Fly independently",policy.EntryDeposit,"Explore rentals",DeskDestination.Market,
                "Deposit covered. Confirm an aircraft type in Career / Settings to rent it.");
        if(!w.IndependentAircraft.Any(a=>!a.Rental && a.CompanyId is null) &&
            stock.Where(l=>l.Kind==AircraftOfferKind.Used).MinBy(l=>l.Price) is {} used)
            return Saving("Own a "+used.Model,used.Price,"Browse aircraft",DeskDestination.Market,"You can afford this used aircraft.");
        if(w.PlayerCompanies.Count==0)
            return Saving("Start your company",new EnterprisePolicy().CompanyFoundingCost,"Explore businesses",DeskDestination.Business,
                "Founding fee covered. Start at an existing airport or build your own.");
        return w.AirportDevelopments.Count==0
            ?new("Build an airstrip","Survey a site and save a runway plan to get a construction quote.","Explore sites",DeskDestination.Sites,0)
            :new("Expand your network","Check customer demand and post your next service.","Manage companies",DeskDestination.Business,100);
    }

    public static DeskReceipt[] Recent(EconomyWorld w) => w.FinancialLedger
        .Where(t=>t.FromEntityId==Player||t.ToEntityId==Player).Reverse().OrderByDescending(t=>t.OccurredUtc).Take(3)
        .Select(t=>new DeskReceipt(System.Text.RegularExpressions.Regex.Replace(t.Kind.ToString(),"([a-z])([A-Z])","$1 $2"),
            (t.ToEntityId==Player?"+":"−")+Format(t.Amount),t.OccurredUtc.ToLocalTime().ToString("dd MMM · HH:mm"))).ToArray();
}
