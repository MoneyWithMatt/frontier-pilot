namespace FrontierAirportBuilder.Core;

public enum AircraftOfferKind { New, Used, Rental }
public sealed record AircraftMarketListing(string Id, Guid AirframeId, string TypeId, string Model,
    AircraftOfferKind Kind, decimal Price, decimal HourlyRate, double InitialHours, double Condition,
    decimal CargoBudget, int? PassengerSeats, bool Enabled, string Limitations);
public sealed record IndependentAircraft(string ListingId, Guid AirframeId, string PlayerId, DateTimeOffset AcquiredUtc,
    bool Rental, decimal HourlyRate, decimal Deposit, double BilledSeconds = 0, decimal Accrued = 0,
    decimal Paid = 0, DateTimeOffset? ReturnedUtc = null)
{
    public string? CompanyId {get;init;}
    public decimal Debt => Accrued - Paid;
}

/// <summary>Alpha game prices, deliberately separate from real aircraft valuations.</summary>
public sealed record AircraftMarketPolicy(decimal EntryDeposit = 600, decimal EntryHourlyRate = 90,
    decimal EntryUsedPrice = 6500, decimal PriceMultiplier = 1)
{
    public void Validate()
    {
        if (EntryDeposit <= 0 || EntryHourlyRate <= 0 || EntryUsedPrice <= 0 || PriceMultiplier <= 0)
            throw new InvalidDataException("Aircraft market prices must be positive.");
    }
}

public static class AircraftMarketKernel
{
    public const string Dealer = "alpha-aircraft-dealer";
    public static EconomyTransition Initialize(EconomyWorld w, IReadOnlyList<AircraftMarketListing> listings)
    {
        w.EnsureValid();
        if (w.AircraftListings.Count > 0) return new(w, false);
        var businesses = w.Businesses.Any(x => x.Id == Dealer) ? w.Businesses : w.Businesses.Append(new(Dealer, "Frontier Aircraft Market", EconomicOwnerKind.System)).ToArray();
        return new((w with {Revision=w.Revision+1, Businesses=businesses, AircraftListings=listings}).EnsureValid(), true);
    }

    public static EconomyTransition Acquire(EconomyWorld w, string listingId, string playerId, DateTimeOffset utc, decimal rentalDeposit,string? companyId=null)
    {
        w.EnsureValid();
        var existing = w.IndependentAircraft.SingleOrDefault(x => x.ListingId == listingId);
        if (existing is not null)
        {
            if (existing.PlayerId != playerId || existing.CompanyId!=companyId || existing.ReturnedUtc is not null) throw new InvalidOperationException("This listing is no longer available for that purchasing account.");
            return new(w, false);
        }
        var l = w.AircraftListings.Single(x => x.Id == listingId);
        if (!l.Enabled) throw new InvalidOperationException(l.Limitations);
        if (utc == default || rentalDeposit <= 0) throw new InvalidDataException("Invalid agreement.");
        var player = w.Players.Single(x => x.Id == playerId);
        var payer=companyId is null?playerId:PlayerCompanyKernel.Owned(w,companyId).Id;
        if(companyId is not null&&l.Kind==AircraftOfferKind.Rental)throw new InvalidOperationException("Company aircraft purchases are supported; rental agreements remain personal.");
        if (w.IndependentAircraft.Any(x => x.PlayerId == playerId && x.Debt > 0)) throw new InvalidOperationException("Settle outstanding rental charges first.");
        var amount = l.Kind == AircraftOfferKind.Rental ? rentalDeposit : l.Price;
        if (PlayerLogisticsKernel.AvailableFunds(w,payer,player.CurrencyCode) < amount) throw new InvalidOperationException("Insufficient unreserved funds for this aircraft.");
        var a = new IndependentAircraft(l.Id,l.AirframeId,playerId,utc,l.Kind==AircraftOfferKind.Rental,l.HourlyRate,l.Kind==AircraftOfferKind.Rental?amount:0){CompanyId=companyId};
        var next = w with {IndependentAircraft=w.IndependentAircraft.Append(a).ToArray()};
        next = Transfer(next, "aircraft-acquire-"+l.Id, l.Kind==AircraftOfferKind.Rental?FinancialTransactionKind.AircraftRentalDeposit:FinancialTransactionKind.AircraftPurchase,
            l.Id,payer,Dealer,amount,utc);
        return new((next with {Revision=w.Revision+1}).EnsureValid(),true);
    }

