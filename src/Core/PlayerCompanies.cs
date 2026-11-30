namespace FrontierAirportBuilder.Core;

public enum PlayerCompanyKind { Airline, ResourceOperator }
public sealed record PlayerCompany(string Id,string OwnerId,string Name,PlayerCompanyKind Kind,PassengerEndpoint Base,
    DateTimeOffset CreatedUtc,decimal FoundingCost,string? LegacyOperationId=null);
public sealed record CompanyRoute(string Id,string CompanyId,PassengerEndpoint Origin,PassengerEndpoint Destination,DateTimeOffset CreatedUtc);
public sealed record CompanyService(string JobId,string CompanyId,decimal PilotFee,DateTimeOffset PublishedUtc,DateTimeOffset? SettledUtc=null);
public sealed record RegisteredEconomicAirport(PassengerEndpoint Endpoint,string Identifier,DateTimeOffset RegisteredUtc);
public sealed record EnterprisePolicy(decimal CompanyFoundingCost=350,decimal DefaultPilotShare=.8m,decimal SafariTipPercent=.1m);

/// <summary>Company treasuries are ledger accounts. A route describes service, never creates customers or stock.</summary>
public static class PlayerCompanyKernel
{
    public const string Registry="frontier-business-registry";
    public static decimal Balance(EconomyWorld w,string id)=>EconomyLedger.Balance(w,id,EmployedCargoPrototype.Currency);
    public static string OperationPayer(EconomyWorld w,EconomicOperation op)=>op.CompanyId??op.OwnerId;
    public static PlayerCompany Owned(EconomyWorld w,string id)=>w.PlayerCompanies.SingleOrDefault(c=>c.Id==id&&w.Players.Any(p=>p.Id==c.OwnerId))??throw new InvalidOperationException("Choose a player-owned company.");
    public static EconomyTransition Create(EconomyWorld w,string command,string name,PlayerCompanyKind kind,PassengerEndpoint basis,decimal funding,DateTimeOffset utc,EnterprisePolicy? configured=null)
    {
        w.EnsureValid();EconomyValidation.Id(command,"company command");EconomyValidation.Text(name.Trim(),"company name",96);basis.EnsureValid();
        var id=EconomyIds.Derive("company-",command);var prior=w.PlayerCompanies.SingleOrDefault(c=>c.Id==id);
        if(prior is not null){if(prior.Name!=name.Trim()||prior.Kind!=kind||prior.Base!=basis)throw new InvalidOperationException("Company command already used with different terms.");return new(w,false);}
        var policy=configured??new();var player=w.Players.Single(p=>p.Id==EmployedCargoPrototype.PlayerId);
        if(!Enum.IsDefined(kind)||utc==default||funding<0||policy.CompanyFoundingCost<=0||PlayerLogisticsKernel.AvailableFunds(w,player.Id,player.CurrencyCode)<policy.CompanyFoundingCost+funding)
            throw new InvalidOperationException("Available personal funds must cover founding and initial company capital.");
        var company=new PlayerCompany(id,player.Id,name.Trim(),kind,basis,utc,policy.CompanyFoundingCost);
        w=EnsureAccount(w,Registry,"Business registry",EconomicOwnerKind.System);
        w=EnsureAccount(w,id,company.Name,EconomicOwnerKind.Player);
        w=w with {PlayerCompanies=w.PlayerCompanies.Append(company).ToArray()};
        w=Entry(w,"company-found-"+id,FinancialTransactionKind.CompanyFounding,id,player.Id,Registry,policy.CompanyFoundingCost,utc);
        if(funding>0)w=Entry(w,EconomyIds.Derive("capital-",command),FinancialTransactionKind.CompanyCapital,id,player.Id,id,funding,utc);
        return new((w with {Revision=w.Revision+1}).EnsureValid(),true);
    }
    public static EconomyTransition Transfer(EconomyWorld w,string command,string id,decimal amount,bool intoCompany,DateTimeOffset utc)
    {
        w.EnsureValid();EconomyValidation.Id(command,"capital command");var c=Owned(w,id);EconomyValidation.Positive(amount,"capital transfer");
        var from=intoCompany?c.OwnerId:c.Id;var to=intoCompany?c.Id:c.OwnerId;var receipt=EconomyIds.Derive("capital-",command);
        if(w.FinancialLedger.SingleOrDefault(t=>t.Id==receipt) is {} prior)
        {if(prior.FromEntityId!=from||prior.ToEntityId!=to||prior.Amount!=amount)throw new InvalidOperationException("Capital command already has different terms.");return new(w,false);}
        if(PlayerLogisticsKernel.AvailableFunds(w,from,EmployedCargoPrototype.Currency)<amount)throw new InvalidOperationException("Unreserved treasury funds are insufficient.");
        return new((Entry(w,receipt,FinancialTransactionKind.CompanyCapital,id,from,to,amount,utc) with {Revision=w.Revision+1}).EnsureValid(),true);
    }
    public static EconomyTransition Route(EconomyWorld w,string company,PassengerEndpoint origin,PassengerEndpoint destination,DateTimeOffset utc)
    {
        w.EnsureValid();var c=Owned(w,company);origin.EnsureValid();destination.EnsureValid();
        if(c.Kind!=PlayerCompanyKind.Airline||!origin.CanGenerate||!destination.CanGenerate||origin.Id==destination.Id)throw new InvalidOperationException("Choose two distinct airport endpoints for an airline service.");
        if(w.CompanyRoutes.Any(r=>r.CompanyId==company&&r.Origin==origin&&r.Destination==destination))return new(w,false);
        var r=new CompanyRoute(EconomyIds.Derive("route-",company+"-"+origin.Id+"-"+destination.Id),company,origin,destination,utc);
        return new((w with {Revision=w.Revision+1,CompanyRoutes=w.CompanyRoutes.Append(r).ToArray()}).EnsureValid(),true);
    }
    public static EconomyTransition Post(EconomyWorld w,string company,string job,decimal pilotFee,DateTimeOffset utc)
    {
        w.EnsureValid();var c=Owned(w,company);
        if(w.CompanyServices.SingleOrDefault(s=>s.JobId==job) is {} existing)
        {if(existing.CompanyId!=company||existing.PilotFee!=pilotFee)throw new InvalidOperationException("This demand is already assigned to another service.");return new(w,false);}
        var cargo=w.Jobs.SingleOrDefault(j=>j.Id==job);var passenger=w.PassengerTransfers.SingleOrDefault(t=>t.Id==job);
        var available=cargo is not null?cargo.State==EconomyJobState.Offered&&w.Businesses.Single(b=>b.Id==cargo.EmployerBusinessId).PilotHourlyRate is null:
            passenger is {State:PassengerTransferState.Offered,ContractPayment:not null};
        var gross=cargo is not null?w.Requirements.Single(r=>r.Id==cargo.RequirementId).PaymentAmount:passenger?.ContractPayment??0;
        if(!available||pilotFee<=0||pilotFee>gross||utc==default)throw new InvalidOperationException("Select existing available funded demand and a positive pilot payment no greater than its customer payment.");
        var origin=cargo is not null?w.Requirements.Single(r=>r.Id==cargo.RequirementId).OriginLocationId:passenger!.Origin.Id;
        var destination=cargo is not null?w.Requirements.Single(r=>r.Id==cargo.RequirementId).DestinationLocationId:passenger!.Destination.Id;
        if(c.Kind==PlayerCompanyKind.Airline&&!w.CompanyRoutes.Any(r=>r.CompanyId==company&&r.Origin.Id==origin&&r.Destination.Id==destination))
            throw new InvalidOperationException("Establish this route before publishing the existing customer requirement as an airline service.");
        return new((w with {Revision=w.Revision+1,CompanyServices=w.CompanyServices.Append(new(job,company,pilotFee,utc)).ToArray()}).EnsureValid(),true);
    }
    public static EconomyWorld Settle(EconomyWorld w,string job,DateTimeOffset utc)
    {
        w=PilotTips.Apply(w);
        var s=w.CompanyServices.SingleOrDefault(s=>s.JobId==job);if(s is null||s.SettledUtc is not null)return w;
        var payment=w.FinancialLedger.SingleOrDefault(t=>t.JobId==job&&t.Kind is FinancialTransactionKind.JobPayment or FinancialTransactionKind.PassengerContractPayment);
        if(payment is null)throw new InvalidDataException("Company service lacks its completed customer transaction.");
        w=w with {CompanyServices=w.CompanyServices.Select(x=>x==s?x with {SettledUtc=utc}:x).ToArray()};
        // Customer-to-pilot receipt remains the existing mission audit. Allocate gross to the carrier,
        // then release its agreed pilot fee atomically; there is no second customer payment.
        w=Entry(w,EconomyIds.Derive("carrier-revenue-",job),FinancialTransactionKind.CompanyServiceRevenue,job,payment.ToEntityId,s.CompanyId,payment.Amount,utc);
        return Entry(w,EconomyIds.Derive("carrier-pilot-",job),FinancialTransactionKind.CompanyPilotExpense,job,s.CompanyId,payment.ToEntityId,s.PilotFee,utc);
    }
    public static EconomyTransition MigrateOperations(EconomyWorld w)
    {
        w.EnsureValid();var original=w.Revision;var changed=false;
        foreach(var op in w.Operations.Where(o=>o.CompanyId is null))
        {
            var site=w.Sites.Single(s=>s.Id==op.SiteId);var id=EconomyIds.Derive("company-",op.Id);
            if(w.PlayerCompanies.Any(c=>c.Id==id))throw new InvalidDataException("Legacy operation company identity collision.");
            var c=new PlayerCompany(id,op.OwnerId,site.Name+" Resources",PlayerCompanyKind.ResourceOperator,new(site.LocationId,site.Name,site.Latitude,site.Longitude),site.FoundedUtc,0,op.Id);
            w=EnsureAccount(w,id,c.Name,EconomicOwnerKind.Player);
            w=w with {PlayerCompanies=w.PlayerCompanies.Append(c).ToArray(),Operations=w.Operations.Select(o=>o.Id==op.Id?o with {CompanyId=id}:o).ToArray()};changed=true;
        }
        return changed?new((w with {Revision=original+1}).EnsureValid(),true):new(w,false);
    }
    public static EconomyTransition AttachOperation(EconomyWorld w,string operation,string company)
    {
        w.EnsureValid();var c=Owned(w,company);var op=w.Operations.Single(o=>o.Id==operation);
        if(c.Kind!=PlayerCompanyKind.ResourceOperator||c.OwnerId!=op.OwnerId)throw new InvalidOperationException("Only the same player's resource company can operate this business.");
        if(op.CompanyId==company)return new(w,false);
        return new((w with {Revision=w.Revision+1,Operations=w.Operations.Select(o=>o.Id==operation?o with {CompanyId=company}:o).ToArray()}).EnsureValid(),true);
    }
    public static EconomyWorld EnsureAccount(EconomyWorld w,string id,string name,EconomicOwnerKind kind)=>w.Businesses.Any(b=>b.Id==id)?w:w with {Businesses=w.Businesses.Append(new(id,name,kind)).ToArray()};
    internal static EconomyWorld Entry(EconomyWorld w,string id,FinancialTransactionKind kind,string evidence,string from,string to,decimal amount,DateTimeOffset utc)
    {
        if(amount<=0||utc==default)throw new InvalidDataException("Invalid treasury transaction.");
        w=w with {FinancialLedger=w.FinancialLedger.Append(new(id,kind,null,evidence,from,to,amount,EmployedCargoPrototype.Currency,utc)).ToArray()};
        return w with {Players=w.Players.Select(p=>p with {CachedBalance=EconomyLedger.Balance(w,p.Id,p.CurrencyCode)}).ToArray()};
    }
    public static void Validate(EconomyWorld w)
    {
        EconomyValidation.Collection(w.PlayerCompanies,"player companies");EconomyValidation.Unique(w.PlayerCompanies.Select(c=>c.Id),"player company");
        EconomyValidation.Collection(w.CompanyRoutes,"company routes");EconomyValidation.Collection(w.CompanyServices,"company services");EconomyValidation.Collection(w.RegisteredAirports,"declared airports");
        EconomyValidation.Unique(w.RegisteredAirports.Select(a=>a.Endpoint.Id),"declared airport");
        foreach(var a in w.RegisteredAirports){a.Endpoint.EnsureValid();if(a.RegisteredUtc==default||!w.Locations.Any(l=>l.Id==a.Endpoint.Id))throw new InvalidDataException("Declared airport registry is inconsistent.");}
        EconomyValidation.Unique(w.CompanyRoutes.Select(r=>r.Id),"company route");EconomyValidation.Unique(w.CompanyServices.Select(s=>s.JobId),"company service");
        foreach(var c in w.PlayerCompanies)
        {
            EconomyValidation.Id(c.Id,"company");EconomyValidation.Text(c.Name,"company name",96);c.Base.EnsureValid();
            if(!Enum.IsDefined(c.Kind)||c.CreatedUtc==default||c.FoundingCost<0||!w.Players.Any(p=>p.Id==c.OwnerId)||!w.Businesses.Any(b=>b.Id==c.Id&&b.Owner==EconomicOwnerKind.Player)||Balance(w,c.Id)<0)
                throw new InvalidDataException("Invalid company identity or negative company treasury.");
            if(c.FoundingCost>0&&!w.FinancialLedger.Any(t=>t.Id=="company-found-"+c.Id&&t.Amount==c.FoundingCost&&t.FromEntityId==c.OwnerId&&t.ToEntityId==Registry&&t.Kind==FinancialTransactionKind.CompanyFounding))throw new InvalidDataException("Company founding receipt missing.");
            if(c.LegacyOperationId is {} op&&!w.Operations.Any(o=>o.Id==op&&o.OwnerId==c.OwnerId))throw new InvalidDataException("Legacy operation migration is inconsistent.");
            if(PlayerLogisticsKernel.AvailableFunds(w,c.Id,EmployedCargoPrototype.Currency)<0)throw new InvalidDataException("Company commitments exceed unreserved treasury funds.");
        }
        foreach(var op in w.Operations.Where(o=>o.CompanyId is not null))
            if(!w.PlayerCompanies.Any(c=>c.Id==op.CompanyId&&c.OwnerId==op.OwnerId&&c.Kind==PlayerCompanyKind.ResourceOperator))throw new InvalidDataException("Operation treasury authority is inconsistent.");
        foreach(var route in w.CompanyRoutes){Owned(w,route.CompanyId);route.Origin.EnsureValid();route.Destination.EnsureValid();if(route.CreatedUtc==default||route.Origin.Id==route.Destination.Id)throw new InvalidDataException("Invalid company route.");}
        foreach(var s in w.CompanyServices)
        {
            Owned(w,s.CompanyId);var cargo=w.Jobs.SingleOrDefault(j=>j.Id==s.JobId);var passenger=w.PassengerTransfers.SingleOrDefault(t=>t.Id==s.JobId);
            if(cargo is null&&passenger is null||s.PilotFee<=0||s.PublishedUtc==default)throw new InvalidDataException("Company service lacks real demand.");
            var delivered=cargo?.State==EconomyJobState.Completed||passenger?.State==PassengerTransferState.Delivered;
            if(delivered!=(s.SettledUtc is not null))throw new InvalidDataException("Company service settlement differs from mission completion.");
            if(delivered)
            {
                var gross=w.FinancialLedger.Single(t=>t.JobId==s.JobId&&t.Kind is FinancialTransactionKind.JobPayment or FinancialTransactionKind.PassengerContractPayment);
                if(s.PilotFee>gross.Amount||!w.FinancialLedger.Any(t=>t.Id==EconomyIds.Derive("carrier-revenue-",s.JobId)&&t.FromEntityId==gross.ToEntityId&&t.ToEntityId==s.CompanyId&&t.Amount==gross.Amount)||
                    !w.FinancialLedger.Any(t=>t.Id==EconomyIds.Derive("carrier-pilot-",s.JobId)&&t.FromEntityId==s.CompanyId&&t.ToEntityId==gross.ToEntityId&&t.Amount==s.PilotFee))throw new InvalidDataException("Company gross revenue/pilot expense audit is inconsistent.");
            }
        }
    }
    public static void ValidateEntry(EconomyWorld w,FinancialTransaction t)
    {
        if(t.JobId is not null||t.SiteId is not null)throw new InvalidDataException("Company entries use their explicit evidence reference.");
        if(t.Kind is FinancialTransactionKind.CompanyServiceRevenue or FinancialTransactionKind.CompanyPilotExpense)
        {if(!w.CompanyServices.Any(s=>s.JobId==t.EvidenceId&&s.SettledUtc==t.OccurredUtc))throw new InvalidDataException("Company income has no completed service.");return;}
        var c=Owned(w,t.EvidenceId);
        if(t.Kind==FinancialTransactionKind.CompanyFounding?(t.FromEntityId!=c.OwnerId||t.ToEntityId!=Registry||t.Amount!=c.FoundingCost):
            !(t.FromEntityId==c.Id&&t.ToEntityId==c.OwnerId||t.FromEntityId==c.OwnerId&&t.ToEntityId==c.Id))throw new InvalidDataException("Invalid personal/company capital transaction.");
    }
}
