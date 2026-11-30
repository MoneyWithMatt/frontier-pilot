using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Tests;

public sealed class EnterpriseReliabilityTests
{
    private static readonly DateTimeOffset Now=DateTimeOffset.Parse("2026-11-30T10:00:00Z");
    private static readonly PassengerEndpoint A=new(EmployedCargoPrototype.ErosId,"Eros",-22.60492,17.079);
    private static readonly PassengerEndpoint B=new(EmployedCargoPrototype.UisId,"Uis",-21.23,14.87);
    private static EconomyWorld Funded()
    {
        var w=EmployedCargoPrototype.Create(NamibiaLocationCatalogue.Load(),new(UisPaymentTpc:100000));var job=w.Jobs.First(j=>w.Requirements.Single(r=>r.Id==j.RequirementId).DestinationLocationId==EmployedCargoPrototype.UisId);
        w=EconomyKernel.AcceptJob(w,job.Id,Now).World;w=EconomyKernel.MarkShipmentInTransit(w,job.Id).World;
        return EconomyKernel.CompleteDelivery(w,new("funding-guard-tests","synthetic-test-fixture",job.Id,job.ShipmentId,EmployedCargoPrototype.ErosId,EmployedCargoPrototype.UisId,Now,"Explicit test fixture funding, not flown acceptance.")).World;
    }
    private static EconomyWorld Company(EconomyWorld w)=>PlayerCompanyKernel.Create(w,"reliability","Example Air",PlayerCompanyKind.Airline,A,10000,Now).World;
    private static AirstripDefinition Layout()=>new(){Name="Test strip",Identifier="TEST1",Latitude=-23,Longitude=15,AltitudeMeters=100,TrueHeadingDegrees=0,MagneticVariationDegreesEast=0,LengthMeters=200,WidthMeters=20,Surface=RunwaySurface.Dirt};
    [Fact] public void CompanyCapitalIsConservedAndCommandsAreIdempotent()
    {
        var w=Company(Funded());var c=w.PlayerCompanies.Single();var total=PlayerCompanyKernel.Balance(w,c.Id)+w.Players.Single().CachedBalance;
        w=PlayerCompanyKernel.Transfer(w,"deposit",c.Id,100,true,Now).World;
        Assert.False(PlayerCompanyKernel.Transfer(w,"deposit",c.Id,100,true,Now).Changed);
        Assert.Throws<InvalidOperationException>(()=>PlayerCompanyKernel.Transfer(w,"deposit",c.Id,101,true,Now));
        w=PlayerCompanyKernel.Transfer(w,"withdraw",c.Id,50,false,Now).World;Assert.Equal(total,PlayerCompanyKernel.Balance(w,c.Id)+w.Players.Single().CachedBalance);
        Assert.Throws<InvalidOperationException>(()=>PlayerCompanyKernel.Transfer(w,"overdraw",c.Id,100000,false,Now));
        Assert.False(PlayerCompanyKernel.Create(w,"reliability","Example Air",PlayerCompanyKind.Airline,A,10000,Now).Changed);
        Assert.Throws<InvalidOperationException>(()=>PlayerCompanyKernel.Create(w,"reliability","Different",PlayerCompanyKind.Airline,A,10000,Now));
    }
    [Fact] public async Task CompanyFundedAircraftRetainsCompanyOwnershipAfterProjectionAndRestart()
    {
        var w=Company(Funded());var c=w.PlayerCompanies.Single();var id=Guid.NewGuid();
        w=AircraftMarketKernel.Initialize(w,[new("company-sale",id,"c152","Cessna 152",AircraftOfferKind.Used,6500,90,400,.8,10,null,true,"Synthetic market fixture")]).World;
        var personal=w.Players.Single().CachedBalance;w=AircraftMarketKernel.Acquire(w,"company-sale",EmployedCargoPrototype.PlayerId,Now,600,c.Id).World;
        Assert.Equal(3500,PlayerCompanyKernel.Balance(w,c.Id));Assert.Equal(personal,w.Players.Single().CachedBalance);Assert.Equal(c.Id,w.IndependentAircraft.Single().CompanyId);
        Assert.Throws<InvalidOperationException>(()=>AircraftMarketKernel.Acquire(w,"company-sale",EmployedCargoPrototype.PlayerId,Now,600));
        var root=Path.Combine(Path.GetTempPath(),"CompanyAircraftGuard",Guid.NewGuid().ToString("N"));
        try
        {
            var state=new LocalEconomyStateStore(Path.Combine(root,"economy-state.json"));await state.InitializeAsync(w);
            var fleet=new AircraftFleetViewModel(new AircraftFleetStore(Path.Combine(root,"fleet","aircraft-fleet.json")),()=>throw new Exception("Never connect native source."));
            fleet.ReconcileIndependentAircraft((await state.LoadAsync())!);Assert.Equal(c.Id,fleet.FindAirframe(id)!.OwnerEntityId);Assert.Contains("Player company",fleet.FindAirframe(id)!.OwnershipLabel);await fleet.ShutdownAsync();
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
    [Fact] public async Task FundedCompanyPassengerDemandReservesCashAndDoesNotCreateCustomersFromRoutes()
    {
        var store=new MemoryEconomyStateStore();await store.InitializeAsync(Company(Funded()));var jobs=new EmployedCargoJobsService(store);
        var service=new EnterpriseService(store,()=>[],jobs,new(),()=>Now);await service.RefreshAsync();var c=service.World!.PlayerCompanies.Single();
        var beforeJobs=service.World.Jobs.Count;await service.Route(c.Id,A,B);Assert.Equal(beforeJobs,service.World!.Jobs.Count);Assert.Empty(service.World.PassengerTransfers);
        await service.RequestPassengers(c.Id,A,B,2,500,"Funded staff journey");Assert.Equal(9500,PlayerLogisticsKernel.AvailableFunds(service.World!,c.Id,EmployedCargoPrototype.Currency));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.Transfer(c.Id,9600,false));
        Assert.Equal(10000,PlayerCompanyKernel.Balance(service.World!,c.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.RequestPassengers(c.Id,A,B,2,10001,"Unfunded journey"));
    }
    [Fact] public void CompanyServiceCannotUseSalariedDemandOrPayMoreThanCustomerRevenue()
    {
        var w=Company(Funded());var c=w.PlayerCompanies.Single();var offer=w.Jobs.First(j=>j.State==EconomyJobState.Offered);var r=w.Requirements.Single(r=>r.Id==offer.RequirementId);
        w=PlayerCompanyKernel.Route(w,c.Id,new(r.OriginLocationId,"Origin",A.Latitude,A.Longitude),new(r.DestinationLocationId,"Destination",B.Latitude,B.Longitude),Now).World;
        Assert.Throws<InvalidOperationException>(()=>PlayerCompanyKernel.Post(w,c.Id,offer.Id,r.PaymentAmount+1,Now));
        var salaried=w with {Businesses=w.Businesses.Select(b=>b.Id==offer.EmployerBusinessId?b with {PilotHourlyRate=400}:b).ToArray()};
        Assert.Throws<InvalidOperationException>(()=>PlayerCompanyKernel.Post(salaried,c.Id,offer.Id,1,Now));
    }
    [Fact] public void ConstructionPersistsInterruptedFundingAndPartialMaterialsWithoutCreatingSpawnAuthority()
    {
        var w=Funded();var airport=Guid.NewGuid();w=AirportDevelopmentKernel.Plan(w,airport,Layout(),Now).World;var d=w.AirportDevelopments.Single();
        Assert.Throws<InvalidOperationException>(()=>AirportDevelopmentKernel.Order(w,"unfunded",d.Id,10,true,null,100,Now));
        w=AirportDevelopmentKernel.Fund(w,d.Id,Now).World;Assert.False(AirportDevelopmentKernel.Fund(w,d.Id,Now).Changed);
        w=AirportDevelopmentKernel.Order(w,"partial",d.Id,10,true,null,100,Now).World;Assert.False(AirportDevelopmentKernel.Advance(w,Now.AddMinutes(1)).Changed);
        w=AirportDevelopmentKernel.Advance(w,Now.AddMinutes(3)).World;Assert.Equal(10,w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id).AvailableQuantity);
        Assert.False(AirportDevelopmentKernel.Advance(w,Now.AddMinutes(3)).Changed);Assert.Throws<InvalidOperationException>(()=>AirportDevelopmentKernel.Complete(w,d.Id,Now.AddMinutes(3)));
        w=AirportDevelopmentKernel.Order(w,"finish",d.Id,10,true,null,100,Now.AddMinutes(3)).World;w=AirportDevelopmentKernel.Advance(w,Now.AddMinutes(6)).World;w=AirportDevelopmentKernel.Complete(w,d.Id,Now.AddMinutes(6)).World;
        Assert.False(AirportDevelopmentKernel.Complete(w,d.Id,Now.AddMinutes(6)).Changed);Assert.Equal(0,w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id).AvailableQuantity);
        var upgraded=Layout() with {LengthMeters=300,Surface=RunwaySurface.Asphalt};w=AirportDevelopmentKernel.Plan(w,airport,upgraded,Now.AddMinutes(7)).World;Assert.Equal(2,w.AirportDevelopments.Count);Assert.True(w.AirportDevelopments.Last().EarthworksCost>d.EarthworksCost);Assert.Null(w.AirportDevelopments.Last().CompletedUtc);
        Assert.Throws<InvalidOperationException>(()=>AirportDevelopmentKernel.Plan(w,airport,Layout() with {WidthMeters=30},Now.AddMinutes(8)));
    }
    [Fact] public async Task ExistingProspectingTreasuryMigrationPreservesEveryLegacyReceipt()
    {
        var w=Funded();var airport=Guid.NewGuid().ToString("N");
        w=ProspectingCampKernel.Found(w,new(airport,"OLD1","Existing camp",-23,15,true,[ConstructionCapability.BaseLodge]),new("old-presence","synthetic",airport,2,-23,15,0,250,Now,Now),"old-found",Now).World;
        var ledger=w.FinancialLedger.ToArray();var inventory=w.Inventories.ToArray();var jobs=w.Jobs.ToArray();var balance=w.Players.Single().CachedBalance;
        var migrated=PlayerCompanyKernel.MigrateOperations(w).World;Assert.Equal(ledger,migrated.FinancialLedger);Assert.Equal(inventory,migrated.Inventories);Assert.Equal(jobs,migrated.Jobs);Assert.Equal(balance,migrated.Players.Single().CachedBalance);Assert.Equal(0,PlayerCompanyKernel.Balance(migrated,migrated.PlayerCompanies.Single().Id));
        Assert.False(PlayerCompanyKernel.MigrateOperations(migrated).Changed);
        var store=new MemoryEconomyStateStore();await store.InitializeAsync(migrated);Assert.NotNull((await store.LoadAsync())!.Operations.Single().CompanyId);
    }
    [Fact] public async Task CancelledPassengerReservationReleasesFundingWithoutRevenueOrRentalTrap()
    {
        var store=new MemoryEconomyStateStore();var w=Company(Funded());var c=w.PlayerCompanies.Single();var id=Guid.NewGuid();
        w=AircraftMarketKernel.Initialize(w,[new("cancel-test-rental",id,"c208","Synthetic Caravan",AircraftOfferKind.Rental,26000,180,300,.8,200,null,true,"Synthetic")]).World;
        w=AircraftMarketKernel.Acquire(w,"cancel-test-rental",EmployedCargoPrototype.PlayerId,Now,600).World;await store.InitializeAsync(w);
        var service=new EnterpriseService(store,()=>[],new EmployedCargoJobsService(store),new(),()=>Now);await service.RefreshAsync();await service.RequestPassengers(c.Id,A,B,2,500,"Finite funded journey");
        var request=service.World!.PassengerTransfers.Single();await store.ApplyAsync(w=>PassengerTransferKernel.Accept(w,request.Id,"c208",Now,id));
        Assert.True(AircraftMarketKernel.Committed((await store.LoadAsync())!,id));
        await store.ApplyAsync(w=>PassengerTransferKernel.CancelReservation(w,request.Id,Now));w=(await store.LoadAsync())!;
        Assert.False(PassengerTransferKernel.CancelReservation(w,request.Id,Now).Changed);Assert.Equal(10000,PlayerLogisticsKernel.AvailableFunds(w,c.Id,EmployedCargoPrototype.Currency));
        Assert.DoesNotContain(w.FinancialLedger,t=>t.Kind==FinancialTransactionKind.PassengerContractPayment);Assert.False(AircraftMarketKernel.Committed(w,id));
        w=AircraftMarketKernel.Return(w,id,Now).World;Assert.Equal(10000,PlayerCompanyKernel.Balance(w,c.Id));
    }
}
