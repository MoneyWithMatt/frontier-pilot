using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Tests;

public class FlightDeskTests
{
    [Fact] public void MapShowsLivePlayerOrAircraftAndOnlyRestoresAircraftHistory()
    {
        var now=DateTimeOffset.UtcNow;
        var old=new AircraftTelemetry(now.AddHours(-1),"Test","GA",-21,16,5000,20,0,true);
        var aircraft=old with {ObservedUtc=now, Latitude=-22};
        var live=new TrackingWorldState(aircraft,1,1,null,PlayerControlMode.InAircraft,null,"Test").EnsureValid();
        var walking=(live with { CurrentObjectId=2, AvatarObjectId=2, PlayerMode=PlayerControlMode.OnFoot,
            Player=new(now,2,-22.0001,16,5000,20,true) }).EnsureValid();
        Assert.Null(MissionMap.Position(null,null));
        Assert.Equal(new ChartPoint("Last known aircraft",-21,16),MissionMap.Position(null,old));
        Assert.Equal(new ChartPoint("Live aircraft",-22,16),MissionMap.Position(live,old));
        Assert.Equal(new ChartPoint("On foot",-22.0001,16),MissionMap.Position(walking,old));
        Assert.Equal(new ChartPoint("Last known aircraft",-22,16),MissionMap.Position(null,aircraft));
    }

    [Fact] public void AirportOffersIncludeBothDirectionsAndKeepEachBoardsExactIdentity()
    {
        var a=new ChartPoint("A",12,34);
        var b=new ChartPoint("B",12,35);
        var job=new DeskFlight("1",DeskDestination.Jobs,"Cargo","Tools","A → B","$50","Review",false){From=a,To=b};
        var outbound=job with {Destination=DeskDestination.ContractPassenger,From=b with{Name="B airport"},To=a};
        var loop=job with {Id="2",From=b,Active=true};
        var stops=MissionMap.Stops([job,outbound,loop,job with{Id="3",From=null,To=null}]);
        Assert.Equal(2,stops.Length);
        Assert.Equal(new[]{loop,outbound,job},stops.Single(s=>s.Point==b).Choices);
        Assert.Equal(new[]{job,outbound},stops.Single(s=>s.Point==a).Choices);
    }

