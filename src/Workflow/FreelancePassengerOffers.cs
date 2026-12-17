using FrontierAirportBuilder.Core;
namespace FrontierAirportBuilder.Workflow;

/// <summary>Finite regional employer travel requests on the existing persisted offer cadence.
/// Airline routes never invoke this to invent demand. No new simulation of people or visuals.</summary>
public static class FreelancePassengerOffers
{
    public static EconomyTransition Configure(EconomyWorld w,EmployerDestinationCatalogue catalogue,DateTimeOffset utc)
    {
        var clock=w.RealTime;if(clock is null)return new(w,false);
        var transfers=w.PassengerTransfers.Select(t=>t.ContractPayment is not null&&t.State==PassengerTransferState.Offered&&t.ExpiresUtc<=utc?t with {State=PassengerTransferState.Expired}:t).ToList();
        var businesses=w.Businesses.ToList();
        foreach(var employer in CareerCatalogue.Employers)
        {
            if(catalogue.Base(employer) is not {ApproximateCoordinates:{} a} basis)continue;
            if(!businesses.Any(b=>b.Id==employer.Id))businesses.Add(new(employer.Id,employer.Name,EconomicOwnerKind.System));
            foreach(var destination in catalogue.Diagnose(employer.Category).Where(d=>d.Enabled).OrderBy(d=>d.Identifier,StringComparer.Ordinal).Take(4))
            {
                var b=destination.Resolved!.ApproximateCoordinates!;
                var id=PassengerTransferKernel.OfferId("independent-"+employer.Category.ToLowerInvariant(),destination.Resolved.StableId,clock.NextOffersUtc);
                if(transfers.Any(t=>t.Id==id)||transfers.Any(t=>t.EmployerId==employer.Id&&t.Destination.Id==destination.Resolved.StableId&&t.ContractPayment is not null&&t.State==PassengerTransferState.Offered))continue;
                var hours=Geodesy.Inverse(new(a.Latitude,a.Longitude),new(b.Latitude,b.Longitude)).DistanceMeters/1852/120;
                var purpose=employer.Category switch {"Missionary"=>"Medical/community visit", "Safari"=>"Safari guests", "Industrial"=>"Industrial personnel transfer",_=>"Offshore personnel airport transfer"};
                transfers.Add(new(id,employer.Id,EmployedCargoPrototype.PlayerId,new(basis.StableId,basis.Name,a.Latitude,a.Longitude),new(destination.Resolved.StableId,destination.Resolved.Name,b.Latitude,b.Longitude),2,
                    CompanyAircraft.Types.Where(t=>t.Enabled).Select(t=>t.Id).ToArray(),employer.HourlyWage,utc,utc.AddHours(clock.OfferLifetimeHours),Purpose:purpose)
                    {ContractPayment=decimal.Round(Math.Max(250,(decimal)hours*650+50),2)});
            }
        }
        if(transfers.SequenceEqual(w.PassengerTransfers)&&businesses.SequenceEqual(w.Businesses))return new(w,false);
        return new((w with {Revision=w.Revision+1,PassengerTransfers=transfers,Businesses=businesses}).EnsureValid(),true);
    }
}
