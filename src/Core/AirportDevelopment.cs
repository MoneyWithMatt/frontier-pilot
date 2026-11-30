using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace FrontierAirportBuilder.Core;

public sealed record AirportConstructionPolicy(decimal DirtBaseCost=2500,decimal DirtCostPerSquareMetre=.05m,
    decimal PavedMultiplier=5,decimal MaterialsPerSquareMetre=.005m,decimal MaterialPrice=5,decimal GroundPricePerKilogram=2,int GroundMinutes=2);
public sealed record AirportDevelopment(string Id,Guid AirportId,PassengerEndpoint Endpoint,string Identifier,string PlanHash,
    string OwnerId,decimal EarthworksCost,decimal RequiredKilograms,DateTimeOffset PlannedUtc,DateTimeOffset? FundedUtc=null,DateTimeOffset? CompletedUtc=null);
public sealed record ConstructionOrder(string Id,string DevelopmentId,string PayerId,decimal Kilograms,decimal MaterialCost,decimal TransportCost,
    DateTimeOffset OrderedUtc,string? JobId=null,DateTimeOffset? RoadEtaUtc=null,DateTimeOffset? DeliveredUtc=null,DateTimeOffset? CancelledUtc=null);

public static class AirportDevelopmentKernel
{
    public const string Contractor="frontier-airfield-contractor";
    public static string Fingerprint(AirstripDefinition definition)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(definition)))).ToLowerInvariant();
    public static decimal Reserved(EconomyWorld w,string owner)=>w.ConstructionOrders.Where(o=>o.PayerId==owner&&o.JobId is not null&&o.CancelledUtc is null&&w.Jobs.Any(j=>j.Id==o.JobId&&j.State is EconomyJobState.Offered or EconomyJobState.Accepted)).Sum(o=>o.TransportCost);
    public static EconomyTransition Plan(EconomyWorld w,Guid airport,AirstripDefinition definition,DateTimeOffset utc,AirportConstructionPolicy? configured=null)
    {
        w.EnsureValid();var policy=configured??new();var hash=Fingerprint(definition);
        if(airport==Guid.Empty||definition.Validate().Count>0||!definition.HasRunway||utc==default)throw new InvalidOperationException("Save a valid surveyed runway plan before quoting construction.");
        var existing=w.AirportDevelopments.LastOrDefault(d=>d.AirportId==airport);
        if(existing is not null){if(existing.PlanHash==hash)return new(w,false);if(existing.CompletedUtc is null)throw new InvalidOperationException("Complete the current immutable construction phase before quoting an expansion.");}
        var id=EconomyIds.Derive("development-",airport.ToString("N")+"-"+hash[..12]);var location=w.Sites.SingleOrDefault(s=>s.AirportDefinitionId==airport.ToString("N"))?.LocationId??"airfield-"+airport.ToString("N");
        var area=(decimal)(definition.LengthMeters*definition.WidthMeters);var scale=definition.Surface==RunwaySurface.Asphalt?policy.PavedMultiplier:1;
        var d=new AirportDevelopment(id,airport,new(location,definition.Name,definition.Latitude,definition.Longitude),definition.Identifier,hash,EmployedCargoPrototype.PlayerId,
            decimal.Round((policy.DirtBaseCost+area*policy.DirtCostPerSquareMetre)*scale+definition.ParkingStands.Count*150+definition.PlacedObjects.Count*100,2),Math.Ceiling(area*policy.MaterialsPerSquareMetre*scale),utc);
        w=PlayerCompanyKernel.EnsureAccount(w,Contractor,"Airfield construction contractor",EconomicOwnerKind.System);
        return new((w with {Revision=w.Revision+1,AirportDevelopments=w.AirportDevelopments.Append(d).ToArray(),Locations=w.Locations.Any(l=>l.Id==location)?w.Locations:w.Locations.Append(new(location,definition.Name,EconomicLocationKind.OperationSite,EconomicOwnerKind.Player,EconomicLocationStatus.ActiveOperation)).ToArray(),Inventories=w.Inventories.Any(i=>i.LocationId==location&&i.ResourceId==EmployedCargoPrototype.ResourceId)?w.Inventories:w.Inventories.Append(new(location,EmployedCargoPrototype.ResourceId,0)).ToArray()}).EnsureValid(),true);
    }
    public static EconomyTransition Fund(EconomyWorld w,string id,DateTimeOffset utc)
    {
        w.EnsureValid();var d=w.AirportDevelopments.Single(x=>x.Id==id);if(d.FundedUtc is not null)return new(w,false);
        if(PlayerLogisticsKernel.AvailableFunds(w,d.OwnerId,EmployedCargoPrototype.Currency)<d.EarthworksCost)throw new InvalidOperationException("Available personal funds cannot cover this construction quote.");
        w=w with {AirportDevelopments=w.AirportDevelopments.Select(x=>x==d?x with {FundedUtc=utc}:x).ToArray()};
        return new((PlayerCompanyKernel.Entry(w,"fund-"+d.Id,FinancialTransactionKind.ConstructionFunding,d.Id,d.OwnerId,Contractor,d.EarthworksCost,utc) with {Revision=w.Revision+1}).EnsureValid(),true);
    }
    public static EconomyTransition Order(EconomyWorld w,string command,string development,decimal quantity,bool road,string? origin,decimal pilotFee,DateTimeOffset utc,AirportConstructionPolicy? configured=null)
    {
        w.EnsureValid();EconomyValidation.Id(command,"material order");var id=EconomyIds.Derive("materials-",command);
        if(w.ConstructionOrders.Any(o=>o.Id==id))return new(w,false);
        var d=w.AirportDevelopments.Single(x=>x.Id==development);var policy=configured??new();
        var delivered=w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id&&i.ResourceId==EmployedCargoPrototype.ResourceId).AvailableQuantity;
        var outstanding=w.ConstructionOrders.Where(o=>o.DevelopmentId==d.Id&&o.CancelledUtc is null&&o.DeliveredUtc is null&&(o.JobId is null||w.Jobs.Single(j=>j.Id==o.JobId).State is EconomyJobState.Offered or EconomyJobState.Accepted)).Sum(o=>o.Kilograms-(o.JobId is null?0:w.Shipments.SingleOrDefault(s=>s.JobId==o.JobId)?.DeliveredQuantity??0));
        if(d.FundedUtc is null||d.CompletedUtc is not null||quantity<=0||quantity>Math.Max(0,d.RequiredKilograms-delivered-outstanding)||pilotFee<=0)throw new InvalidOperationException("Fund the project and order only its outstanding material quantity.");
        var cost=decimal.Round(quantity*policy.MaterialPrice,2);var transport=road?decimal.Round(quantity*policy.GroundPricePerKilogram,2):pilotFee;
        if(PlayerLogisticsKernel.AvailableFunds(w,d.OwnerId,EmployedCargoPrototype.Currency)<cost+transport)throw new InvalidOperationException("Available funds must cover materials and transport.");
        var job=road?null:EconomyIds.Derive("construction-job-",command);
        var order=new ConstructionOrder(id,d.Id,d.OwnerId,quantity,cost,transport,utc,job,road?utc.AddMinutes(policy.GroundMinutes):null);
        w=w with {ConstructionOrders=w.ConstructionOrders.Append(order).ToArray()};
        w=PlayerCompanyKernel.Entry(w,"buy-"+id,FinancialTransactionKind.ConstructionMaterials,id,d.OwnerId,Contractor,cost,utc);
        if(road)w=PlayerCompanyKernel.Entry(w,"road-"+id,FinancialTransactionKind.ConstructionGroundTransport,id,d.OwnerId,Contractor,transport,utc);
        else
        {
            if(origin is null||origin==d.Endpoint.Id||!w.Locations.Any(l=>l.Id==origin))throw new InvalidOperationException("Choose an existing supply origin for the air delivery.");
            var stock=w.Inventories.SingleOrDefault(i=>i.LocationId==origin&&i.ResourceId==EmployedCargoPrototype.ResourceId)?.AvailableQuantity??0;
            var promised=w.Jobs.Where(j=>j.State==EconomyJobState.Offered).Select(j=>w.Requirements.Single(r=>r.Id==j.RequirementId)).Where(r=>r.OriginLocationId==origin&&r.ResourceId==EmployedCargoPrototype.ResourceId).Sum(r=>r.Quantity);
            if(stock<promised+quantity)throw new InvalidOperationException("The selected supply warehouse has insufficient uncommitted material stock. Ground delivery remains available.");
            w=PlayerCompanyKernel.EnsureAccount(w,d.OwnerId,"Player construction account",EconomicOwnerKind.Player);
            var need=EconomyIds.Derive("need-",id);var requirement=EconomyIds.Derive("requirement-",id);
            w=w with {Needs=w.Needs.Append(new(need,d.Endpoint.Id,EmployedCargoPrototype.ResourceId,quantity)).ToArray(),Requirements=w.Requirements.Append(new(requirement,need,origin,d.Endpoint.Id,EmployedCargoPrototype.ResourceId,quantity,transport,EmployedCargoPrototype.Currency,d.OwnerId,TransportRequirementState.Open){Purpose="Construction materials · "+d.Endpoint.Name}).ToArray(),Jobs=w.Jobs.Append(new(job!,requirement,d.OwnerId,d.OwnerId,EconomyIds.Derive("shipment-",id),EconomyJobState.Offered)).ToArray()};
        }
        return new((w with {Revision=w.Revision+1}).EnsureValid(),true);
    }
    public static EconomyTransition Advance(EconomyWorld w,DateTimeOffset utc)
    {
        w.EnsureValid();var changed=false;
        foreach(var o in w.ConstructionOrders.Where(o=>o.RoadEtaUtc<=utc&&o.DeliveredUtc is null&&o.CancelledUtc is null).ToArray())
        {
            var d=w.AirportDevelopments.Single(d=>d.Id==o.DevelopmentId);var stock=w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id&&i.ResourceId==EmployedCargoPrototype.ResourceId);
            w=w with {Inventories=w.Inventories.Select(i=>i==stock?i with {AvailableQuantity=i.AvailableQuantity+o.Kilograms}:i).ToArray(),ConstructionOrders=w.ConstructionOrders.Select(x=>x==o?x with {DeliveredUtc=o.RoadEtaUtc}:x).ToArray(),InventoryLedger=w.InventoryLedger.Append(new("delivered-"+o.Id,InventoryTransactionKind.ConstructionDelivery,d.Endpoint.Id,EmployedCargoPrototype.ResourceId,o.Kilograms,null,o.RoadEtaUtc!.Value,"Purchased construction materials delivered by ground carrier.")).ToArray()};changed=true;
        }
        return changed?new((w with {Revision=w.Revision+1}).EnsureValid(),true):new(w,false);
    }
    public static EconomyTransition Complete(EconomyWorld w,string id,DateTimeOffset utc)
    {
        w.EnsureValid();var d=w.AirportDevelopments.Single(d=>d.Id==id);if(d.CompletedUtc is not null)return new(w,false);
        var stock=w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id&&i.ResourceId==EmployedCargoPrototype.ResourceId);
        if(d.FundedUtc is null||stock.AvailableQuantity<d.RequiredKilograms)throw new InvalidOperationException("Construction needs its funded works and all material deliveries.");
        return new((w with {Revision=w.Revision+1,AirportDevelopments=w.AirportDevelopments.Select(x=>x==d?x with {CompletedUtc=utc}:x).ToArray(),Inventories=w.Inventories.Select(i=>i==stock?i with {AvailableQuantity=i.AvailableQuantity-d.RequiredKilograms}:i).ToArray(),InventoryLedger=w.InventoryLedger.Append(new("built-"+d.Id,InventoryTransactionKind.ConstructionConsumption,d.Endpoint.Id,EmployedCargoPrototype.ResourceId,-d.RequiredKilograms,null,utc,"Materials consumed by completed airfield works; scenery is not yet compiled/installed.")).ToArray()}).EnsureValid(),true);
    }
    public static void Validate(EconomyWorld w)
    {
        EconomyValidation.Unique(w.AirportDevelopments.Select(d=>d.Id),"development");EconomyValidation.Unique(w.AirportDevelopments.Select(d=>d.AirportId+"-"+d.PlanHash),"development phase");EconomyValidation.Unique(w.ConstructionOrders.Select(o=>o.Id),"construction order");
        foreach(var d in w.AirportDevelopments)
        {
            d.Endpoint.EnsureValid();if(d.AirportId==Guid.Empty||d.EarthworksCost<=0||d.RequiredKilograms<=0||d.PlannedUtc==default||!w.Players.Any(p=>p.Id==d.OwnerId)||!w.Locations.Any(l=>l.Id==d.Endpoint.Id))throw new InvalidDataException("Invalid construction project.");
            if(d.FundedUtc is not null&&!w.FinancialLedger.Any(t=>t.Id=="fund-"+d.Id&&t.Amount==d.EarthworksCost&&t.FromEntityId==d.OwnerId&&t.Kind==FinancialTransactionKind.ConstructionFunding))throw new InvalidDataException("Construction funding receipt missing.");
            if(d.CompletedUtc is not null&&(d.FundedUtc is null||!w.InventoryLedger.Any(t=>t.Id=="built-"+d.Id&&t.QuantityDelta==-d.RequiredKilograms)))throw new InvalidDataException("Completed construction has no material consumption.");
        }
        foreach(var o in w.ConstructionOrders)
            if(!w.AirportDevelopments.Any(d=>d.Id==o.DevelopmentId)||o.Kilograms<=0||o.MaterialCost<=0||o.TransportCost<=0||!w.FinancialLedger.Any(t=>t.Id=="buy-"+o.Id&&t.Amount==o.MaterialCost))throw new InvalidDataException("Invalid construction order or missing purchase receipt.");
        foreach(var p in w.Players)if(Reserved(w,p.Id)+w.FinancialReservations.Where(r=>r.OwnerEntityId==p.Id&&r.State==FinancialReservationState.Active).Sum(r=>r.Amount)>EconomyLedger.Balance(w,p.Id,p.CurrencyCode))throw new InvalidDataException("Construction and logistics commitments exceed cash.");
    }
    public static void ValidateEntry(EconomyWorld w,FinancialTransaction t)
    {
        var d=t.Kind==FinancialTransactionKind.ConstructionFunding?w.AirportDevelopments.SingleOrDefault(d=>d.Id==t.EvidenceId):w.AirportDevelopments.SingleOrDefault(d=>w.ConstructionOrders.Any(o=>o.Id==t.EvidenceId&&o.DevelopmentId==d.Id));
        if(d is null||t.FromEntityId!=d.OwnerId||t.ToEntityId!=Contractor||t.JobId is not null)throw new InvalidDataException("Construction payment has no owned project.");
    }
}
