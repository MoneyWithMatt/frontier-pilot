using FrontierAirportBuilder.Core;
using static FrontierAirportBuilder.Core.DollarDisplay;
using static FrontierAirportBuilder.Core.FinancialTransactionKind;

namespace FrontierAirportBuilder.Workflow;

public sealed record FlightReport(string Id, DateTimeOffset Arrived, string Kind, string Route, string Destination,
    long Ticks, decimal Income, decimal Expenses, decimal? EstimatedRent, decimal Tips, string Outcome,
    string Achievement, string Company, decimal DeliveredKg, int Travellers)
{
    public decimal Net => Income - Expenses - (EstimatedRent ?? 0);
    public string Result => (EstimatedRent.HasValue ? "Est. net  " : "Net  ") + (Net < 0 ? "−" : "") + Format(Math.Abs(Net));
    public string When => $"{Arrived.ToLocalTime():dd MMM yyyy  ·  HH:mm}     /     {TimeSpan.FromTicks(Ticks).TotalMinutes:0.#} min verified";
    public string Breakdown => $"Earned {Format(Income)}" + (Tips>0 ? $" including {Format(Tips)} tips" : "") +
        $"    ·    Expenses {Format(Expenses)}" + (EstimatedRent is {} cost ? $"    ·    Est. rental {Format(cost)}" : "");
}

public sealed record DeliveryImpact(string Location, string Resource, decimal Delivered, decimal Stock, decimal? Target, string Update)
{
    public string Summary => $"{Delivered:0.###} kg delivered   /   {Stock:0.###} kg in stock" +
        (Target is > 0 ? $" of {Target:0.###} kg target" : "");
    public double Percent => Target is > 0 ? (double)Math.Clamp(100 * Stock / Target.Value, 0, 100) : 0;
    public bool HasTarget => Target is > 0;
}

public sealed record FlightLog(IReadOnlyList<FlightReport> Reports, IReadOnlyList<DeliveryImpact> Deliveries)
{
    public static readonly FlightLog Empty = new([],[]);
    public FlightReport? Latest => Reports.FirstOrDefault();
    public string Summary => $"{Reports.Count} flights    /    {Reports.Sum(x=>x.DeliveredKg):0.###} kg delivered    /    {Reports.Sum(x=>x.Travellers)} passengers";
    public string EmptyHistory => Reports.Count==0 ? "Your first verified arrival will open your flight log." : "";
    public string EmptyImpact => Deliveries.Count==0 ? "Deliver a consignment to see how much stock reached its destination." : "";
    public string RentalNote => Reports.Any(x=>x.EstimatedRent.HasValue)
        ? "Rental estimates use verified minutes for each leg. Actual rental billing uses cumulative fleet hours and draws on the deposit first." : "";