    // Cumulative validated physical-fleet exposure. Rounding is on the lifetime agreement total,
    // so refresh frequency, retries and restarts cannot change the charge.
    public static EconomyTransition Bill(EconomyWorld w, Guid airframeId, double observedSeconds, DateTimeOffset utc)
    {
        w.EnsureValid();
        var a=w.IndependentAircraft.Single(x=>x.AirframeId==airframeId);
        if(!a.Rental || a.ReturnedUtc is not null) return new(w,false);
        if(!double.IsFinite(observedSeconds) || observedSeconds<0 || utc==default) throw new InvalidDataException("Invalid observed rental time.");
        var seconds=Math.Max(a.BilledSeconds,observedSeconds);
        var accrued=decimal.Round((decimal)seconds/3600*a.HourlyRate,2,MidpointRounding.AwayFromZero);
        var player=w.Players.Single(x=>x.Id==a.PlayerId);
        // Deposit is held by the dealer; applied first. Remaining cash is charged only if available.
        var paid=Math.Min(accrued,Math.Max(a.Paid,a.Deposit));
        var cash=Math.Min(Math.Max(0,accrued-paid),Math.Max(0,PlayerLogisticsKernel.AvailableFunds(w,a.PlayerId,player.CurrencyCode)));
        paid+=cash;
        if(seconds==a.BilledSeconds && accrued==a.Accrued && paid==a.Paid) return new(w,false);
        var updated=a with {BilledSeconds=seconds,Accrued=accrued,Paid=paid};
        var next=w with {IndependentAircraft=w.IndependentAircraft.Select(x=>x==a?updated:x).ToArray()};
        if(cash>0) next=Transfer(next,EconomyIds.Derive("rental-charge-",a.ListingId+"-"+paid.ToString(System.Globalization.CultureInfo.InvariantCulture)),FinancialTransactionKind.AircraftRentalCharge,
            a.ListingId,a.PlayerId,Dealer,cash,utc);
        return new((next with {Revision=w.Revision+1}).EnsureValid(),true);
    }

    public static bool HasAccess(EconomyWorld w, Guid id) => w.IndependentAircraft.Any(x=>x.AirframeId==id&&x.ReturnedUtc is null&&!w.IndependentAircraft.Any(other=>other.PlayerId==x.PlayerId&&other.Debt>0));
    public static bool Committed(EconomyWorld w, Guid id) =>
        w.OffshoreMissions.Any(m=>m.AirframeId==id&&m.Active) ||
        w.Jobs.Any(j=>j.IndependentAirframeId==id&&j.State==EconomyJobState.Accepted) ||
        w.CargoAirframes.Any(m=>m.AirframeId==id&&(m.Cargo.Length>0||m.Pending is not null||m.Legs.Any(CargoJourneyKernel.IsActive))) ||
        w.PassengerTransfers.Any(t=>(t.AirframeId==id||t.IndependentAirframeId==id)&&t.State is PassengerTransferState.Reserved or PassengerTransferState.Boarded);

