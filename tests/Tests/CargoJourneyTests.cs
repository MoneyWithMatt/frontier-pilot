using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;
using FrontierAirportBuilder.TestFixtures;
using System.Text.Json.Nodes;

namespace FrontierAirportBuilder.Tests;

public sealed class CargoJourneyTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "FrontierCargoJourneyTests", Guid.NewGuid().ToString("N"));
    private readonly Guid airframe = Guid.NewGuid();
    private readonly SyntheticPassengerAircraft sim = new();
    private static readonly PassengerEndpoint Origin = new("prototype-gateway", "Synthetic Eros", -23, 15);
    private static readonly PassengerEndpoint A = new("prototype-mine", "Synthetic A", -23, 15.2);
    private static readonly PassengerEndpoint B = new("prototype-community", "Synthetic B", -23, 15.4);
    private static readonly PassengerEndpoint C = new("prototype-lodge", "Synthetic C", -23, 15.6);
    private static readonly PassengerEndpoint[] Places = [Origin, A, B, C];
    private LocalEconomyStateStore Store => new(Path.Combine(root, "economy-state.json"));
    private CargoJourneyService NewService(Guid? selected = null, Action<AircraftLoadingSnapshot, bool>? authorize = null, IEconomyStateStore? store = null) =>
        new(store ?? Store, sim, () => "", () => selected ?? airframe, (_, p) => Places.SingleOrDefault(e => WorldTracking.DistanceMeters(e.Latitude, e.Longitude, p.Latitude, p.Longitude) <= 2778), () => sim.Sample.ObservedUtc, sim.WaitForRetentionAsync) { AuthorizeHandling = authorize };
    private async Task<CargoJourneyService> Create(bool hourly = false)
    {
        var w = EconomyPrototypeSeed.Create();
        w = w with {
            Businesses = w.Businesses.Select(b => b.Id == "prototype-system-cargo" ? b with { PilotHourlyRate = hourly ? 400 : null } : b).ToArray(),
            Resources = [new("medicine", "Medical supplies", "supplies", "kg"), new("food", "Food supplies", "supplies", "kg")],
            Inventories = [new(Origin.Id, "medicine", 100), new(Origin.Id, "food", 100), new(A.Id, "food", 100)],
            Needs = [new("need-mine", A.Id, "medicine", 10), new("need-community", B.Id, "food", 25), new("need-lodge", B.Id, "food", 7)],
            Requirements = w.Requirements.Select(r => r.Id switch {
                "requirement-mine" => r with { Quantity=10, ResourceId="medicine" },
                "requirement-community" => r with { Quantity=25, ResourceId="food" },
                _ => r with { Quantity=7, ResourceId="food", OriginLocationId=A.Id, DestinationLocationId=B.Id } }).ToArray()
        };
        await Store.InitializeAsync(w.EnsureValid());
        await Store.ApplyAsync(w => EconomyKernel.AcceptJob(w, "job-mine", sim.Sample.ObservedUtc));
        await Store.ApplyAsync(w => EconomyKernel.AcceptJob(w, "job-community", sim.Sample.ObservedUtc));
        return NewService();
    }
    private async Task Handle(CargoJourneyService s, Dictionary<string, decimal> desired, params CargoStationAllocation[] allocations)
    { await s.PrepareAsync(desired, allocations); await s.ApplyAsync(); }
    private async Task Observe(CargoJourneyService s, double lat, double lon, bool ground = true, int seconds = 1)
    {
        sim.Sample = sim.Sample with { ObservedUtc = sim.Sample.ObservedUtc.AddSeconds(seconds), Latitude=lat, Longitude=lon, IsOnGround=ground, GroundSpeedKnots=ground?0:100 };
        await s.ObserveAsync(sim.Sample);
    }
    private async Task Depart(CargoJourneyService s, PassengerEndpoint next)
    {
        await s.PlanLegAsync(next);
        for (var i=0;i<=10;i++) await Observe(s, sim.Sample.Latitude, sim.Sample.Longitude);
        await s.ArmLegAsync();
    }
    private async Task Fly(CargoJourneyService s, PassengerEndpoint from, PassengerEndpoint to)
    {
        await Depart(s, to);
        for (var i=1;i<=12;i++) await Observe(s, from.Latitude, from.Longitude+(to.Longitude-from.Longitude)*i/12, false);
        for (var i=0;i<=10;i++) await Observe(s, to.Latitude, to.Longitude);
        Assert.NotNull(s.Manifest!.Legs.Last().SettledUtc);
    }
    [Fact] public async Task BannerFollowsTheActualPlanFlightProofAndUnloadWithoutManualArrivalRefresh()
    {
        var service=await Create(true);
        var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"Synthetic");
        await vm.RefreshAsync();
        string Phase()=>FlightPhase.Current(service.World,airframe,vm,utc:sim.Sample.ObservedUtc).Title;
        Assert.Equal("Load cargo",Phase());
        vm.SelectCargo(vm.Consignments.Single(c=>c.JobId=="job-mine"));
        Assert.Equal("Choose a station",Phase());
        vm.ChooseStation(vm.Stations.Single(s=>s.Index==6));
        Assert.Equal("Confirm plan",Phase());
        await vm.HandleCargoAsync();
        Assert.Equal("Load planned",Phase());
        Assert.Equal("Renew approval",FlightPhase.Current(service.World,airframe,vm,utc:sim.Sample.ObservedUtc.AddMinutes(6)).Title);
        Assert.Equal("Check aircraft",FlightPhase.Current(service.World,Guid.NewGuid()).Title);
        await vm.HandleCargoAsync();
        Assert.Equal("Cargo loaded",Phase());
        vm.SelectedStop=vm.Stops.Single(s=>s.Endpoint==A);
        await vm.PrepareDepartureAsync();
        Assert.Equal("Departure planned",Phase());
        async Task Sample(double lon,bool ground)
        {
            sim.Sample=sim.Sample with{ObservedUtc=sim.Sample.ObservedUtc.AddSeconds(1),Longitude=lon,IsOnGround=ground,GroundSpeedKnots=ground?0:100};
            await vm.ObserveAsync(sim.Sample);
        }
        for(int i=0;i<=10;i++)await Sample(Origin.Longitude,true);
        await vm.PrepareDepartureAsync();
        Assert.Equal("Ready to fly",Phase());
        Assert.Equal("Tracking paused",FlightPhase.Current(service.World,airframe,vm,false).Title);
        for(int i=1;i<=12;i++)await Sample(Origin.Longitude+(A.Longitude-Origin.Longitude)*i/12,false);
        Assert.Equal("In flight",Phase());
        for(int i=0;i<=10;i++)await Sample(A.Longitude,true);
        Assert.Equal("Unload cargo",Phase());
        Assert.Equal(0,Assert.Single(FlightLog.Read(service.World!).Reports).Income);
        var row=Assert.Single(vm.Consignments.Where(c=>c.Status=="DELIVER HERE"));
        vm.DeliverConsignment(row);
        Assert.Equal("Confirm plan",Phase());
        await vm.HandleCargoAsync();
        Assert.Equal("Unload planned",Phase());
        await vm.HandleCargoAsync();
        var saved=(await Store.LoadAsync())!;
        var report=Assert.Single(FlightLog.Read(saved).Reports);
        Assert.Equal(10,report.DeliveredKg);
        Assert.Equal(saved.Players.Single().CachedBalance,report.Net);
        Assert.Equal("Load cargo",Phase()); // second reserved job remains
        Assert.Equal(2,sim.Writes);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task TwoDestinationsIntermediatePickupRestartAndIndependentSettlement(bool hourly)
    {
        var s = await Create(hourly);
        var originInventory = (await Store.LoadAsync())!.Inventories.ToArray();
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10},{"job-community",25}}, [new CargoStationAllocation(6,35)]);
        Assert.Equal(33, sim.Weights[5]); Assert.Empty(s.Manifest!.Cargo);
        var proposed = CargoDispatchDocument.Render(s.World, s.Manifest, "SYNTHETIC", s.Live);
        Assert.Contains("PROPOSED / PENDING",proposed); Assert.Contains("TOTAL COMMITTED CARGO: 0",proposed);
        await s.ApplyAsync(); Assert.Equal(68,sim.Weights[5]); Assert.Equal(35,s.Manifest!.Cargo.Sum(c=>c.Kilograms));
        Assert.Equal(originInventory,(await Store.LoadAsync())!.Inventories);
        var writes=sim.Writes; await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync()); Assert.Equal(writes,sim.Writes);
        await Fly(s, Origin, A);
        Assert.Empty((await Store.LoadAsync())!.FinancialLedger);
        s=NewService(); await s.RefreshAsync();
        await Handle(s,new(){{"job-mine",0}},new CargoStationAllocation(6,25));
        Assert.Equal(58,sim.Weights[5]); Assert.Equal("job-community",Assert.Single(s.Manifest!.Cargo).JobId);
        var w=(await Store.LoadAsync())!; Assert.Equal(EconomyJobState.Completed,w.Jobs.Single(x=>x.Id=="job-mine").State);
        Assert.Equal(EconomyJobState.Accepted,w.Jobs.Single(x=>x.Id=="job-community").State);
        Assert.Equal(10,w.Inventories.Single(x=>x.LocationId==A.Id&&x.ResourceId=="medicine").AvailableQuantity);
        var sheet=CargoDispatchDocument.Render(w,s.Manifest,"SYNTHETIC",s.Live);
        Assert.Contains("TOTAL COMMITTED CARGO: 25",sheet); Assert.Contains("RETAIN ABOARD",sheet);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        await Handle(s,new(){{"job-lodge",7}},new CargoStationAllocation(6,32)); Assert.Equal(65,sim.Weights[5]);
        Assert.Equal(93,(await Store.LoadAsync())!.Inventories.Single(x=>x.LocationId==A.Id&&x.ResourceId=="food").AvailableQuantity);
        await Fly(s,A,B);
        await Handle(s,new(){{"job-community",0}},new CargoStationAllocation(6,7)); Assert.Equal(40,sim.Weights[5]);
        await Handle(s,new(){{"job-lodge",0}}); Assert.Equal(33,sim.Weights[5]); Assert.Empty(s.Manifest!.Cargo);
        w=(await Store.LoadAsync())!; Assert.All(w.Jobs,j=>Assert.Equal(EconomyJobState.Completed,j.State));
        Assert.Equal(32,w.Inventories.Single(x=>x.LocationId==B.Id&&x.ResourceId=="food").AvailableQuantity);
        Assert.Equal(hourly?2:3,w.FinancialLedger.Count);
        Assert.Equal(hourly?2.44m:330,w.Players.Single().CachedBalance);
        var log=FlightLog.Read(w);
        Assert.Equal(2,log.Reports.Count);
        Assert.Equal(w.Players.Single().CachedBalance,log.Reports.Sum(r=>r.Net));
        Assert.Equal(42,log.Reports.Sum(r=>r.DeliveredKg));
        Assert.Contains(log.Deliveries,x=>x.Delivered==32 && x.Stock==32);
        Assert.Equal(log.Reports,FlightLog.Read((await Store.LoadAsync())!).Reports);
        Assert.Equal(new decimal[]{80,30,0,0,0,33},sim.Weights); Assert.Equal(0,sim.FuelWrites);
        var final=CargoDispatchDocument.Render(w,s.Manifest,"SYNTHETIC",s.Live);
        Assert.Contains("TOTAL COMMITTED CARGO: 0",final); Assert.DoesNotContain("PROPOSED / PENDING",final);
        Assert.False(CargoJourneyKernel.Occupied(w));
    }
    [Fact] public async Task PartialQuantitiesKeepReservedRemainderAndIndependentResourcesInOneStation()
    {
        var s=await Create();
        await Handle(s,new(){{"job-mine",4},{"job-community",9}},new CargoStationAllocation(6,13)); Assert.Equal(46,sim.Weights[5]);
        await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));
        await Fly(s,Origin,A);
        await Handle(s,new(){{"job-mine",6}},new CargoStationAllocation(6,31)); Assert.Equal(64,sim.Weights[5]);
        Assert.Empty((await Store.LoadAsync())!.FinancialLedger);
        await Handle(s,new(){{"job-mine",0}},new CargoStationAllocation(6,25)); Assert.Equal(58,sim.Weights[5]);
        Assert.Single((await Store.LoadAsync())!.FinancialLedger);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task ThroughStopAndPartialDeliveryDeferWagesUntilFullDeliveryThenReleaseEachEligibleLegOnce(bool cFirst)
    {
        var s=await Create(true);await Handle(s,new(){{"job-community",25}},new CargoStationAllocation(6,25));
        await Fly(s,Origin,A);Assert.Empty((await Store.LoadAsync())!.FinancialLedger);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        await Handle(s,new(){{"job-lodge",7}},new CargoStationAllocation(6,32));await Fly(s,A,B);
        Assert.Empty((await Store.LoadAsync())!.FinancialLedger);
        if(cFirst)await Handle(s,new(){{"job-lodge",0}},new CargoStationAllocation(6,25));
        Assert.Equal(cFirst?1:0,(await Store.LoadAsync())!.FinancialLedger.Count);
        await Handle(s,new(){{"job-community",15}},new CargoStationAllocation(6,cFirst?15:22));
        Assert.Equal(cFirst?1:0,(await Store.LoadAsync())!.FinancialLedger.Count);
        await Handle(s,new(){{"job-community",0}},cFirst?[]:[new CargoStationAllocation(6,7)]);
        if(!cFirst)await Handle(s,new(){{"job-lodge",0}});
        var w=(await Store.LoadAsync())!;Assert.Equal(2,w.FinancialLedger.Count);Assert.Equal(2.44m,w.Players.Single().CachedBalance);
        Assert.Equal(2,w.FinancialLedger.Select(t=>t.EvidenceId).Distinct().Count());
    }
    [Fact] public async Task ArrivalCannotAuthorizeEarlyWageAndCompletedLegAuditCannotLoseOrChangeReceipt()
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));await Fly(s,Origin,A);
        var before=(await Store.LoadAsync())!;
        await Handle(s,new(){{"job-mine",0}});var w=(await Store.LoadAsync())!;var paid=w.FinancialLedger.Single();
        Assert.Throws<InvalidDataException>(()=>(before with {FinancialLedger=[paid],Players=before.Players.Select(p=>p with{CachedBalance=paid.Amount}).ToArray()}).EnsureValid());
        Assert.Throws<InvalidDataException>(()=>(w with {FinancialLedger=[]}).EnsureValid());
        Assert.Throws<InvalidDataException>(()=>(w with {FinancialLedger=[paid with{Amount=paid.Amount+1}]}).EnsureValid());
        Assert.Throws<InvalidDataException>(()=>(w with {FinancialLedger=[paid with{Wage=paid.Wage! with{HourlyRate=800}}]}).EnsureValid());
    }
    [Fact] public async Task PartialSetterDisconnectRestartCompletesOnlyRemainingTargets()
    {
        var s=await Create(); await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10},{"job-community",25}},[new(3,10),new CargoStationAllocation(6,25)]);
        sim.FailAfterStation=1; await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());
        Assert.Equal(10,sim.Weights[2]); Assert.Equal(33,sim.Weights[5]);
        Assert.Empty((await Store.LoadAsync())!.CargoAirframes.Single().Cargo);
        await s.ObserveAsync(null); s=NewService(); await s.ApplyAsync();
        Assert.Equal(10,sim.Weights[2]); Assert.Equal(58,sim.Weights[5]); Assert.Equal(2,sim.Writes);
        Assert.Equal(2,s.Manifest!.Cargo.Length); Assert.Equal(2,(await Store.LoadAsync())!.CargoTransfers.Count);
    }
    [Fact] public async Task SetterThrowsAfterAllTargetsRetryDoesNotDuplicateMass()
    {
        var s=await Create(); await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        sim.FailAfterStation=1; await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());
        await NewService().ApplyAsync(); Assert.Equal(43,sim.Weights[5]); Assert.Equal(1,sim.Writes);
        Assert.Equal(10,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
    }
    private sealed class FailCargoCommitOnce(IEconomyStateStore inner) : IEconomyStateStore
    {
        private bool fail=true;
        public string StoragePath=>inner.StoragePath;
        public Task<EconomyWorld?> LoadAsync(CancellationToken token=default)=>inner.LoadAsync(token);
        public Task InitializeAsync(EconomyWorld w,CancellationToken token=default)=>inner.InitializeAsync(w,token);
        public Task<EconomyTransition> ApplyAsync(Func<EconomyWorld,EconomyTransition> mutation,CancellationToken token=default)=>inner.ApplyAsync(w=>
        {
            var result=mutation(w);
            if(fail&&w.CargoAirframes.Any(m=>m.Pending is {Verified:true})&&result.World.CargoAirframes.Any(m=>m.Pending is null))
            {fail=false;throw new IOException("Injected atomic economy replacement failure after retained payload readback");}
            return result;
        },token);
    }
    [Fact] public async Task VerifiedPayloadSurvivesFailedEconomicCommitWithoutDuplicateLoadOnRestart()
    {
        await Create();var s=NewService(store:new FailCargoCommitOnce(Store));
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());
        Assert.Equal(43,sim.Weights[5]);var pending=(await Store.LoadAsync())!;
        Assert.True(pending.CargoAirframes.Single().Pending!.Verified);Assert.Equal(0,pending.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
        s=NewService();await s.ApplyAsync();Assert.Equal(1,sim.Writes);Assert.Equal(43,sim.Weights[5]);
        Assert.Equal(10,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
    }
    [Fact] public async Task ManualPayloadChangeAndUnrelatedPayloadConflictNeverGetOverwritten()
    {
        var s=await Create(); await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        sim.Weights[5]=39; await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());
        Assert.Equal(39,sim.Weights[5]); Assert.Equal(0,sim.Writes); Assert.NotNull((await Store.LoadAsync())!.CargoAirframes.Single().Pending);
        sim.Weights[5]=33; sim.Weights[0]=99;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>NewService().ApplyAsync()); Assert.Equal(99,sim.Weights[0]); Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task RealStationLimitAndRejectedOrClampedReadbackDoNotCommit()
    {
        var s=await Create();
        sim.StationMaximum=85;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new(1,10)]));
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new(3,10)]);
        sim.RevertReadback=true;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());
        Assert.Equal(0,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
    }
    [Fact] public async Task WrongSelectedAirframeAndChangedStationLayoutAreBlocked()
    {
        var s=await Create(); await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        var other=NewService(Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>other.PrepareAsync(new Dictionary<string,decimal>{{"job-community",25}},[new CargoStationAllocation(6,25)]));
        sim.Sample=sim.Sample with {AircraftTitle="Another aircraft"};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-community",25}},[new CargoStationAllocation(6,35)]));
        Assert.Equal(1,sim.Writes);
    }
    [Fact] public async Task OperationalOverweightAndCgWarningsDoNotRefuseRealPayloadWrites()
    {
        var s=await Create(); sim.MaximumGross=1050; sim.MaximumPayload=1; sim.CurrentCg=90;
        await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        Assert.Equal(43,sim.Weights[5]); Assert.Equal(1,sim.Writes);
        Assert.NotEmpty(AircraftLoadPlan.EvaluateWarnings(s.Live!.Weights,s.Live.Weights.CurrentGrossWeightKilograms,sim.CurrentCg));
    }
    [Fact] public async Task StationEchoWithoutPhysicalGrossChangeCannotPassByRetryingIdenticalTargets()
    {
        var s=await Create();sim.SuppressGrossChange=true;
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());Assert.Equal(43,sim.Weights[5]);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>NewService().ApplyAsync());
        Assert.Equal(1,sim.Writes);Assert.Equal(0,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
        sim.SuppressGrossChange=false;await NewService().ApplyAsync();Assert.Equal(1,sim.Writes);
        Assert.Equal(10,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
    }
    [Fact] public async Task CargoOwnershipBlocksPassengerBoardingAndExistingPassengerOwnershipBlocksCargo()
    {
        var s=await Create(); await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        var t=PassengerTransportKernel.WithWeights(PassengerTransportKernel.Plan("cargo-conflict",1,true),[70]);
        await Store.ApplyAsync(w=>new((w with {Revision=w.Revision+1,PassengerTransports=w.PassengerTransports.Append(t).ToArray()}).EnsureValid(),true));
        var engine=new PassengerPayloadCoordinator(Store,sim,sim,()=>"",sim.WaitForRetentionAsync);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>engine.ApplyAsync(t.Id,"fixture",airframe,false,_=>{}));
        Assert.Equal(0,sim.Writes);
        await s.CancelUnappliedPlanAsync();
        await engine.ApplyAsync(t.Id,"fixture",airframe,false,_=>{});
        Assert.Equal(70,sim.Weights[2]);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]));
        Assert.Equal(1,sim.Writes); Assert.Equal(70,sim.Weights[2]);
    }
    [Fact] public async Task UnappliedPreviewCanBeDiscardedButPartiallyAppliedIntentCannot()
    {
        var s=await Create(); await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        await s.CancelUnappliedPlanAsync(); Assert.Null(s.Manifest!.Pending); Assert.Equal(0,sim.Writes);
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        sim.FailAfterStation=1; await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.CancelUnappliedPlanAsync());
        await s.ApplyAsync(); Assert.Equal(43,sim.Weights[5]);
    }
    [Fact] public async Task ChangedStationNamesAndLegacyCommandsCannotAlterManagedCargo()
    {
        var s=await Create(); await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        sim.StationPrefix="Changed layout ";
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-community",25}},[new CargoStationAllocation(6,35)]));
        var w=(await Store.LoadAsync())!;
        Assert.Throws<InvalidOperationException>(()=>EconomyKernel.AbandonIncompletePrototypeShipment(w,"job-mine",sim.Sample.ObservedUtc));
        Assert.Throws<InvalidOperationException>(()=>EconomyKernel.MarkShipmentLoaded(w,"job-mine"));
        Assert.Equal(43,sim.Weights[5]);
    }
    [Fact] public async Task RestartAndDisconnectedGapsDoNotCreateWagesAndNewJobsDoNotInheritEarlierEvidence()
    {
        var s=await Create(true); await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35)); await Depart(s,A);
        await Observe(s,-23,15.1,false); await Observe(s,-23,15.15,false);
        await s.ObserveAsync(null); await Observe(s,-23,15.18,false,60); await Observe(s,-23,15.19,false);
        Assert.Equal(TimeSpan.FromSeconds(2).Ticks,s.Manifest!.Legs.Last().Flight!.VerifiedAirborneTicks);
        s=NewService(); await Observe(s,-23,15.2,false,3600); await Observe(s,-23,15.2,false);
        Assert.Equal(TimeSpan.FromSeconds(3).Ticks,s.Manifest!.Legs.Last().Flight!.VerifiedAirborneTicks);
        for(var i=0;i<=10;i++)await Observe(s,A.Latitude,A.Longitude);
        Assert.Empty((await Store.LoadAsync())!.FinancialLedger);
        await Handle(s,new(){{"job-mine",0}},new CargoStationAllocation(6,25));
        Assert.Single((await Store.LoadAsync())!.FinancialLedger);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-lodge",-1}},[new CargoStationAllocation(6,35)]));
        Assert.DoesNotContain(s.Manifest!.Legs.Last().Carried,c=>c.JobId=="job-lodge");
        Assert.Equal(.33m,(await Store.LoadAsync())!.Players.Single().CachedBalance);
    }
    [Fact] public async Task AcceptingAnotherJobInFlightDoesNotChangeTheArmedCargoOrGrantEarlierProof()
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));await Depart(s,A);
        await Observe(s,-23,15.1,false);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        await Observe(s,A.Latitude,A.Longitude,false);for(var i=0;i<=10;i++)await Observe(s,A.Latitude,A.Longitude);
        var w=(await Store.LoadAsync())!;Assert.Equal(EconomyJobState.Accepted,w.Jobs.Single(x=>x.Id=="job-lodge").State);
        Assert.Equal("job-mine",Assert.Single(s.Manifest!.Legs.Last().Carried).JobId);
        Assert.Null(w.Shipments.Single(x=>x.JobId=="job-lodge").DeliveryEvidenceId);
        await Handle(s,new(){{"job-mine",0}});
        await Handle(s,new(){{"job-lodge",7}},new CargoStationAllocation(6,7));
        // A later ground observation at B is not proof of a post-loading flight leg.
        sim.Sample=sim.Sample with{ObservedUtc=sim.Sample.ObservedUtc.AddSeconds(1),Latitude=B.Latitude,Longitude=B.Longitude};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-lodge",0}},[]));
        Assert.Equal(7,(await Store.LoadAsync())!.Shipments.Single(x=>x.JobId=="job-lodge").LoadedQuantity);
    }
    [Fact] public async Task PayloadAuthorityMustBeReauthorizedAfterExpiryAndSeatedGuardIsRequired()
    {
        var s=await Create(); var allowSeated=false;
        s=NewService(authorize:(_,outside)=>{if(!outside&&!allowSeated)throw new InvalidOperationException("Seated guard");});
        await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new CargoStationAllocation(6,10)]);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync()); Assert.Equal(0,sim.Writes);
        allowSeated=true; sim.Sample=sim.Sample with{ObservedUtc=sim.Sample.ObservedUtc.AddMinutes(6)};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync()); Assert.Equal(0,sim.Writes);
        await s.RenewAuthorizationAsync(); await s.ApplyAsync(); Assert.Equal(43,sim.Weights[5]);
    }
    [Fact] public async Task SchemaTwelvePreservesJobsBalancesAndLegacyCargoWithoutInferringOwnership()
    {
        await Create(); var w=(await Store.LoadAsync())!;
        await Store.ApplyAsync(w=>EconomyKernel.MarkShipmentLoaded(w,"job-mine"));
        var before=(await Store.LoadAsync())!;
        var json=JsonNode.Parse(File.ReadAllText(Store.StoragePath))!; json["SchemaVersion"]=12; json["World"]!.AsObject().Remove("CargoAirframes");
        File.WriteAllText(Store.StoragePath,json.ToJsonString());
        var after=(await Store.LoadAsync())!; Assert.Empty(after.CargoAirframes); Assert.Equal(before.Shipments,after.Shipments); Assert.Equal(before.Players,after.Players);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>NewService().PrepareAsync(new Dictionary<string,decimal>{{"job-community",25}},[new CargoStationAllocation(6,25)]));
        Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task GuidedLoadingAndDeliveryRetainThroughCargoWithoutManualStationArithmetic()
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");
        await vm.RefreshAsync();vm.LoadAvailableCommand.Execute(null);vm.SelectedStation=vm.Stations.Single(s=>s.Index==6);
        await vm.HandleCargoAsync();Assert.Contains("Apply cargo",vm.PrimaryActionText);Assert.False(vm.CanEditCargo);Assert.Equal(0,sim.Writes);
        await vm.HandleCargoAsync();Assert.Equal(68,sim.Weights[5]);Assert.Equal(35,s.Manifest!.Cargo.Sum(c=>c.Kilograms));
        Assert.True(vm.CanEditCargo);Assert.False(vm.PrimaryCommand.CanExecute(null));
        await Fly(s,Origin,A);await vm.RefreshAsync();vm.DeliverHereCommand.Execute(null);
        Assert.Equal(0,vm.Consignments.Single(c=>c.JobId=="job-mine").DesiredAboard);
        Assert.Equal(25,vm.Consignments.Single(c=>c.JobId=="job-community").DesiredAboard);
        await vm.HandleCargoAsync();await vm.HandleCargoAsync();Assert.Equal(58,sim.Weights[5]);Assert.Equal(25,Assert.Single(s.Manifest.Cargo).Kilograms);
    }
    [Fact] public async Task GuidedPickupRequiresExplicitCompartmentAndKeepsErrorVisibleDuringTracking()
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");
        await vm.RefreshAsync();vm.LoadAvailableCommand.Execute(null);await vm.HandleCargoAsync();
        Assert.Contains("Choose a cargo compartment",vm.Status);Assert.Null(s.Manifest);Assert.Equal(0,sim.Writes);
        await vm.ObserveAsync(sim.Sample);Assert.Contains("Choose a cargo compartment",vm.Status);
        Assert.Contains("InvalidOperationException",vm.TechnicalDetails);
    }
    [Theory][InlineData(false)][InlineData(true)] public async Task OutsideIdentityFailureIdentifiesStageAndCannotCommitCargoOrPayment(bool tracking)
    {
        await Create();var s=NewService(authorize:(_,_)=>{if(tracking)throw new InvalidDataException("MSFS aircraft identity is incomplete (ATC MODEL missing).");});
        if(!tracking)sim.Sample=sim.Sample with{AircraftType=""};
        var before=File.ReadAllText(Store.StoragePath);
        var error=await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10}},[new(6,10)]));
        Assert.Contains(tracking?"walking-avatar access and live tracking identity":"reading aircraft identity and payload from MSFS",error.Message);Assert.Contains("did not write payload",error.Message);
        Assert.Equal(before,File.ReadAllText(Store.StoragePath));Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task GuidedPartialWriteRetainsPlanAndRetryDoesNotDoubleApply()
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");
        await vm.RefreshAsync();vm.LoadAvailableCommand.Execute(null);vm.SelectedStation=vm.Stations.Single(s=>s.Index==6);await vm.HandleCargoAsync();
        sim.FailAfterStation=1;await vm.HandleCargoAsync();Assert.Contains("partial payload",vm.Status);Assert.False(vm.CanEditCargo);Assert.NotNull(s.Manifest!.Pending);
        await vm.HandleCargoAsync();Assert.Equal(68,sim.Weights[5]);Assert.Equal(1,sim.Writes);Assert.Equal(35,s.Manifest.Cargo.Sum(c=>c.Kilograms));
    }
    [Fact] public async Task ReopenedPendingPlanDisplaysSavedQuantitiesWithoutClaimingThemAboard()
    {
        var s=await Create();await s.PrepareAsync(new Dictionary<string,decimal>{{"job-mine",10},{"job-community",25}},[new(6,35)]);
        var resumed=NewService();var vm=new CargoJourneyViewModel(resumed,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");
        await vm.RefreshAsync();Assert.Equal(35,vm.RequestedKilograms);Assert.Equal(0,vm.Consignments.Sum(c=>c.Aboard));
        Assert.Equal(35,vm.Stations.Single(s=>s.Index==6).DesiredCargo);Assert.False(vm.CanEditCargo);Assert.Equal(0,sim.Writes);
        await vm.HandleCargoAsync();Assert.Equal(68,sim.Weights[5]);Assert.Null(resumed.Manifest!.Pending);
    }
    [Fact] public async Task GuidedDepartureExplainsStationaryWaitAndStillRequiresExplicitStart()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        Assert.Contains("Cargo confirmed aboard",vm.NextStep);vm.SelectedStop=vm.Stops.Single(p=>p.Endpoint==A);
        await vm.PrepareDepartureAsync();Assert.Contains("Remain stopped",vm.NextStep);Assert.False(vm.CanEditCargo);
        Assert.Null(s.Manifest!.Legs.Last().Flight);
        for(var i=0;i<=10;i++){sim.Sample=sim.Sample with{ObservedUtc=sim.Sample.ObservedUtc.AddSeconds(1)};await vm.ObserveAsync(sim.Sample);}
        Assert.Null(s.Manifest.Legs.Last().Flight);await vm.PrepareDepartureAsync();Assert.NotNull(s.Manifest.Legs.Last().Flight);
        Assert.Contains("Flight recording active",vm.NextStep);Assert.False(vm.DepartureCommand.CanExecute(null));
    }
    [Fact] public async Task PickupShortcutPreservesSelectedIntermediateDeliveryInTheSamePlan()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));await Fly(s,Origin,A);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.DeliverHereCommand.Execute(null);vm.LoadAvailableCommand.Execute(null);
        Assert.Equal(0,vm.Consignments.Single(c=>c.JobId=="job-mine").DesiredAboard);
        Assert.Equal(25,vm.Consignments.Single(c=>c.JobId=="job-community").DesiredAboard);
        Assert.Equal(7,vm.Consignments.Single(c=>c.JobId=="job-lodge").DesiredAboard);
        await vm.HandleCargoAsync();await vm.HandleCargoAsync();Assert.Equal(65,sim.Weights[5]);
        Assert.Equal(32,s.Manifest!.Cargo.Sum(c=>c.Kilograms));Assert.Equal(EconomyJobState.Completed,s.World!.Jobs.Single(j=>j.Id=="job-mine").State);
    }
    [Fact] public async Task ClickCargoThenStationPlansSeparateDestinationsAndRetainsBaseline()
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        var mine=vm.Consignments.Single(c=>c.JobId=="job-mine");vm.BeginPickup(mine);Assert.True(vm.IsChoosingStation);Assert.Equal("10",vm.PickupQuantityText);
        vm.AddPickup(vm.Stations.Single(x=>x.Index==5));Assert.False(vm.IsChoosingStation);
        vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-community"));vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        Assert.Equal(2,vm.Pickups.Count);Assert.Equal(35,vm.RequestedKilograms);Assert.Equal(0,sim.Writes);
        await vm.HandleCargoAsync();Assert.NotNull(s.Manifest!.Pending);Assert.Equal(33,sim.Weights[5]);
        // Pending intent is immutable even through direct calls, not just disabled controls.
        vm.RemovePickup(vm.Pickups[0]);vm.BeginPickup(mine);Assert.Equal(2,vm.Pickups.Count);Assert.False(vm.IsChoosingStation);
        await vm.HandleCargoAsync();Assert.Equal(10,sim.Weights[4]);Assert.Equal(58,sim.Weights[5]);Assert.Empty(vm.Pickups);
        await Fly(s,Origin,A);await vm.RefreshAsync();vm.DeliverConsignment(vm.Consignments.Single(c=>c.JobId=="job-mine"));
        await vm.HandleCargoAsync();await vm.HandleCargoAsync();Assert.Equal(25,Assert.Single(s.Manifest.Cargo).Kilograms);
        Assert.Equal(58,sim.Weights.Sum()-110); // 80 + 30 unrelated occupants, 33 baseline, 25 through-cargo.
    }
    [Fact] public async Task PartialPickupCanSplitAcrossStationsAndBeRemovedWithoutChangingOtherJobs()
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        var mine=vm.Consignments.Single(c=>c.JobId=="job-mine");vm.BeginPickup(mine);vm.PickupQuantityText="4";vm.AddPickup(vm.Stations.Single(x=>x.Index==5));
        vm.BeginPickup(mine);Assert.Equal("6",vm.PickupQuantityText);vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-community"));vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        vm.RemovePickup(vm.Pickups.Single(p=>p.JobId=="job-mine"&&p.StationIndex==5));
        Assert.Equal(31,vm.RequestedKilograms);Assert.Equal(31,vm.Stations.Single(x=>x.Index==6).DesiredCargo);Assert.Equal(0,sim.Writes);
        await vm.HandleCargoAsync();await vm.HandleCargoAsync();Assert.Equal(64,sim.Weights[5]);Assert.Equal(6,s.Manifest!.Cargo.Single(c=>c.JobId=="job-mine").Kilograms);
    }
    [Theory][InlineData("invalid")][InlineData("0")][InlineData("-1")][InlineData("11")]
    public async Task InvalidPickupAmountCannotReusePreviousValidQuantity(string quantity)
    {
        var s=await Create();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-mine"));vm.PickupQuantityText=quantity;vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        Assert.True(vm.IsChoosingStation);Assert.Empty(vm.Pickups);Assert.Equal(0,vm.RequestedKilograms);Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task StationPickerEnforcesOnlyActualStationLimitAndRejectsStaleOrReadOnlyStations()
    {
        var s=await Create();sim.Weights[0]=0;sim.Weights[1]=0;sim.StationMaximum=40;sim.MaximumGross=1;sim.MaximumPayload=1;sim.CurrentCg=90;
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-mine"));vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        Assert.Contains("station limit",vm.Status);Assert.Empty(vm.Pickups); // 33 unrelated + 10 > 40.
        vm.AddPickup(new(){Index=6,Name="stale",Writable=true});Assert.Contains("not writable",vm.Status);
        var readOnly=new CargoStationRow{Index=7,Name="Read only",Writable=false};vm.Stations.Add(readOnly);vm.AddPickup(readOnly);Assert.Empty(vm.Pickups);vm.Stations.Remove(readOnly);
        vm.AddPickup(vm.Stations.Single(x=>x.Index==5));await vm.HandleCargoAsync();await vm.HandleCargoAsync();
        Assert.Equal(10,sim.Weights[4]);Assert.Equal(33,sim.Weights[5]);Assert.NotEmpty(s.Manifest!.Cargo);
    }
    [Fact] public async Task IntermediateDeliveryCannotConsumeExplicitNewPickupStationTarget()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));await Fly(s,Origin,A);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.DeliverConsignment(vm.Consignments.Single(c=>c.JobId=="job-mine"));vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-lodge"));
        vm.AddPickup(vm.Stations.Single(x=>x.Index==5));await vm.HandleCargoAsync();await vm.HandleCargoAsync();
        Assert.Equal(7,sim.Weights[4]);Assert.Equal(58,sim.Weights[5]);Assert.Equal(32,s.Manifest!.Cargo.Sum(c=>c.Kilograms));
    }
    [Fact] public async Task DeliveryFreesStationCapacityForPickupBeforeConfirmation()
    {
        sim.Weights[0]=0;sim.Weights[1]=0;sim.StationMaximum=70;
        var s=await Create();await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));await Fly(s,Origin,A);
        await Store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,"job-lodge",sim.Sample.ObservedUtc));
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.DeliverConsignment(vm.Consignments.Single(c=>c.JobId=="job-mine"));Assert.Equal(25,vm.Stations.Single(x=>x.Index==6).DesiredCargo);
        vm.BeginPickup(vm.Consignments.Single(c=>c.JobId=="job-lodge"));vm.AddPickup(vm.Stations.Single(x=>x.Index==6));
        Assert.Single(vm.Pickups);Assert.Equal(68,sim.Weights[5]);
        await vm.HandleCargoAsync();await vm.HandleCargoAsync();Assert.Equal(65,sim.Weights[5]);Assert.Equal(32,s.Manifest!.Cargo.Sum(c=>c.Kilograms));
    }
    [Fact] public async Task CardsSelectExactlyOneCargoWithoutPlanningOrWriting()
    {
        var service=await Create();var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        Assert.All(vm.Consignments,c=>Assert.Equal("Normal",c.VisualState));Assert.All(vm.Stations,c=>Assert.Equal("Normal",c.VisualState));
        var first=vm.Consignments[0];var second=vm.Consignments[1];var notifications=0;
        first.PropertyChanged+=(_,_)=>notifications++;
        vm.SelectCargo(first);Assert.Equal("Selected",first.VisualState);Assert.Equal("Normal",second.VisualState);
        vm.SelectCargo(second);Assert.Equal("Normal",first.VisualState);Assert.Equal("Selected",second.VisualState);
        Assert.True(notifications>0);Assert.All(vm.Stations,c=>Assert.False(c.HasProposedAssignment));
        vm.ClosePickup();Assert.All(vm.Consignments,c=>Assert.Equal("Normal",c.VisualState));Assert.Empty(vm.Pickups);Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task SharedStationCardsPairAndExplainAllConsignmentsWithoutTouchingBaseline()
    {
        var service=await Create();var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        var station=vm.Stations.Single(s=>s.Index==6);
        foreach(var cargo in vm.Consignments){vm.SelectCargo(cargo);vm.ChooseStation(station);}
        Assert.Equal("Paired",station.VisualState);Assert.Equal(68,station.PlannedTotal);Assert.Equal(33,station.Actual);
        Assert.All(vm.Consignments,c=>{Assert.Equal("Paired",c.VisualState);Assert.Contains(station.Name,c.AssignmentText);});
        vm.ChooseStation(station);Assert.Contains("Medical supplies",vm.StationAssignments);Assert.Contains("Food supplies",vm.StationAssignments);
        Assert.Contains("LOCAL PROPOSED PLAN",vm.ManifestText);Assert.Contains("NOT SAVED OR CONFIRMED ABOARD",vm.ManifestText);
        Assert.Null(service.Manifest);Assert.Equal(0,sim.Writes);Assert.False(vm.CanChooseAircraft);
        vm.ChangePickup(vm.Pickups[0]);Assert.False(vm.PrimaryCommand.CanExecute(null));vm.ClosePickup();Assert.True(vm.PrimaryCommand.CanExecute(null));
        await vm.HandleCargoAsync();Assert.NotNull(service.Manifest!.Pending);Assert.Equal(0,sim.Writes);
        await vm.HandleCargoAsync();Assert.Equal(68,sim.Weights[5]);Assert.Empty(vm.Pickups);
        Assert.All(vm.Consignments,c=>Assert.Equal("Confirmed aboard",c.StateText));Assert.All(vm.Stations,c=>Assert.False(c.HasProposedAssignment));
        Assert.DoesNotContain("LOCAL PROPOSED PLAN",vm.ManifestText);Assert.Contains("TOTAL COMMITTED CARGO: 35",vm.ManifestText);
    }
    [Fact] public async Task ChangeAndRemovePairPreserveOtherJobsAndPartialQuantities()
    {
        var service=await Create();var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        var first=vm.Consignments.Single(c=>c.JobId=="job-mine");var last=vm.Stations.Single(s=>s.Index==6);var other=vm.Stations.Single(s=>s.Index==5);
        vm.SelectCargo(first);vm.PickupQuantityText="4";vm.ChooseStation(last);
        vm.SelectCargo(vm.Consignments.Single(c=>c.JobId=="job-community"));vm.ChooseStation(last);
        vm.ChangePickup(vm.Pickups.Single(p=>p.JobId==first.JobId));vm.ChooseStation(other);
        Assert.Equal(4,other.DesiredCargo);Assert.Equal(25,last.DesiredCargo);Assert.Equal(29,vm.RequestedKilograms);
        vm.RemovePickup(vm.Pickups.Single(p=>p.JobId==first.JobId));Assert.Equal(0,other.DesiredCargo);Assert.False(first.HasProposedAssignment);
        Assert.Equal("Paired",last.VisualState);Assert.Equal(25,vm.RequestedKilograms);Assert.Equal(0,sim.Writes);
    }
    [Fact] public async Task InvalidChangedPairKeepsOriginalPlanAndPendingPlanCannotBeEdited()
    {
        var service=await Create();var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.SelectCargo(vm.Consignments.Single(c=>c.JobId=="job-mine"));vm.ChooseStation(vm.Stations.Single(s=>s.Index==6));
        var pair=Assert.Single(vm.Pickups);vm.ChangePickup(pair);vm.PickupQuantityText="invalid";vm.ChooseStation(vm.Stations.Single(s=>s.Index==5));
        Assert.Equal(pair,Assert.Single(vm.Pickups));Assert.Equal(10,vm.RequestedKilograms);Assert.True(vm.IsChoosingStation);
        vm.ClosePickup();await vm.HandleCargoAsync();Assert.False(vm.CanEditCargo);vm.ChangePickup(pair);vm.RemovePickup(pair);
        vm.SelectCargo(vm.Consignments[0]);vm.ChooseStation(vm.Stations[0]);Assert.Equal(pair,Assert.Single(vm.Pickups));Assert.Equal(0,sim.Writes);
        var reopened=new CargoJourneyViewModel(NewService(),()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await reopened.RefreshAsync();
        Assert.False(reopened.CanEditCargo);Assert.Empty(reopened.Pickups);Assert.Contains("PROPOSED / PENDING",reopened.ManifestText);
        await reopened.HandleCargoAsync();Assert.Equal(43,sim.Weights[5]);Assert.Contains("TOTAL COMMITTED CARGO: 10",reopened.ManifestText);
    }
    [Fact] public async Task CardAssignmentsStillRequireOutsideAndCockpitAuthorization()
    {
        await Create();var outside=false;var seated=false;
        var service=NewService(authorize:(_,isOutside)=>{if(isOutside?!outside:!seated)throw new InvalidOperationException("Authorization required");});
        var vm=new CargoJourneyViewModel(service,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        vm.SelectCargo(vm.Consignments.Single(c=>c.JobId=="job-mine"));vm.ChooseStation(vm.Stations.Single(s=>s.Index==6));
        await vm.HandleCargoAsync();Assert.Contains("Authorization required",vm.Status);Assert.Null(service.Manifest);Assert.Equal(0,sim.Writes);
        outside=true;await vm.HandleCargoAsync();Assert.NotNull(service.Manifest!.Pending);await vm.HandleCargoAsync();Assert.Equal(0,sim.Writes);Assert.NotNull(service.Manifest.Pending);
        seated=true;await vm.HandleCargoAsync();Assert.Null(service.Manifest.Pending);Assert.Equal(43,sim.Weights[5]);
    }
    [Fact] public async Task OriginReturnThenCancellationReleasesStockAndPreservesOtherCargoAndMoney()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));
        var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        var cargo=vm.Consignments.Single(c=>c.JobId=="job-mine");Assert.True(cargo.CanReturnAtOrigin);
        vm.ReturnConsignment(cargo);Assert.Equal(25,vm.RequestedKilograms);await vm.HandleCargoAsync();await vm.HandleCargoAsync();
        Assert.Equal(58,sim.Weights[5]);Assert.Equal(EconomyJobState.Accepted,s.World!.Jobs.Single(j=>j.Id==cargo.JobId).State);
        vm.PreviewCancellation(vm.Consignments.Single(c=>c.JobId==cargo.JobId));Assert.True(vm.HasCancellationPreview);Assert.Contains("No financial penalty",vm.CancellationPreview);
        var money=s.World.FinancialLedger.ToArray();await vm.ConfirmCancellationAsync();
        Assert.False(vm.HasCancellationPreview);Assert.Equal(EconomyJobState.Cancelled,s.World.Jobs.Single(j=>j.Id==cargo.JobId).State);
        Assert.Equal(100,s.World.Inventories.Single(i=>i.LocationId==Origin.Id&&i.ResourceId=="medicine").AvailableQuantity);
        Assert.Equal(money,s.World.FinancialLedger);Assert.Equal(25,Assert.Single(s.Manifest!.Cargo).Kilograms);
        await s.PrepareCancellationAsync(cargo.JobId);Assert.Equal(100,s.World.Inventories.Single(i=>i.LocationId==Origin.Id&&i.ResourceId=="medicine").AvailableQuantity);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task CancellationUnloadsOnlySelectedConsignmentAtOriginOrRemoteWithoutPay(bool remote)
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));
        if(remote)await Fly(s,Origin,A);
        var before=s.World!;await s.PrepareCancellationAsync("job-community");
        Assert.Equal(35,s.Manifest!.Cargo.Sum(c=>c.Kilograms));Assert.Equal(EconomyJobState.Accepted,s.World!.Jobs.Single(j=>j.Id=="job-community").State);
        Assert.Contains("CANCEL JOB",CargoDispatchDocument.Render(s.World,s.Manifest,"TEST",s.Live));
        s=NewService();await s.RefreshAsync();await s.ApplyAsync();
        Assert.Equal(43,sim.Weights[5]);Assert.Equal(10,Assert.Single(s.Manifest!.Cargo).Kilograms);Assert.Equal(0,sim.FuelWrites);
        var cancelled=s.World!.Jobs.Single(j=>j.Id=="job-community");Assert.NotNull(cancelled.CargoCancellation);
        Assert.Equal(remote?EconomyJobState.Forfeited:EconomyJobState.Cancelled,cancelled.State);
        Assert.Equal(remote?25:0,cancelled.CargoCancellation.Abandoned);
        Assert.Equal(before.FinancialLedger,s.World.FinancialLedger);Assert.Equal(before.Players,s.World.Players);
        var revision=s.World.Revision;await s.PrepareCancellationAsync("job-community");Assert.Equal(revision,s.World.Revision);
    }
    [Fact] public async Task FailedCancellationWriteRetainsCustodyAndRetryDoesNotUnloadTwice()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        await s.PrepareCancellationAsync("job-mine");sim.FailAfterStation=1;
        await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());Assert.Equal(10,s.World!.Shipments.Single(x=>x.JobId=="job-mine").LoadedQuantity);
        Assert.Null(s.World.Jobs.Single(x=>x.Id=="job-mine").CargoCancellation);
        sim.FailAfterStation=-1;s=NewService();await s.RefreshAsync();await s.ApplyAsync();
        Assert.Equal(33,sim.Weights[5]);Assert.Empty(s.Manifest!.Cargo);Assert.False(CargoJourneyKernel.Occupied(s.World!));
        var writes=sim.Writes;await s.PrepareCancellationAsync("job-mine");Assert.Equal(writes,sim.Writes);
    }
    [Fact] public async Task CancellationOfInterruptedLegAbortsProofButKeepsThroughCargoForANewLeg()
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));
        await Depart(s,A);await Observe(s,Origin.Latitude,Origin.Longitude+.02,false);await s.ObserveAsync(null);
        sim.Sample=sim.Sample with {IsOnGround=true,GroundSpeedKnots=0};await s.PrepareCancellationAsync("job-mine");await s.ApplyAsync();
        Assert.NotNull(s.Manifest!.Legs.Single().AbortedUtc);Assert.Null(s.Manifest.Legs.Single().SettledUtc);Assert.Empty(s.World!.FinancialLedger);
        Assert.Equal(25,Assert.Single(s.Manifest.Cargo).Kilograms);await s.PlanLegAsync(B);Assert.Single(s.Manifest.Legs.Where(CargoJourneyKernel.IsActive));
    }
    [Fact] public async Task CancellationRefusesChangedPayloadAircraftAirborneAndUnknownLocation()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        sim.Weights[5]=44;await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCancellationAsync("job-mine"));sim.Weights[5]=43;
        var wrong=NewService(Guid.NewGuid());await Assert.ThrowsAsync<InvalidOperationException>(()=>wrong.PrepareCancellationAsync("job-mine"));
        sim.Sample=sim.Sample with {IsOnGround=false};await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCancellationAsync("job-mine"));
        sim.Sample=sim.Sample with {IsOnGround=true,Latitude=0,Longitude=0};await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCancellationAsync("job-mine"));
        Assert.Null((await Store.LoadAsync())!.Jobs.Single(j=>j.Id=="job-mine").CargoCancellation);
    }
    [Fact] public async Task PartiallyLoadedRemoteCancellationReturnsOnlyUnloadedReservationToOrigin()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",4}},new CargoStationAllocation(6,4));
        await Fly(s,Origin,A);await s.PrepareCancellationAsync("job-mine");await s.ApplyAsync();
        var job=s.World!.Jobs.Single(j=>j.Id=="job-mine");Assert.Equal(6,job.CargoCancellation!.ReturnedToOrigin);Assert.Equal(4,job.CargoCancellation.Abandoned);
        Assert.Equal(96,s.World.Inventories.Single(i=>i.LocationId==Origin.Id&&i.ResourceId=="medicine").AvailableQuantity);
        Assert.DoesNotContain(s.World.InventoryLedger,i=>i.JobId==job.Id&&i.Kind==InventoryTransactionKind.DeliveryReceived);
        Assert.Empty(s.World.FinancialLedger);Assert.Equal(33,sim.Weights[5]);
    }
    [Fact] public async Task NeverLoadedCancellationAwayFromOriginRestoresReservationWithoutPayloadWrite()
    {
        var s=await Create();sim.Sample=sim.Sample with{Latitude=A.Latitude,Longitude=A.Longitude};
        await s.PrepareCancellationAsync("job-mine");Assert.Equal(0,sim.Writes);
        Assert.Equal(10,s.World!.Jobs.Single(j=>j.Id=="job-mine").CargoCancellation!.ReturnedToOrigin);
        Assert.Equal(100,s.World.Inventories.Single(i=>i.LocationId==Origin.Id&&i.ResourceId=="medicine").AvailableQuantity);
    }
    [Fact] public async Task Version16SaveLoadsUnchangedAndCancellationMigratesWithoutLosingOtherJob()
    {
        await Create();var original=(await Store.LoadAsync())!;var json=JsonNode.Parse(File.ReadAllText(Store.StoragePath))!;json["SchemaVersion"]=16;
        foreach(var job in json["World"]!["Jobs"]!.AsArray())job!.AsObject().Remove("CargoCancellation");
        File.WriteAllText(Store.StoragePath,json.ToJsonString());
        var before=(await Store.LoadAsync())!;Assert.Equal(original.Jobs,before.Jobs);Assert.Equal(original.Shipments,before.Shipments);Assert.Equal(original.FinancialLedger,before.FinancialLedger);Assert.Equal(original.Inventories,before.Inventories);
        var s=NewService();await s.PrepareCancellationAsync("job-mine");
        Assert.Equal(before.Jobs.Single(j=>j.Id=="job-community"),s.World!.Jobs.Single(j=>j.Id=="job-community"));
        Assert.Equal(LocalEconomyStateStore.CurrentSchemaVersion,JsonNode.Parse(File.ReadAllText(Store.StoragePath))!["SchemaVersion"]!.GetValue<int>());
        Assert.NotNull((await Store.LoadAsync())!.Jobs.Single(j=>j.Id=="job-mine").CargoCancellation);
    }
    [Fact] public async Task CancellationAuditRejectsInventedReturnOrMissingPhysicalReceipt()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));
        await s.PrepareCancellationAsync("job-mine");await s.ApplyAsync();var w=s.World!;var job=w.Jobs.Single(j=>j.Id=="job-mine");
        Assert.Throws<InvalidDataException>(()=>(w with {Jobs=w.Jobs.Select(j=>j.Id==job.Id?j with {CargoCancellation=j.CargoCancellation! with {ReturnedToOrigin=11}}:j).ToArray()}).EnsureValid());
        Assert.Throws<InvalidDataException>(()=>(w with {CargoAirframes=w.CargoAirframes.Select(m=>m with {History=[]}).ToArray()}).EnsureValid());
    }
    [Fact] public async Task CancellationAfterPartialDeliveryPreservesDeliveredInventoryAndAwardsNoCompletionPay()
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));await Fly(s,Origin,A);
        await Handle(s,new(){{"job-mine",6}},new CargoStationAllocation(6,6));
        var delivered=s.World!.Inventories.Single(i=>i.LocationId==A.Id&&i.ResourceId=="medicine").AvailableQuantity;
        await s.PrepareCancellationAsync("job-mine");await s.ApplyAsync();
        Assert.Equal(4,delivered);Assert.Equal(delivered,s.World!.Inventories.Single(i=>i.LocationId==A.Id&&i.ResourceId=="medicine").AvailableQuantity);
        Assert.Equal(4,s.World.Shipments.Single(x=>x.JobId=="job-mine").DeliveredQuantity);Assert.Empty(s.World.FinancialLedger);
        Assert.Equal(6,s.World.Jobs.Single(j=>j.Id=="job-mine").CargoCancellation!.Abandoned);
    }
    [Fact] public async Task SavedCargoRecoveryPreservesJobsStockMoneyFuelAndUnrelatedPayload()
    {
        var s=await Create(true);await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(6,35));
        await Depart(s,A);var original=s.World!;sim.Weights[5]=33;sim.Weights[0]=91;
        s=NewService();var vm=new CargoJourneyViewModel(s,()=>Task.CompletedTask,_=>Places,()=>"SYNTHETIC");await vm.RefreshAsync();
        Assert.True(vm.HasCargoMismatch);Assert.Equal("Confirm cargo recovery (outside)",vm.PrimaryActionText);
        Assert.Contains("33 → 68 kg",vm.CargoRecoveryPreview);Assert.False(vm.CanEditCargo);
        await vm.HandleCargoAsync();Assert.True(s.Manifest!.Pending!.RestoreCommittedCargo);Assert.Empty(s.Manifest.Pending.Changes);
        Assert.NotNull(s.Manifest.Legs.Single().AbortedUtc);Assert.Equal(33,sim.Weights[5]);
        Assert.Contains("RESTORE SAVED CARGO",vm.ManifestText);
        s=NewService();await s.RefreshAsync();await s.ApplyAsync();
        Assert.Equal(new decimal[]{91,30,0,0,0,68},sim.Weights);Assert.Equal(0,sim.FuelWrites);
        Assert.Equal(original.Shipments,s.World!.Shipments);Assert.Equal(original.Jobs,s.World.Jobs);
        Assert.Equal(original.Inventories,s.World.Inventories);Assert.Equal(original.InventoryLedger,s.World.InventoryLedger);
        Assert.Equal(original.FinancialLedger,s.World.FinancialLedger);Assert.Equal(original.Players,s.World.Players);
        Assert.True(s.Manifest!.History.Last().RestoredCommittedCargo);Assert.Null(s.Manifest.Pending);
        var writes=sim.Writes;await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCargoRestorationAsync());Assert.Equal(writes,sim.Writes);
        await s.PlanLegAsync(B);Assert.Single(s.Manifest.Legs.Where(CargoJourneyKernel.IsActive));
    }
    [Fact] public async Task RecoveryPartialWriteAndRestartReuseIntentWithoutDuplicateMass()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10},{"job-community",25}},new CargoStationAllocation(5,10),new CargoStationAllocation(6,25));
        sim.Weights[4]=0;sim.Weights[5]=33;await s.PrepareCargoRestorationAsync();sim.FailAfterStation=1;
        await Assert.ThrowsAsync<IOException>(()=>s.ApplyAsync());Assert.NotNull(s.Manifest!.Pending);Assert.Equal(35,s.Manifest.Cargo.Sum(c=>c.Kilograms));
        s=NewService();await s.RefreshAsync();await s.ApplyAsync();Assert.Equal(10,sim.Weights[4]);Assert.Equal(58,sim.Weights[5]);
        Assert.Single(s.Manifest!.History.Where(h=>h.RestoredCommittedCargo));Assert.Empty(s.World!.FinancialLedger);
    }
    [Theory][InlineData("manual")][InlineData("baseline")][InlineData("layout")][InlineData("identity")][InlineData("airborne")][InlineData("location")][InlineData("limit")][InlineData("airframe")]
    public async Task RecoveryRefusesAmbiguousOrTechnicallyIncompatibleState(string conflict)
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));sim.Weights[5]=33;
        switch(conflict)
        {
            case "manual":sim.Weights[5]=34;break;
            case "baseline":sim.Weights[5]=0;break;
            case "layout":sim.StationPrefix="Changed ";break;
            case "identity":sim.Sample=sim.Sample with{AircraftTitle="Other"};break;
            case "airborne":sim.Sample=sim.Sample with{IsOnGround=false};break;
            case "location":sim.Sample=sim.Sample with{Latitude=A.Latitude,Longitude=A.Longitude};break;
            case "limit":sim.Weights[0]=0;sim.Weights[1]=0;sim.StationMaximum=40;break;
            case "airframe":s=NewService(Guid.NewGuid());break;
        }
        var writes=sim.Writes;await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCargoRestorationAsync());
        Assert.Equal(writes,sim.Writes);Assert.Null((await Store.LoadAsync())!.CargoAirframes.Single().Pending);
    }
    [Fact] public async Task RecoveryRequiresOutsideThenCockpitAndRejectsLaterManualChanges()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));sim.Weights[5]=33;
        var outside=false;var seated=false;s=NewService(authorize:(_,walk)=>{if(walk?!outside:!seated)throw new InvalidOperationException("Authorization required");});
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCargoRestorationAsync());outside=true;await s.PrepareCargoRestorationAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());seated=true;sim.Weights[5]=34;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());Assert.Equal(34,sim.Weights[5]);
        sim.Weights[5]=33;await s.ApplyAsync();Assert.Equal(43,sim.Weights[5]);Assert.Equal(0,sim.FuelWrites);
    }
    [Fact] public async Task RecoveryRequiresRetainedMassAndPreservesIntentAcrossFuelConflict()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));sim.Weights[5]=33;
        await s.PrepareCargoRestorationAsync();sim.DuringRetention=()=>sim.Weights[5]=33;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());Assert.False(s.Manifest!.Pending!.Verified);
        sim.DuringRetention=()=>sim.FuelGallons=9;await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());
        Assert.NotNull(s.Manifest.Pending);Assert.Equal(10,s.Manifest.Cargo.Sum(c=>c.Kilograms));
        sim.DuringRetention=null;await s.RenewAuthorizationAsync();await s.ApplyAsync();Assert.Equal(43,sim.Weights[5]);Assert.Equal(9,sim.FuelGallons);Assert.Equal(0,sim.FuelWrites);
    }
    [Fact] public async Task Version17ManifestLoadsWithoutInventingRecoveryOrChangingEconomy()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));var original=s.World!;
        var json=JsonNode.Parse(File.ReadAllText(Store.StoragePath))!;json["SchemaVersion"]=17;
        foreach(var m in json["World"]!["CargoAirframes"]!.AsArray())foreach(var h in m!["History"]!.AsArray())h!.AsObject().Remove("RestoredCommittedCargo");
        File.WriteAllText(Store.StoragePath,json.ToJsonString());var loaded=(await Store.LoadAsync())!;
        Assert.Equal(original.Shipments,loaded.Shipments);Assert.Equal(original.FinancialLedger,loaded.FinancialLedger);Assert.Equal(original.Inventories,loaded.Inventories);
        Assert.Null(loaded.CargoAirframes.Single().Pending);Assert.False(loaded.CargoAirframes.Single().History.Last().RestoredCommittedCargo);
        Assert.Equal(LocalEconomyStateStore.CurrentSchemaVersion,JsonNode.Parse(File.ReadAllText(Store.StoragePath))!["SchemaVersion"]!.GetValue<int>());
    }
    [Fact] public async Task RestorationCannotChangeOwnedTargetsOrBypassPassengerCustody()
    {
        var s=await Create();await Handle(s,new(){{"job-mine",10}},new CargoStationAllocation(6,10));sim.Weights[5]=33;
        await s.PrepareCargoRestorationAsync();var w=s.World!;var m=s.Manifest!;var p=m.Pending!;
        Assert.Throws<InvalidDataException>(()=>CargoJourneyKernel.Replace(w,m with{Pending=p with{Targets=p.Targets.Select(t=>t.StationIndex==6?t with{BaselineKilograms=32,TargetKilograms=42}:t).ToArray()}}));
        Assert.Throws<InvalidDataException>(()=>CargoJourneyKernel.Replace(w,m with{Pending=p with{Changes=[new("job-mine",10,0)]}}));
        var person=PassengerTransportKernel.WithWeights(PassengerTransportKernel.Plan("recovery-conflict",1,true),[70]);
        var snapshot=await sim.ReadAsync("");var intent=PassengerLoadPlanner.Board(person,sim.Resolve("fixture",snapshot),snapshot,airframe);
        person=person with{State=PassengerCarriageState.Boarding,Payload=intent};
        await Store.ApplyAsync(current=>new((current with{Revision=current.Revision+1,PassengerTransports=[person]}).EnsureValid(),true));
        var writes=sim.Writes;await Assert.ThrowsAsync<InvalidOperationException>(()=>s.ApplyAsync());Assert.Equal(writes,sim.Writes);
        await s.CancelUnappliedPlanAsync();await Assert.ThrowsAsync<InvalidOperationException>(()=>s.PrepareCargoRestorationAsync());
    }
    public void Dispose() { if(Directory.Exists(root)) Directory.Delete(root,true); }
}
