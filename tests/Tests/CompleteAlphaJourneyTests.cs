using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;
using FrontierAirportBuilder.TestFixtures;

namespace FrontierAirportBuilder.Tests;

public sealed class CompleteAlphaJourneyTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"FrontierCompleteAlpha",Guid.NewGuid().ToString("N"));
    public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
    private static async Task Earn(PilotWageTests.Harness h,int seconds,bool next=false)
    {
        if(next){var offer=(await h.Service.LoadAsync()).Offers.First(o=>o.Employer==h.Employer.Name&&o.CargoMassKilograms<=20);h.Service.SelectedAircraftTypeId=h.Service.AircraftChoices(offer).First().Id;await h.Service.AcceptAsync(offer.JobId);h.Offer=offer;h.Restart();await h.Tracker.InitializeAsync();await h.Tracker.SelectJobsAsync([offer.JobId]);}
        await h.Load();for(var t=0;t<=seconds;t+=2)await h.Tracker.ObserveAsync(h.At(11+t,t>0));
        for(var t=0;t<=11;t++)await h.Tracker.ObserveAsync(h.At(12+seconds+t,true,true));
        Assert.True(h.Tracker.Current.CanUnloadCargo,h.Tracker.Current.Reason);await h.Tracker.UnloadCargoAsync();
    }
    private static async Task DeliverCargo(IEconomyStateStore store,SyntheticPassengerAircraft sim,Guid airframe,string job,
        PassengerEndpoint origin,PassengerEndpoint destination,bool partial=false)
    {
        sim.Sample=sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc.AddMinutes(1),Latitude=origin.Latitude,Longitude=origin.Longitude,IsOnGround=true,GroundSpeedKnots=0};
        PassengerEndpoint? Here(EconomyWorld _,FlightPosition p)=>WorldTracking.DistanceMeters(p.Latitude,p.Longitude,origin.Latitude,origin.Longitude)<2778?origin:WorldTracking.DistanceMeters(p.Latitude,p.Longitude,destination.Latitude,destination.Longitude)<2778?destination:null;
        var service=new CargoJourneyService(store,sim,()=>"",()=>airframe,Here,()=>sim.Sample.ObservedUtc,sim.WaitForRetentionAsync)
        {DispatchGuard=(_,ids)=>{AircraftMarketKernel.RequireDispatch(store.LoadAsync().GetAwaiter().GetResult()!,airframe,ids);return null;}};
        var quantity=(await store.LoadAsync())!.Shipments.Single(s=>s.JobId==job).Quantity;
        await service.PrepareAsync(new Dictionary<string,decimal>{{job,quantity}},[new(6,quantity)]);await service.ApplyAsync();
        Assert.Equal(33+quantity,sim.Weights[5]);await service.PlanLegAsync(destination);
        async Task Sample(PassengerEndpoint p,bool ground=true){sim.Sample=sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc.AddSeconds(1),Latitude=p.Latitude,Longitude=p.Longitude,IsOnGround=ground,GroundSpeedKnots=ground?0:100};await service.ObserveAsync(sim.Sample);}
        for(var i=0;i<=10;i++)await Sample(origin);await service.ArmLegAsync();
        for(var i=0;i<=60;i++)await Sample(i==0?origin:destination,false);
        for(var i=0;i<=11;i++)await Sample(destination);
        Assert.NotNull(service.Manifest!.Legs.Last().Flight!.DeliveryProof);
        if(partial){await service.PrepareAsync(new Dictionary<string,decimal>{{job,quantity/2}},[new(6,quantity/2)]);await service.ApplyAsync();Assert.Equal(quantity/2,(await store.LoadAsync())!.Shipments.Single(s=>s.JobId==job).DeliveredQuantity);}
        await service.PrepareAsync(new Dictionary<string,decimal>{{job,0}},[]);await service.ApplyAsync();
        Assert.Equal(EconomyJobState.Completed,(await store.LoadAsync())!.Jobs.Single(j=>j.Id==job).State);Assert.Equal(33,sim.Weights[5]);Assert.Equal(0,sim.FuelWrites);
        var revision=(await store.LoadAsync())!.Revision;var receipt=service.Manifest!.History.Last();Assert.False((await store.ApplyAsync(w=>CargoJourneyKernel.CommitOperation(w,service.Manifest.Id,receipt.Id,(_,_)=>throw new Exception("No new proof for replay.")))).Changed);Assert.Equal(revision,(await store.LoadAsync())!.Revision);
    }
    private static async Task DeliverPassengers(IEconomyStateStore store,SyntheticPassengerAircraft sim,Guid airframe,string mission,EmployerDestinationCatalogue catalogue)
    {
        var service=new PassengerTransfersService(store,null,catalogue,()=>[new(sim.Sample.AircraftTitle,sim.Sample.AircraftType,"c208")],()=>sim.Sample.ObservedUtc)
        {FreelanceMode=true,SelectedAirframe=()=>airframe,Payload=new PassengerPayloadCoordinator(store,sim,sim,()=>"",sim.WaitForRetentionAsync)};
        await service.RefreshAsync();service.SelectedId=mission;await service.AcceptAsync("c208");await service.SetManifestAsync([75,85]);var t=service.Selected!;
        sim.Sample=sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc.AddMinutes(1),Latitude=t.Origin.Latitude,Longitude=t.Origin.Longitude,IsOnGround=true,GroundSpeedKnots=0};
        async Task Observe(bool dest=false,bool ground=true)
        {
            sim.Sample=sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc.AddSeconds(1),Latitude=dest?t.Destination.Latitude:t.Origin.Latitude,Longitude=dest?t.Destination.Longitude:t.Origin.Longitude,IsOnGround=ground,GroundSpeedKnots=ground?0:100};
            if(service.Selected?.State==PassengerTransferState.Boarded)await service.CheckPayloadAsync();await service.ObserveAsync(sim.Sample);
        }
        for(var i=0;i<=10;i++)await Observe();Assert.True(service.CanBoard,service.Reason);await service.BoardAsync();Assert.Equal(160,sim.Weights[2]+sim.Weights[3]);
        for(var i=0;i<=60;i++)await Observe(i>0,false);for(var i=0;i<=11;i++)await Observe(true);
        Assert.True(service.CanDisembark,service.Reason);await service.DisembarkAsync();Assert.Equal(0,sim.Weights[2]+sim.Weights[3]);
        var paid=(await store.LoadAsync())!;var before=paid.FinancialLedger.Count;await service.DisembarkAsync();Assert.Equal(before,(await store.LoadAsync())!.FinancialLedger.Count);
        Assert.Equal(PassengerTransferState.Delivered,paid.PassengerTransfers.Single(p=>p.Id==mission).State);Assert.Null(paid.PassengerTransfers.Single(p=>p.Id==mission).CompletedWage);
    }

    [Fact] public async Task CareerToPhysicalFreelanceConstructionResourceCompanyAirlineAndRestart()
    {
        var career=new CareerStore(Path.Combine(root,"career"));career.SaveDraft(CareerStage.Opportunities,"Alpha Pilot","namibia");var h=await PilotWageTests.Harness.Create("Missionary");var profile=career.AcceptEmployment(h.Employer.Id);Assert.True(profile.IsActive);
        Assert.Empty((await h.Economy.LoadAsync())!.IndependentAircraft);await Earn(h,7200);Assert.Equal(800,(await h.Economy.LoadAsync())!.Players.Single().CachedBalance);
        var fleetStore=new AircraftFleetStore(Path.Combine(root,"fleet","aircraft-fleet.json"));var fleet=new AircraftFleetViewModel(fleetStore,()=>throw new Exception("No native source in acceptance."));
        var sim=new SyntheticPassengerAircraft{Sample=new(DateTimeOffset.UtcNow,"Synthetic Caravan","C208",-23,15,500,0,0,true)};
        var market=new AircraftMarketService(h.Economy,fleet,()=>[new("Synthetic Caravan","C208","c208"),new("Synthetic C152","C152","c152")]);await market.RefreshAsync();
        var rental=market.World!.AircraftListings.Single(l=>l.TypeId=="c208"&&l.Kind==AircraftOfferKind.Rental);await market.AcquireAsync(rental.Id);Assert.True(AircraftMarketKernel.HasAccess(market.World!,rental.AirframeId));
        var freelance=new FreelanceJobsService(h.Economy,h.Service,()=>rental.AirframeId,[new CareerFreelanceDemandProvider(h.Catalogue)]);var cargo=(await freelance.LoadAsync()).Offers.First(o=>o.Employer.EndsWith(" · freelance"));await freelance.AcceptAsync(cargo.JobId);
        await DeliverCargo(h.Economy,sim,rental.AirframeId,cargo.JobId,new(cargo.OriginLocationId!,cargo.Origin,cargo.OriginLatitude!.Value,cargo.OriginLongitude!.Value),new(cargo.DestinationLocationId!,cargo.Destination,cargo.DestinationLatitude!.Value,cargo.DestinationLongitude!.Value));
        await h.Economy.ApplyAsync(w=>FreelancePassengerOffers.Configure(w,h.Catalogue,sim.Sample.ObservedUtc));var pax=(await h.Economy.LoadAsync())!.PassengerTransfers.First(t=>t.ContractPayment is not null);
        await DeliverPassengers(h.Economy,sim,rental.AirframeId,pax.Id,h.Catalogue);
        await h.Economy.ApplyAsync(w=>AircraftMarketKernel.Bill(w,rental.AirframeId,120,sim.Sample.ObservedUtc));Assert.Equal(6,(await h.Economy.LoadAsync())!.IndependentAircraft.Single().Accrued);
        await h.Economy.ApplyAsync(w=>AircraftMarketKernel.Return(w,rental.AirframeId,sim.Sample.ObservedUtc));
        await Earn(h,64800,true);await market.RefreshAsync();var used=market.World!.AircraftListings.Single(l=>l.TypeId=="c152"&&l.Kind==AircraftOfferKind.Used);await market.AcquireAsync(used.Id);
        await Earn(h,36000,true); // Airport development at 30 cumulative employment hours, after used purchase at 20.
        var builder=new BuilderViewModel(BuilderServices.CreateDryRun(),"");await builder.CheckAsync();await builder.CaptureAsync();builder.AirportName="Alpha Airfield";builder.Identifier="ALPH1";builder.BeginRunwayPlacement();builder.PlaceRunwayEnd(new(0,0));builder.PlaceRunwayEnd(new(0,200));builder.Layout.AddObject(new(40,40),0,SceneryAssets.PrototypeBaseLodgeId);await builder.SaveAirportAsync();Assert.Equal("",builder.Error);var saved=builder.Airports.Single();
        var enterprises=new EnterpriseService(h.Economy,()=>builder.Airports,h.Service,h.Catalogue,()=>sim.Sample.ObservedUtc);
        // Initial enrollment is deliberately empty: this newly created site needs real economic construction.
        await h.Economy.ApplyAsync(w=>new(w with {Revision=w.Revision+1,ConstructionEnrollmentUtc=sim.Sample.ObservedUtc},true));await enterprises.RefreshAsync();
        await enterprises.Plan(saved.Id);var development=enterprises.World!.AirportDevelopments.Single();await enterprises.Fund(development.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>enterprises.RequireConstructionAsync(saved.Id,saved.Definition));
        await enterprises.Order(development.Id,10,false,EmployedCargoPrototype.ErosId,100);var order=enterprises.World!.ConstructionOrders.Single();var job=enterprises.World.Jobs.Single(j=>j.Id==order.JobId);
        await h.Economy.ApplyAsync(w=>FreelanceJobsService.Accept(w,job.Id,used.AirframeId,sim.Sample.ObservedUtc));var origin=h.Catalogue.Find(EmployedCargoPrototype.ErosId)?.ApproximateCoordinates??NamibiaLocationCatalogue.Load().Get(EmployedCargoPrototype.ErosId).ApproximateCoordinates!;
        await DeliverCargo(h.Economy,sim,used.AirframeId,job.Id,new(EmployedCargoPrototype.ErosId,"Eros",origin.Latitude,origin.Longitude),development.Endpoint,true);
        await enterprises.Order(development.Id,development.RequiredKilograms-10,true,null,100);sim.Sample=sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc.AddMinutes(3)};await enterprises.RefreshAsync();await enterprises.Complete(development.Id);await enterprises.RequireConstructionAsync(saved.Id,saved.Definition);
        var presence=new GuardedAvatarSitePresence(()=>new(sim.Sample with {ObservedUtc=sim.Sample.ObservedUtc},1,2,2,PlayerControlMode.OnFoot,new(sim.Sample.ObservedUtc,2,development.Endpoint.Latitude,development.Endpoint.Longitude,500,0,true),"Synthetic synchronized avatar")).Assess(saved,sim.Sample.ObservedUtc);
        Assert.True(presence.IsVerified,presence.Reason);
        await h.Economy.ApplyAsync(w=>ProspectingCampKernel.Found(w,new(saved.Id.ToString("N"),saved.Identifier,saved.Name,saved.Definition.Latitude,saved.Definition.Longitude,true,[ConstructionCapability.BaseLodge]),presence.Evidence!,"alpha-camp",sim.Sample.ObservedUtc));
        await enterprises.RefreshAsync();await enterprises.Create("Alpha Resources",PlayerCompanyKind.ResourceOperator,development.Endpoint,1000);var resources=enterprises.World!.PlayerCompanies.Single(c=>c.Name=="Alpha Resources");var op=enterprises.World.Operations.Single();await enterprises.Mutate(w=>PlayerCompanyKernel.AttachOperation(w,op.Id,resources.Id));
        await enterprises.Mutate(w=>ProspectingCampKernel.AdvanceDay(w,op.Id,"alpha-production",sim.Sample.ObservedUtc));await enterprises.Mutate(w=>PersistentEconomyKernel.EnsurePrototypeGatewayStock(w,new(),sim.Sample.ObservedUtc));
        await enterprises.Mutate(w=>PlayerLogisticsKernel.Publish(w,new("alpha-company-import",op.Id,EmployedCargoPrototype.ErosId,development.Endpoint.Id,OperationArchetypeCatalogue.RationsResourceId,5,100,null,0,15,sim.Sample.ObservedUtc)));
        var contract=enterprises.World!.LogisticsContracts.Single();var companyBefore=PlayerCompanyKernel.Balance(enterprises.World,resources.Id);await h.Economy.ApplyAsync(w=>FreelanceJobsService.Accept(w,contract.JobId,used.AirframeId,sim.Sample.ObservedUtc));
        await DeliverCargo(h.Economy,sim,used.AirframeId,contract.JobId,new(EmployedCargoPrototype.ErosId,"Eros",origin.Latitude,origin.Longitude),development.Endpoint);await enterprises.RefreshAsync();Assert.Equal(companyBefore-102.5m,PlayerCompanyKernel.Balance(enterprises.World!,resources.Id));
        await enterprises.Create("Alpha Airways",PlayerCompanyKind.Airline,development.Endpoint,1000);var airline=enterprises.World!.PlayerCompanies.Single(c=>c.Name=="Alpha Airways");
        await enterprises.RequestPassengers(resources.Id,development.Endpoint,new(EmployedCargoPrototype.ErosId,"Eros",origin.Latitude,origin.Longitude),2,250,"Resource company crew rotation");var serviceRequest=enterprises.World!.PassengerTransfers.Last(t=>t.EmployerId==resources.Id);
        await enterprises.Route(airline.Id,serviceRequest.Origin,serviceRequest.Destination);await enterprises.Post(airline.Id,serviceRequest.Id,200);
        // Rent a supported passenger category again; the used C152 remains owned for cargo.
        await market.RefreshAsync();var secondRental=market.World!.AircraftListings.Last(l=>l.TypeId=="c208"&&l.Kind==AircraftOfferKind.Rental&&!market.World.IndependentAircraft.Any(a=>a.ListingId==l.Id));await market.AcquireAsync(secondRental.Id);
        var ownerBefore=PlayerCompanyKernel.Balance(enterprises.World!,resources.Id);await DeliverPassengers(h.Economy,sim,secondRental.AirframeId,serviceRequest.Id,h.Catalogue);await enterprises.RefreshAsync();
        Assert.Equal(50,PlayerCompanyKernel.Balance(enterprises.World!,airline.Id)-1000);Assert.Equal(ownerBefore-250,PlayerCompanyKernel.Balance(enterprises.World!,resources.Id));
        var path=Path.Combine(root,"restarted","economy-state.json");await new LocalEconomyStateStore(path).InitializeAsync(enterprises.World!);var reloaded=(await new LocalEconomyStateStore(path).LoadAsync())!;
        Assert.Equal(enterprises.World!.FinancialLedger,reloaded.FinancialLedger);Assert.Contains(reloaded.IndependentAircraft,a=>a.AirframeId==used.AirframeId&&!a.Rental);Assert.Contains(reloaded.AirportDevelopments,d=>d.CompletedUtc is not null);Assert.Contains(reloaded.CompanyServices,s=>s.JobId==serviceRequest.Id&&s.SettledUtc is not null);
        var journal=FlightLog.Read(reloaded);
        var airlineReport=Assert.Single(journal.Reports.Where(r=>r.Id==serviceRequest.Id));
        Assert.Equal(200,airlineReport.Income);
        Assert.Contains("Alpha Airways retained $50",airlineReport.Company);
        Assert.True(airlineReport.EstimatedRent>0);
        Assert.Equal(200-airlineReport.EstimatedRent,airlineReport.Net);
        Assert.Contains(journal.Reports,r=>r.Income==800 && r.Ticks==TimeSpan.FromHours(2).Ticks);
        Assert.Contains(journal.Deliveries,d=>d.Update.Contains("Airfield complete"));
        Assert.Equal(journal.Reports,FlightLog.Read(enterprises.World).Reports);
        Assert.True(new CareerStore(Path.Combine(root,"career")).Load().IsActive);Assert.Equal(0,sim.FuelWrites);await fleet.ShutdownAsync();
    }
}
