using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;
using System.Text.Json.Nodes;

namespace FrontierAirportBuilder.Tests;

public sealed class PlayableAlphaTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"FrontierAlphaTests",Guid.NewGuid().ToString("N"));
    private static readonly DateTimeOffset Utc=DateTimeOffset.Parse("2026-10-17T10:00:00Z");
    public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
    private AircraftFleetViewModel Fleet()=>new(new AircraftFleetStore(Path.Combine(root,"fleet","aircraft-fleet.json")),()=>throw new Exception("Synthetic tests must never open a native source."));
    private static async Task Fly(PilotWageTests.Harness h,int seconds)
    {
        await h.Load();
        for(var t=0;t<=seconds;t+=2)await h.Tracker.ObserveAsync(h.At(11+t,t>0));
        for(var t=0;t<=11;t++)await h.Tracker.ObserveAsync(h.At(12+seconds+t,true,true));
        Assert.True(h.Tracker.Current.CanUnloadCargo,h.Tracker.Current.Reason);
        await h.Tracker.UnloadCargoAsync();
    }

    [Theory][InlineData("Missionary",400,"c152")][InlineData("Safari",400,"pa28")][InlineData("Industrial",650,"c208")][InlineData("Offshore",800,"vision-jet")]
    public async Task TwoHoursOfEachCareerUnlocksRentalWithoutOwnershipOrResignation(string career,decimal rate,string type)
    {
        var h=await PilotWageTests.Harness.Create(career);await Fly(h,7200);
        var w=(await h.Economy.LoadAsync())!;var earned=2*rate+(career=="Safari"?80:0);Assert.Equal(earned,w.Players.Single().CachedBalance);
        Assert.Equal(2*rate,Assert.Single(w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.PilotWage)).Amount);
        if(career=="Safari")Assert.Equal(80,Assert.Single(w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.SafariTip)).Amount);
        var fleet=Fleet();var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic","TEST",type)]);
        await market.RefreshAsync();var listings=market.World!.AircraftListings.ToArray();
        await market.RefreshAsync();Assert.Equal(listings,market.World!.AircraftListings);
        Assert.Empty(market.World.IndependentAircraft);
        var l=listings.Single(x=>x.TypeId==type&&x.Kind==AircraftOfferKind.Rental);
        await market.AcquireAsync(l.Id);var a=Assert.Single(market.World.IndependentAircraft);
        Assert.True(a.Rental);Assert.Equal(600,a.Deposit);Assert.Equal(earned-600,market.World.Players.Single().CachedBalance);
        Assert.Equal(h.Employer.Id,market.World.Players.Single().EmployerBusinessId);
        Assert.Equal(AircraftMarketKernel.Dealer,fleet.FindAirframe(a.AirframeId)!.OwnerEntityId);
        Assert.True(AircraftMarketKernel.HasAccess(market.World,a.AirframeId));
        Assert.Single(market.World.FinancialLedger.Where(x=>x.Kind==FinancialTransactionKind.PilotWage));
        await market.AcquireAsync(l.Id);Assert.Single(market.World.IndependentAircraft);
        await fleet.ShutdownAsync();
    }

    [Fact] public async Task CareerRentalFreelancePurchaseBusinessSelfDeliveryAndRestart()
    {
        var h=await PilotWageTests.Harness.Create("Missionary");await Fly(h,7200);
        var fleet=Fleet();var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic aircraft","TEST","c152")],clock:()=>Utc);
        await market.RefreshAsync();var rental=market.World!.AircraftListings.Single(x=>x.TypeId=="c152"&&x.Kind==AircraftOfferKind.Rental);
        await market.AcquireAsync(rental.Id);
        var provider=new CareerFreelanceDemandProvider(h.Catalogue);
        var freelance=new FreelanceJobsService(h.Economy,h.Service,()=>rental.AirframeId,[provider]);
        var offer=(await freelance.LoadAsync()).Offers.First(x=>x.Employer.EndsWith(" · freelance",StringComparison.Ordinal));
        await freelance.AcceptAsync(offer.JobId);
        h.Offer=offer;h.Restart();await h.Tracker.InitializeAsync();await h.Tracker.SelectJobsAsync([offer.JobId]);
        await Fly(h,60);
        var w=(await h.Economy.LoadAsync())!;
        Assert.Single(w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.JobPayment&&t.JobId==offer.JobId));
        Assert.Single(w.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.PilotWage));
        await h.Economy.ApplyAsync(current=>AircraftMarketKernel.Bill(current,rental.AirframeId,60,Utc.AddHours(3)));
        var billed=(await h.Economy.LoadAsync())!;Assert.Equal(1.5m,billed.IndependentAircraft.Single().Accrued);
        Assert.False((await h.Economy.ApplyAsync(current=>AircraftMarketKernel.Bill(current,rental.AirframeId,60,Utc.AddHours(3)))).Changed);
        Assert.False((await h.Economy.ApplyAsync(current=>EconomyKernel.CompleteDelivery(current,
            new(current.Shipments.Single(s=>s.JobId==offer.JobId).DeliveryEvidenceId!,"test",offer.JobId,current.Jobs.Single(j=>j.Id==offer.JobId).ShipmentId,offer.OriginLocationId!,offer.DestinationLocationId!,current.Jobs.Single(j=>j.Id==offer.JobId).CompletedUtc!.Value,"Completed history cannot pay twice.")))).Changed);
        await h.Economy.ApplyAsync(current=>AircraftMarketKernel.Return(current,rental.AirframeId,Utc.AddHours(3)));
        var employment=(await h.Service.LoadAsync()).Offers.First(x=>x.Employer==h.Employer.Name&&x.CargoMassKilograms<=20);
        h.Service.SelectedAircraftTypeId=h.Service.AircraftChoices(employment).First().Id;
        await h.Service.AcceptAsync(employment.JobId);h.Offer=employment;h.Restart();await h.Tracker.InitializeAsync();await h.Tracker.SelectJobsAsync([employment.JobId]);
        await Fly(h,64800);
        await market.RefreshAsync();var used=market.World!.AircraftListings.Single(x=>x.TypeId=="c152"&&x.Kind==AircraftOfferKind.Used);
        await market.AcquireAsync(used.Id);Assert.False(market.World!.IndependentAircraft.Single(x=>x.ListingId==used.Id).Rental);
        w=(await h.Economy.LoadAsync())!;
        var airport=Guid.NewGuid().ToString("N");var now=Utc.AddDays(3);
        var candidate=new AirportSiteCandidate(airport,"ALPH1","Alpha Airfield",-22.5,14.5,true,[ConstructionCapability.BaseLodge]);
        var presence=new VerifiedSitePresenceEvidence("alpha-presence","synthetic-avatar-fixture",airport,42,-22.5,14.5,0,250,now,now);
        w=ProspectingCampKernel.Found(w,candidate,presence,"alpha-found",now).World;
        var op=w.Operations.Single();w=ProspectingCampKernel.AdvanceDay(w,op.Id,"alpha-day",now.AddDays(1)).World;
        w=PersistentEconomyKernel.EnsurePrototypeGatewayStock(w,new(),now).World;
        var site=w.Sites.Single();var before=w.Players.Single().CachedBalance;
        w=PlayerLogisticsKernel.Publish(w,new("alpha-import",op.Id,EmployedCargoPrototype.ErosId,site.LocationId,OperationArchetypeCatalogue.RationsResourceId,5,10,null,0,15,now)).World;
        var c=w.LogisticsContracts.Single();w=FreelanceJobsService.Accept(w,c.JobId,used.AirframeId,now).World;
        var path=Path.Combine(root,"economy-state.json");var persisted=new LocalEconomyStateStore(path);await persisted.InitializeAsync(w);
        var service=new EmployedCargoJobsService(persisted,employer:h.Employer,destinations:h.Catalogue,utcNow:()=>now);
        var display=service.Present(w,true).ReservedJobs.Single(x=>x.JobId==c.JobId);
        var tracker=new FlightAttemptTracker(persisted,new MemoryFlightAttemptStore(),utcNow:()=>now.AddHours(1)){AdditionalLocationResolver=h.Catalogue.Find};
        await tracker.InitializeAsync();await tracker.SelectJobsAsync([c.JobId]);
        AircraftTelemetry At(int second,bool dest,bool ground)=>new(now.AddSeconds(second),"Synthetic aircraft","TEST",(dest?display.DestinationLatitude:display.OriginLatitude)!.Value,(dest?display.DestinationLongitude:display.OriginLongitude)!.Value,ground?500:2000,0,ground?0:100,ground);
        for(var t=0;t<=10;t++)await tracker.ObserveAsync(At(t,false,true));await tracker.LoadCargoAsync();
        for(var t=11;t<=75;t++)await tracker.ObserveAsync(At(t,t>11,false));
        for(var t=76;t<=87;t++)await tracker.ObserveAsync(At(t,true,true));
        Assert.True(tracker.Current.CanUnloadCargo,tracker.Current.Reason);await tracker.UnloadCargoAsync();
        var restarted=(await new LocalEconomyStateStore(path).LoadAsync())!;
        Assert.Equal(OperationLogisticsContractState.Completed,restarted.LogisticsContracts.Single().State);
        Assert.Equal(before-2.5m,restarted.Players.Single().CachedBalance); // Self payout cancels; imported goods cost real funds.
        Assert.Equal(65,restarted.Inventories.Single(x=>x.LocationId==site.LocationId&&x.ResourceId==OperationArchetypeCatalogue.RationsResourceId).AvailableQuantity);
        Assert.Equal(w.IndependentAircraft,restarted.IndependentAircraft);Assert.Single(restarted.Sites);Assert.Single(restarted.Operations);
        Assert.Equal(h.Employer.Id,restarted.Players.Single().EmployerBusinessId);restarted.EnsureValid();
        await fleet.ShutdownAsync();
    }

    [Fact] public async Task UnfundedPurchaseUnsupportedTypeBillingDebtAndReturnAreGuarded()
    {
        var h=await PilotWageTests.Harness.Create("Missionary");var fleet=Fleet();
        var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic","TEST","c152")]);await market.RefreshAsync();
        var rental=market.World!.AircraftListings.Single(x=>x.TypeId=="c152"&&x.Kind==AircraftOfferKind.Rental);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>market.AcquireAsync(rental.Id));
        await Fly(h,7200);await market.AcquireAsync(rental.Id);
        var w=(await h.Economy.LoadAsync())!;
        Assert.Throws<InvalidOperationException>(()=>AircraftMarketKernel.Acquire(w,w.AircraftListings.First(x=>x.TypeId=="h125").Id,EmployedCargoPrototype.PlayerId,Utc,600));
        w=AircraftMarketKernel.Bill(w,rental.AirframeId,20*3600,Utc.AddDays(1)).World;
        Assert.Equal(0,w.Players.Single().CachedBalance);Assert.Equal(1000,w.IndependentAircraft.Single().Debt);
        Assert.False(AircraftMarketKernel.HasAccess(w,rental.AirframeId));
        Assert.Throws<InvalidOperationException>(()=>AircraftMarketKernel.Return(w,rental.AirframeId,Utc.AddDays(1)));
        Assert.False(AircraftMarketKernel.Bill(w,rental.AirframeId,1,Utc.AddDays(1)).Changed);
        var tampered=w with {IndependentAircraft=w.IndependentAircraft.Select(a=>a with {Paid=a.Accrued}).ToArray()};
        Assert.Throws<InvalidDataException>(()=>tampered.EnsureValid());await fleet.ShutdownAsync();
    }

    [Fact] public async Task CorruptAndFutureEconomyFilesArePreserved()
    {
        Directory.CreateDirectory(root);var path=Path.Combine(root,"economy-state.json");
        var store=new LocalEconomyStateStore(path);await store.InitializeAsync(EmployedCargoPrototype.Create(NamibiaLocationCatalogue.Load()));
        var json=JsonNode.Parse(await File.ReadAllTextAsync(path))!;json["SchemaVersion"]=999;await File.WriteAllTextAsync(path,json.ToJsonString());
        var bytes=await File.ReadAllBytesAsync(path);await Assert.ThrowsAsync<IOException>(()=>store.LoadAsync());Assert.Equal(bytes,await File.ReadAllBytesAsync(path));
        await File.WriteAllTextAsync(path,"{broken");await Assert.ThrowsAsync<IOException>(()=>store.LoadAsync());Assert.Equal("{broken",await File.ReadAllTextAsync(path));
    }

    [Fact] public async Task ObservedFleetCounterBillsOnceAcrossReopenAndConcurrentAcquisition()
    {
        var h=await PilotWageTests.Harness.Create("Missionary");await Fly(h,7200);
        var fleet=Fleet();var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic","TEST","c152")]);await market.RefreshAsync();
        var path=Path.Combine(root,"economy-state.json");var first=new LocalEconomyStateStore(path);await first.InitializeAsync(market.World!);
        var l=market.World!.AircraftListings.Single(x=>x.TypeId=="c152"&&x.Kind==AircraftOfferKind.Rental);
        var second=new LocalEconomyStateStore(path);
        await Task.WhenAll(first.ApplyAsync(w=>AircraftMarketKernel.Acquire(w,l.Id,EmployedCargoPrototype.PlayerId,DateTimeOffset.UtcNow,600)),second.ApplyAsync(w=>AircraftMarketKernel.Acquire(w,l.Id,EmployedCargoPrototype.PlayerId,DateTimeOffset.UtcNow,600)));
        var acquired=(await first.LoadAsync())!;Assert.Single(acquired.IndependentAircraft);Assert.Single(acquired.FinancialLedger.Where(t=>t.Kind==FinancialTransactionKind.AircraftRentalDeposit));
        fleet.ReconcileIndependentAircraft(acquired);await fleet.ShutdownAsync();
        var fleetStore=new AircraftFleetStore(Path.Combine(root,"fleet","aircraft-fleet.json"));var physical=fleetStore.Load();
        // Counter fixture represents one hour already qualified by the existing exposure accumulator.
        fleetStore.Commit(physical with {Revision=physical.Revision+1,Aircraft=physical.Aircraft.Select(a=>a.Id==l.AirframeId?a with {ObservedAirborneSeconds=3600}:a).ToArray()},physical.Revision);
        var reopened=Fleet();var resumed=new AircraftMarketService(second,reopened,()=>[new("Synthetic","TEST","c152")]);await resumed.RefreshAsync();
        Assert.Equal(90,resumed.World!.IndependentAircraft.Single().Accrued);Assert.Equal(3600,resumed.World.IndependentAircraft.Single().BilledSeconds);
        var bytes=await File.ReadAllBytesAsync(path);await resumed.RefreshAsync();Assert.Equal(bytes,await File.ReadAllBytesAsync(path));
        await resumed.ReturnAsync(l.AirframeId);Assert.Equal(710,resumed.World!.Players.Single().CachedBalance);
        Assert.False(AircraftMarketKernel.HasAccess(resumed.World,l.AirframeId));Assert.Equal("Dealer-owned rental; independent operational access only",reopened.FindAirframe(l.AirframeId)!.OwnershipLabel);
        Assert.False(AircraftMarketKernel.Return(resumed.World,l.AirframeId,DateTimeOffset.UtcNow).Changed);
        await reopened.ShutdownAsync();
    }

    [Fact] public async Task FreelanceCrossCareerAccessPinsAircraftAndPreventsReturningCommittedRental()
    {
        var h=await PilotWageTests.Harness.Create("Missionary");await Fly(h,7200);
        var fleet=Fleet();var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic","TEST","c152")]);await market.RefreshAsync();
        var l=market.World!.AircraftListings.Single(x=>x.TypeId=="c152"&&x.Kind==AircraftOfferKind.Rental);await market.AcquireAsync(l.Id);
        var board=new FreelanceJobsService(h.Economy,h.Service,()=>l.AirframeId,[new CareerFreelanceDemandProvider(h.Catalogue)]);
        var snapshot=await board.LoadAsync();var current=(await h.Economy.LoadAsync())!;
        var offshoreIds=current.Jobs.Where(j=>j.EmployerBusinessId==CareerFreelanceDemandProvider.Broker+"-offshore").Select(j=>j.Id).ToHashSet();
        var offer=snapshot.Offers.First(x=>offshoreIds.Contains(x.JobId));
        await board.AcceptAsync(offer.JobId);var w=(await h.Economy.LoadAsync())!;
        Assert.Equal(l.AirframeId,w.Jobs.Single(j=>j.Id==offer.JobId).IndependentAirframeId);
        Assert.Throws<InvalidOperationException>(()=>AircraftMarketKernel.Return(w,l.AirframeId,DateTimeOffset.UtcNow));
        Assert.Throws<InvalidOperationException>(()=>FreelanceJobsService.Accept(w,offer.JobId,Guid.NewGuid(),DateTimeOffset.UtcNow));
        Assert.Throws<InvalidOperationException>(()=>AircraftMarketKernel.RequireDispatch(w,Guid.NewGuid(),[offer.JobId]));
        var salary=w.Jobs.First(j=>j.State==EconomyJobState.Offered&&j.EmployerBusinessId==h.Employer.Id);
        Assert.Throws<InvalidOperationException>(()=>FreelanceJobsService.Accept(w,salary.Id,l.AirframeId,DateTimeOffset.UtcNow));
        Assert.Equal(h.Employer.Id,w.Players.Single().EmployerBusinessId);await fleet.ShutdownAsync();
    }
}