    [Fact] public async Task ActivitySnapshotsIgnoreRejectedMutationsAndNeverGenerateIncome()
    {
        var world=World();
        var activity=new FlightActivityStore(new MemoryEconomyStateStore());
        await activity.InitializeAsync(world);
        Assert.Equal("On duty",FlightPhase.Current(activity.Latest,null).Title);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>activity.ApplyAsync(_=>throw new InvalidOperationException()));
        Assert.Same(world,activity.Latest);
        var next=await activity.ApplyAsync(w=>EconomyKernel.AcceptJob(w,w.Jobs.First().Id,DateTimeOffset.UtcNow));
        Assert.Same(next.World,activity.Latest);
        Assert.Equal("Load cargo",FlightPhase.Current(next.World,null).Title);
        Assert.Empty(FlightLog.Read(next.World).Reports);
        Assert.Empty(next.World.FinancialLedger);
    }
    [Fact] public void MissionChartUsesShortArcAcrossTheDateLineAndKeepsUnknownRoutesSelectable()
    {
        var item=new DeskFlight("offer",DeskDestination.Jobs,"Cargo","Food","A to B","$90","Review",false);
        Assert.Null(item.Vector);
        Assert.Contains(item,FlightDesk.Suggestions([item]));
        var crossing=item with { From=new("A",0,179.8),To=new("B",0,-179.8) };
        Assert.InRange(crossing.Vector!.Value.DistanceMeters,44000,45000);
        Assert.InRange(crossing.Vector.Value.InitialBearingDegrees,89,91);
    }
    [Fact] public void MapGroupsEquivalentOffersButKeepsEveryOperatorAndAcceptedFlight()
    {
        var f=new DeskFlight("1",DeskDestination.Jobs,"Cargo","Tools","A → B","$50","Review",false);
        var map=FlightDesk.ChartChoices([f,f with{Id="2"},f with{Id="3",Operator="Other"},
            f with{Id="4",Active=true},f with{Id="5",Active=true}]);
        Assert.Equal(4,map.Length);
        Assert.Equal(2,map[0].Similar);
        Assert.Equal(new[]{"1","3","4","5"},map.Select(x=>x.Id));
    }
    private static EconomyWorld World()=>EmployedCargoPrototype.Create(NamibiaLocationCatalogue.Load());
    private static AircraftMarketListing Listing(AircraftOfferKind kind) =>
        new(kind.ToString(),Guid.NewGuid(),"c152","Cessna 152",kind,4200,75,0,1,10,null,true,"Test fixture");

    [Fact]
    public void SuggestionsShowDifferentRoutesAndKeepAllIdenticalCommitments()
    {
        DeskFlight Flight(string id,string route,bool active=false)=>new(id,DeskDestination.Jobs,"Cargo","Food",route,"$200","View",active);
        var jobs=new[]{Flight("1","A"),Flight("2","A"),Flight("3","A") with {Title="Tools"},Flight("4","B"),
            Flight("5","C",true),Flight("6","C",true)};
        Assert.Equal(new[]{"5","6","1","4","3"},FlightDesk.Suggestions(jobs).Select(j=>j.Id));
    }

    [Fact]
    public void GoalUsesConfiguredDepositThenActualAvailableListing()
    {
        var w=World() with {AircraftListings=[Listing(AircraftOfferKind.Rental),Listing(AircraftOfferKind.Used)]};
        var policy=new AircraftMarketPolicy(EntryDeposit:800);
        var rental=FlightDesk.NextGoal(w,policy,400);
        Assert.Equal(50,rental.Progress);
        Assert.Contains("$400",rental.Detail);
        var rented=w with {IndependentAircraft=[new("Rental",w.AircraftListings[0].AirframeId,EmployedCargoPrototype.PlayerId,DateTimeOffset.UtcNow,true,75,800)]};
        var buy=FlightDesk.NextGoal(rented,policy,2100);
        Assert.Contains("152",buy.Title);
        Assert.Equal(50,buy.Progress);
        var due=rented with {IndependentAircraft=[rented.IndependentAircraft[0] with {Accrued=150,Paid=125}]};
        Assert.Contains("Settle",FlightDesk.NextGoal(due,policy,0).Title);
    }

    [Fact]
    public void PartialConstructionReflectsDeliveredStockBeforeEntireOrderArrives()
    {
        var project=new AirportDevelopment("site",Guid.NewGuid(),new("airport","Test",1,2),"TEST","hash",
            EmployedCargoPrototype.PlayerId,3000,100,DateTimeOffset.UtcNow,DateTimeOffset.UtcNow);
        var w=World() with {AirportDevelopments=[project],Inventories=[new("airport",EmployedCargoPrototype.ResourceId,25)]};
        var goal=FlightDesk.NextGoal(w,new(),500);
        Assert.Equal(25,goal.Progress);
        Assert.Equal(DeskDestination.Business,goal.Destination);
    }

    [Fact]
    public void ReceiptsDistinguishCompanyCashFromPlayerIncomeAndExpenses()
    {
        const string player=EmployedCargoPrototype.PlayerId;
        var t=DateTimeOffset.UtcNow;
        var w=World() with {FinancialLedger=[
            new("wage",FinancialTransactionKind.PilotWage,null,"flight","employer",player,300,"TPC",t),
            new("rent",FinancialTransactionKind.AircraftRentalCharge,null,"flight",player,"dealer",30,"TPC",t.AddSeconds(1)),
            new("company",FinancialTransactionKind.CompanyServiceRevenue,null,"flight","customer","company",500,"TPC",t.AddSeconds(2))]};
        Assert.Equal(new[]{"−$30","+$300"},FlightDesk.Recent(w).Select(r=>r.Amount));
    }

    [Theory][InlineData("Missionary")][InlineData("Industrial")][InlineData("Safari")][InlineData("Offshore")]
    public async Task DeskReflectsEmployerAndReordersByReservationWithoutChangingSelection(string category)
    {
        var root=Path.Combine(Path.GetTempPath(),"FrontierDesk",Guid.NewGuid().ToString("N"));
        var store=new CareerStore(root);
        var employer=CareerCatalogue.Employers.Single(e=>e.Category==category);
        store.SaveDraft(CareerStage.Opportunities,"Test Pilot","namibia");
        store.AcceptEmployment(employer.Id);
        DestinationReview Review(string id)=>new(id,"Approved",id,-23,14.6,"Synthetic",DateTimeOffset.UtcNow,[]);
        var catalogue=new EmployerDestinationCatalogue([Review("FYOJ"),Review("FYNG"),Review("FYWB")]);
        var m=new BuilderViewModel(BuilderServices.CreateDryRun(),"",careerStore:store,employerDestinations:catalogue);
        try
        {
            await m.Jobs.InitializeAsync();
            await m.Progression.RefreshAsync();
            await m.Offshore.RefreshAsync();
            var briefing=Assert.IsType<FlightBriefing>(await m.Desk.ReadAsync());
            Assert.Equal("Test Pilot",briefing.Pilot);
            Assert.Equal(employer.Name,briefing.Employer);
            Assert.Contains(employer.WageDisplay,briefing.Terms);
            Assert.DoesNotContain(briefing.Flights,x=>x.Active||x.Destination==DeskDestination.ContractCargo);
            if(category=="Offshore")Assert.Contains(briefing.Flights,x=>x.Destination==DeskDestination.Offshore);
            var job=briefing.Flights.First(x=>x.Destination==DeskDestination.Jobs);
            m.Jobs.SelectedOffer=m.Jobs.Offers.Single(o=>o.JobId==job.Id);
            m.Jobs.SelectedCompanyAircraft=m.Jobs.CompanyAircraftChoices.First();
            await m.Jobs.AcceptSelectedAsync();
            var id=m.Fleet.SelectedAirframeId;
            var next=(await m.Desk.ReadAsync())!.Flights.First();
            Assert.True(next.Active);
            Assert.Equal(DeskDestination.Cargo,next.Destination);
            Assert.Equal(job.Id,next.Id);
            Assert.Equal(id,m.Fleet.SelectedAirframeId);
            Assert.Single(m.Jobs.ReservedJobs);
        }
        finally{await m.Fleet.ShutdownAsync();if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