    public static EconomyTransition Return(EconomyWorld w, Guid id, DateTimeOffset utc)
    {
        w.EnsureValid();
        var a=w.IndependentAircraft.Single(x=>x.AirframeId==id);
        if(a.ReturnedUtc is not null)return new(w,false);
        if(!a.Rental || a.Debt>0 || Committed(w,id))throw new InvalidOperationException("Return requires a rental with no debt, cargo or active commitments.");
        if(utc<a.AcquiredUtc)throw new InvalidDataException("Invalid return date.");
        var oldListing=w.AircraftListings.Single(x=>x.Id==a.ListingId);
        var replacement=oldListing with {Id="market-rental-"+Guid.NewGuid().ToString("N"),AirframeId=Guid.NewGuid()};
        var next=w with {IndependentAircraft=w.IndependentAircraft.Select(x=>x==a?x with {ReturnedUtc=utc}:x).ToArray(),AircraftListings=w.AircraftListings.Append(replacement).ToArray()};
        var refund=Math.Max(0,a.Deposit-a.Accrued);
        if(refund>0) next=Transfer(next,"rental-refund-"+a.ListingId,FinancialTransactionKind.AircraftRentalRefund,a.ListingId,Dealer,a.PlayerId,refund,utc);
        return new((next with {Revision=w.Revision+1}).EnsureValid(),true);
    }

    private static EconomyWorld Transfer(EconomyWorld w,string id,FinancialTransactionKind kind,string evidence,string from,string to,decimal amount,DateTimeOffset utc)
    {
        var player=w.Players.Single(x=>x.Id==EmployedCargoPrototype.PlayerId);
        var next=w with {FinancialLedger=w.FinancialLedger.Append(new(id,kind,null,evidence,from,to,amount,player.CurrencyCode,utc)).ToArray()};
        return next with {Players=next.Players.Select(x=>x.Id==player.Id?x with {CachedBalance=EconomyLedger.Balance(next,x.Id,x.CurrencyCode)}:x).ToArray()};
    }