    // Reconstruct the journal from existing receipts. A leg can be visible before
    // delivery. Reopening it after unload reveals the same leg with its final pay.
    public static FlightLog Read(EconomyWorld w)
    {
        var reports = new List<FlightReport>();
        var ledger = w.FinancialLedger;
        var byJob = ledger.Where(x=>x.JobId!=null).ToLookup(x=>x.JobId!);
        var byEvidence = ledger.ToLookup(x=>x.EvidenceId);
        var shipments = w.Shipments.ToDictionary(x=>x.JobId);
        var resources = w.Resources.ToDictionary(x=>x.Id);
        var drops = w.CargoTransfers.Where(x=>x.Kind==ShipmentCargoTransferKind.UnloadedAtDestination).ToLookup(x=>x.JobId);
        void Add(string id, string player, Guid? aircraft, DateTimeOffset at, string kind, string route,
            string destination, long ticks, string outcome, IEnumerable<string> jobs, decimal kg=0, int people=0)
        {
            var payments = jobs.SelectMany(job=>byJob[job].Where(t=>t.Kind is JobPayment or PassengerContractPayment or FinancialTransactionKind.PilotWage
                    or LogisticsCargoPurchase or LogisticsSaleRevenue)
                .Concat(byEvidence[job].Where(t=>t.Kind is CompanyServiceRevenue or CompanyPilotExpense)))
                .Concat(byEvidence[id].Where(t=>t.Kind is CargoLegWage or OffshoreMissionWage or OffshoreContractPayment))
                .DistinctBy(t=>t.Id).ToArray();
            var tips = payments.SelectMany(s=>byEvidence[s.Id]).Where(t=>t.Kind==SafariTip && t.ToEntityId==player).Sum(t=>t.Amount);
            // The customer receipt passes through the pilot account to the carrier.
            // Present just the pilot fee as earnings and the carrier's retained share separately.
            var routed = payments.Where(t=>t.Kind==CompanyServiceRevenue).Select(t=>t.EvidenceId).ToHashSet();
            var gross = payments.Where(t=>t.ToEntityId==player && t.FromEntityId!=player &&
                (t.JobId==null || !routed.Contains(t.JobId))).Sum(t=>t.Amount)+tips;
            var expense = payments.Where(t=>t.Kind!=CompanyServiceRevenue && t.FromEntityId==player && t.ToEntityId!=player).Sum(t=>t.Amount);
            var rental = w.IndependentAircraft.FirstOrDefault(a=>a.AirframeId==aircraft && a.Rental);
            decimal? rent = rental == null ? null : decimal.Round(ticks/(decimal)TimeSpan.TicksPerHour*rental.HourlyRate,2,MidpointRounding.AwayFromZero);
            var companies = payments.Where(t=>t.Kind==CompanyServiceRevenue).GroupBy(t=>t.ToEntityId)
                .Select(g=>$"{w.PlayerCompanies.FirstOrDefault(c=>c.Id==g.Key)?.Name ?? "Carrier"} retained " +
                    Format(g.Sum(t=>t.Amount)-payments.Where(t=>t.Kind==CompanyPilotExpense && t.FromEntityId==g.Key).Sum(t=>t.Amount)));
            reports.Add(new(id,at,kind,route,destination,ticks,gross,expense,rent,tips,outcome,"",string.Join("  ·  ",companies),kg,people));
        }
        foreach (var manifest in w.CargoAirframes)
        {
            var legs = manifest.Legs.Where(l=>l.SettledUtc.HasValue && l.Flight?.DeliveryProof!=null).ToArray();
            for(int i=0;i<legs.Length;i++)
            {
                var leg=legs[i];
                var next=i+1<legs.Length ? legs[i+1].SettledUtc : null;
                var jobs=leg.Carried.Select(c=>c.JobId).Distinct().ToArray();
                var delivered=jobs.SelectMany(job=>drops[job]).Where(d=>d.LocationId==leg.Destination.Id &&
                    d.OccurredUtc>=leg.SettledUtc && (next==null || d.OccurredUtc<next)).ToArray();
                // A partial delivery never takes credit for a later completion.
                var completed=delivered.Where(d=>shipments[d.JobId].DeliveredUtc.HasValue &&
                    d.Id==drops[d.JobId].Last().Id).Select(d=>d.JobId).ToArray();
                var kg=delivered.Sum(d=>d.Quantity);
                var details=delivered.GroupBy(d=>shipments[d.JobId].ResourceId)
                    .Select(g=>$"{g.Sum(d=>d.Quantity):0.###} kg {resources[g.Key].Name}");
                var outcome=kg>0 ? "Delivered " + string.Join("  ·  ",details) : $"Verified stop  ·  {leg.Carried.Sum(c=>c.Kilograms):0.###} kg carried";
                if(leg.HourlyRate!=null && !byEvidence[leg.Id].Any(t=>t.Kind==CargoLegWage))
                    outcome+="  ·  No wage released for this leg yet";
                else if(leg.HourlyRate==null && completed.Length==0) outcome+="  ·  No final delivery payment at this stop";
                Add(leg.Id,manifest.PlayerId,manifest.AirframeId,leg.SettledUtc!.Value,"Cargo",
                    leg.Origin.Name+" → "+leg.Destination.Name,leg.Destination.Id,leg.Flight!.VerifiedAirborneTicks,outcome,completed,kg);
            }
        }
        // Older employed flights use the original tracker and can share one wage across shipments.
        foreach(var group in w.Jobs.Where(j=>j.CompletedWage!=null && j.CompletedCargoLegId==null &&
                    j.CompletedUtc!=null && !CargoJourneyKernel.Manages(w,j.Id)).GroupBy(j=>j.CompletedWage!.FlightId))
        {
            var job=group.First();
            var s=shipments[job.Id];
            string Place(string id)=>w.Locations.FirstOrDefault(l=>l.Id==id)?.Name??id;
            var kg=group.Sum(j=>shipments[j.Id].DeliveredQuantity);
            Add(group.Key,job.PlayerId,null,job.CompletedUtc!.Value,"Cargo",Place(s.OriginLocationId)+" → "+Place(s.DestinationLocationId),
                s.DestinationLocationId,job.CompletedWage!.AirborneTicks,$"Delivered {kg:0.###} kg",group.Select(j=>j.Id),kg);
        }
        foreach(var p in w.PassengerTransfers.Where(p=>p.State==PassengerTransferState.Delivered && p.Flight?.DeliveryProof!=null))
            Add(p.Id,p.PlayerId,p.AirframeId??p.IndependentAirframeId,p.DisembarkedUtc??p.Flight!.DeliveryProof!.ReadyUtc,
                "Passengers",p.Route,p.Destination.Id,p.Flight!.VerifiedAirborneTicks,
                $"{p.PassengerCount} disembarked  ·  {p.Purpose??"Passenger transfer"}",[p.Id],people:p.PassengerCount);
        foreach(var p in w.OffshoreMissions.Where(p=>p.State==OffshoreMissionState.Completed && p.CompletedUtc.HasValue))
            Add(p.Id,p.PlayerId,p.AirframeId,p.CompletedUtc!.Value,"Observation",p.Route,p.Area.Id,p.AirborneTicks,
                $"{p.Area.ObservationSeconds/60d:0.#} min observation completed  ·  Returned to {p.Base.Name}",[]);

        var places=new HashSet<string>();
        var ordered=reports.OrderBy(x=>x.Arrived).ThenBy(x=>x.Id,StringComparer.Ordinal).Select((r,i)=>{
            var first=places.Add(r.Destination);
            var achievement=i==0?"First verified flight":(i+1)%10==0?$"{i+1} flights logged":
                first?"New destination":$"Flight {i+1}  ·  {places.Count} destinations visited";
            return r with { Achievement=achievement };
        }).Reverse().ToArray();

        var impact = drops.SelectMany(g=>g).OrderByDescending(t=>t.OccurredUtc)
            .GroupBy(t=>(Location:shipments[t.JobId].DestinationLocationId,Resource:shipments[t.JobId].ResourceId))
            .Select(g=>{
                var (place,resource)=g.Key;
                var stock=w.Inventories.FirstOrDefault(i=>i.LocationId==place && i.ResourceId==resource)?.AvailableQuantity??0;
                var project=w.AirportDevelopments.FirstOrDefault(a=>a.Endpoint.Id==place && resource==EmployedCargoPrototype.ResourceId);
                var site=w.Sites.FirstOrDefault(s=>s.LocationId==place);
                var operation=w.Operations.FirstOrDefault(o=>o.SiteId==site?.Id);
                var target=project?.RequiredKilograms??w.Needs.FirstOrDefault(n=>n.DestinationLocationId==place && n.ResourceId==resource)?.TargetQuantity;
                var update=project?.CompletedUtc!=null ? "Airfield complete  ·  materials used" :
                    project!=null ? stock>=target?"Construction materials ready":"Construction in progress" :
                    operation!=null ? $"{site!.Name}  ·  {operation.Status}  ·  Day {operation.PrototypeDay}" :
                    target is > 0 ? stock>=target?"Stock target met":$"{target-stock:0.###} kg below current target" : "Current inventory";
                return new DeliveryImpact(w.Locations.FirstOrDefault(l=>l.Id==place)?.Name??place,
                    resources[resource].Name,g.Sum(x=>x.Quantity),stock,project?.CompletedUtc==null?target:null,update);
            }).ToArray();
        return new(ordered,impact);
    }
}