    public static void Validate(EconomyWorld w)
    {
        EconomyValidation.Collection(w.AircraftListings,"aircraft market"); EconomyValidation.Collection(w.IndependentAircraft,"independent access");
        EconomyValidation.Unique(w.AircraftListings.Select(x=>x.Id),"aircraft listing");
        if(w.AircraftListings.Select(x=>x.AirframeId).Distinct().Count()!=w.AircraftListings.Count || w.IndependentAircraft.Select(x=>x.AirframeId).Distinct().Count()!=w.IndependentAircraft.Count)
            throw new InvalidDataException("Duplicate market airframe.");
        foreach(var l in w.AircraftListings)
        {
            EconomyValidation.Id(l.Id,"listing"); EconomyValidation.Id(l.TypeId,"type"); EconomyValidation.Text(l.Model,"model",160);
            if(l.AirframeId==Guid.Empty||!Enum.IsDefined(l.Kind)||l.Price<=0||l.HourlyRate<=0||!double.IsFinite(l.InitialHours)||l.InitialHours<0||!double.IsFinite(l.Condition)||l.Condition is <0 or >1||l.CargoBudget<0||l.PassengerSeats<0)
                throw new InvalidDataException("Invalid market listing.");
        }
        foreach(var a in w.IndependentAircraft)
        {
            var l=w.AircraftListings.SingleOrDefault(x=>x.Id==a.ListingId);
            if(l is null||a.AirframeId!=l.AirframeId||!w.Players.Any(x=>x.Id==a.PlayerId)||a.AcquiredUtc==default||a.ReturnedUtc<a.AcquiredUtc||a.Rental!=(l.Kind==AircraftOfferKind.Rental)||a.HourlyRate!=l.HourlyRate||a.Deposit<0||!double.IsFinite(a.BilledSeconds)||a.BilledSeconds<0||a.Accrued<0||a.Paid<0||a.Paid>a.Accrued||a.Accrued!=decimal.Round((decimal)a.BilledSeconds/3600*a.HourlyRate,2,MidpointRounding.AwayFromZero))
                throw new InvalidDataException("Invalid aircraft agreement.");
            var acquired=w.FinancialLedger.SingleOrDefault(t=>t.Id=="aircraft-acquire-"+l.Id);
            if(a.CompanyId is {} company&&(a.Rental||PlayerCompanyKernel.Owned(w,company).OwnerId!=a.PlayerId))throw new InvalidDataException("Company airframe authority is inconsistent.");
            if(acquired is null||acquired.Amount!=(a.Rental?a.Deposit:l.Price)||acquired.FromEntityId!=(a.CompanyId??a.PlayerId)||acquired.ToEntityId!=Dealer||acquired.EvidenceId!=l.Id||acquired.Kind!=(a.Rental?FinancialTransactionKind.AircraftRentalDeposit:FinancialTransactionKind.AircraftPurchase))throw new InvalidDataException("Aircraft acquisition receipt missing.");
            var charges=w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.AircraftRentalCharge&&t.EvidenceId==l.Id).Sum(t=>t.Amount);
            if(a.Paid!=Math.Min(a.Accrued,a.Deposit)+charges)throw new InvalidDataException("Rental billing audit differs from payment.");
            var refunds=w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.AircraftRentalRefund&&t.EvidenceId==l.Id).ToArray();
            var refund=a.ReturnedUtc is null?0:Math.Max(0,a.Deposit-a.Accrued);
            if(refunds.Length!=(refund>0?1:0)||refunds.Sum(t=>t.Amount)!=refund||a.ReturnedUtc is not null&&(!a.Rental||a.Debt>0)||!a.Rental&&(a.Deposit!=0||a.BilledSeconds!=0))
                throw new InvalidDataException("Rental return/refund audit is inconsistent.");
        }
        foreach(var j in w.Jobs.Where(j=>j.IndependentAirframeId is not null))
            if(!w.IndependentAircraft.Any(a=>a.AirframeId==j.IndependentAirframeId&&a.PlayerId==j.PlayerId) || w.Businesses.Single(b=>b.Id==j.EmployerBusinessId).PilotHourlyRate is not null)
                throw new InvalidDataException("Independent assignment has invalid access or salary policy.");
    }

    public static void RequireDispatch(EconomyWorld w,Guid airframe,IEnumerable<string> ids)
    {
        var jobs=ids.Select(id=>w.Jobs.Single(j=>j.Id==id)).ToArray();
        var independent=jobs.Where(j=>j.IndependentAirframeId is not null).ToArray();
        if(independent.Any(j=>j.IndependentAirframeId!=airframe) || independent.Length>0&&!w.IndependentAircraft.Any(a=>a.AirframeId==airframe&&a.ReturnedUtc is null))
            throw new InvalidOperationException("Independent aircraft access is unavailable for dispatch. Existing accepted work can finish while rental debt blocks new commitments.");
        var employed=jobs.Any(j=>w.Businesses.Single(b=>b.Id==j.EmployerBusinessId).PilotHourlyRate is not null);
        if(employed&&(independent.Length>0||w.IndependentAircraft.Any(a=>a.AirframeId==airframe)))
            throw new InvalidOperationException("Salaried employment requires employer access and cannot share a freelance flight.");
        if(independent.Length>0)
        {
            var l=w.AircraftListings.Single(x=>x.AirframeId==airframe);
            if(jobs.Sum(j=>w.Shipments.Single(s=>s.JobId==j.Id).Quantity-w.Shipments.Single(s=>s.JobId==j.Id).DeliveredQuantity)>l.CargoBudget)
                throw new InvalidOperationException("Combined cargo exceeds this aircraft's game dispatch budget.");
        }
    }

    public static void ValidateTransaction(EconomyWorld w,FinancialTransaction t)
    {
        var a=w.IndependentAircraft.SingleOrDefault(x=>x.ListingId==t.EvidenceId)??throw new InvalidDataException("Aircraft transaction has no agreement.");
        if(t.JobId is not null||t.SiteId is not null||t.CurrencyCode!=w.Players.Single(p=>p.Id==a.PlayerId).CurrencyCode||
            (t.Kind==FinancialTransactionKind.AircraftRentalRefund?(t.FromEntityId!=Dealer||t.ToEntityId!=a.PlayerId||a.ReturnedUtc is null||t.Amount!=Math.Max(0,a.Deposit-a.Accrued)):(t.FromEntityId!=(a.CompanyId??a.PlayerId)||t.ToEntityId!=Dealer)))
            throw new InvalidDataException("Invalid aircraft financial transaction.");
    }
}
