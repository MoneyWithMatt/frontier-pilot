using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

public abstract class CargoCardRow : INotifyPropertyChanged
{
    public bool IsSelected { get; internal set; }
    public bool HasProposedAssignment { get; internal set; }
    public string AssignmentText { get; internal set; } = "";
    public abstract string StateText { get; }
    public virtual string VisualState => IsSelected ? "Selected" : HasProposedAssignment ? "Paired" : "Normal";
    public void RefreshPresentation() => PropertyChanged?.Invoke(this, new(null));
    public event PropertyChangedEventHandler? PropertyChanged;
}
public sealed class CargoConsignmentRow : CargoCardRow
{
    public required string JobId { get; init; }
    public required string Description { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public string DestinationLabel => Destination;
    public string WeightLabel => $"{AvailableHere:0.###} kg available · {Aboard:0.###} kg aboard";
    public override string StateText => IsSelected ? "Selected — choose a station" : HasProposedAssignment ? "Proposed assignment — not aboard" : Aboard > 0 ? "Confirmed aboard" : "Available here";
    public string AccessibleDescription => $"{Description}. {WeightLabel}. To {DestinationLabel}. {StateText}. {AssignmentText}";
    public decimal AvailableHere { get; init; }
    public decimal Aboard { get; init; }
    public decimal Delivered { get; init; }
    public required string Status { get; init; }
    public bool CanPickup=>AvailableHere>Math.Max(0,DesiredAboard-Aboard);
    public bool CanDeliver=>Status=="DELIVER HERE"&&Aboard>0;
    public bool CanReturnAtOrigin {get;init;}
    public bool IsAtOrigin {get;init;}
    public bool CanCancelJob {get;init;}
    private decimal desiredAboard;
    public Action? Edited { get; init; }
    public decimal DesiredAboard { get=>desiredAboard; set {desiredAboard=value;Edited?.Invoke();} }
}
public sealed class CargoStationRow : CargoCardRow
{
    public int Index { get; init; }
    public required string Name { get; init; }
    public decimal Actual { get; init; }
    public decimal CargoAboard { get; init; }
    public decimal Unrelated { get; init; }
    public string Limit { get; init; } = "Not reported";
    public bool Writable { get; init; }
    public decimal DesiredCargo { get; set; }
    public decimal? Maximum { get; init; }
    public override string VisualState => HasProposedAssignment ? "Paired" : base.VisualState;
    public decimal PlannedTotal=>Unrelated+DesiredCargo;
    public override string StateText => HasProposedAssignment ? "Proposed assignments — not applied" : IsSelected ? "Station selected" : "Simulator station";
    public string DiagramStateText => HasProposedAssignment ? "Proposed" : IsSelected ? "Selected" : Writable ? "" : "Read only";
    public string AccessibleDescription=>$"{StationLabel}. {Detail}. {StateText}. {AssignmentText}";
    public string StationLabel=>$"{Index}: {Name}";
    public string Detail=>$"Actual {Actual:0.###} kg · planned total {PlannedTotal:0.###} kg · limit {Limit}";
    public override string ToString()=>$"{Index}: {Name}";
}
public sealed record CargoStop(PassengerEndpoint Endpoint)
{ public override string ToString() => Endpoint.Name; }
public sealed record CargoPickupPlan(string JobId, string Description, string Destination, int StationIndex, string StationName, decimal Kilograms)
{
    public string Summary=>$"{Description} · {Kilograms:0.###} kg → {StationIndex}: {StationName}";
}

public static class CargoDispatchDocument
{
    public static string Render(EconomyWorld? w, CargoAirframeManifest? m, string registration, AircraftLoadingSnapshot? live)
    {
        if (w is null || m is null) return "FRONTIER PILOT / DISPATCH\n\nNo committed aircraft cargo manifest.\nAccept jobs, read the aircraft, select consignments\nand prepare an explicit station loading preview.";
        var b = new StringBuilder();
        void Rule() => b.AppendLine("--------------------------------------------------------");
        b.AppendLine("FRONTIER PILOT        CARGO / PASSENGER MANIFEST"); Rule();
        b.AppendLine("DISPATCH: " + m.Id); b.AppendLine($"REVISION: {m.Revision} / ECONOMY {w.Revision}");
        var stamped = new DateTimeOffset?[] { m.History.LastOrDefault()?.Utc, m.Legs.LastOrDefault()?.CreatedUtc,
            m.Legs.LastOrDefault()?.Flight?.WageObservedUtc, m.Legs.LastOrDefault()?.SettledUtc, m.Pending?.CreatedUtc }.Max();
        b.AppendLine($"RECORDED UTC: {stamped:u}");
        b.AppendLine($"AIRCRAFT: {m.Aircraft.Title} / {m.Aircraft.Type}");
        b.AppendLine($"REG: {registration} / AIRFRAME: {m.AirframeId}");
        var operators = m.ManagedJobs.Select(id => w.Jobs.Single(j => j.Id == id).EmployerBusinessId).Distinct().Select(id => w.Businesses.Single(x => x.Id == id).Name);
        b.AppendLine("OPERATOR: " + string.Join("; ", operators));
        b.AppendLine("LAST COMMITTED STOP: " + w.Locations.Single(x => x.Id == m.LocationId).Name);
        if (m.Legs.LastOrDefault() is {} leg)
        {
            b.AppendLine($"LEG: {leg.Origin.Name} -> {leg.Destination.Name}\n{leg.Id} / {(leg.AbortedUtc is not null ? "ABORTED / NO ARRIVAL CREDIT" : leg.SettledUtc is null ? leg.Flight is null ? "PLANNED / NOT ARMED" : "IN PROGRESS" : "ARRIVED / QUALIFIED")}");
            if (leg.EmployerId is not null) b.AppendLine(w.FinancialLedger.SingleOrDefault(t=>t.Kind==FinancialTransactionKind.CargoLegWage&&t.EvidenceId==leg.Id) is {} paid ?
                $"LEG WAGES: {DollarDisplay.Format(paid.Amount)} paid once / {paid.OccurredUtc:u}" : "LEG WAGES: pending successful consignment delivery.");
        }
        Rule(); b.AppendLine("CONFIRMED ABOARD / LOGICAL CONSIGNMENTS");
        foreach (var c in m.Cargo)
        {
            var s = w.Shipments.Single(x => x.Id == c.ShipmentId);
            b.AppendLine("JOB: " + c.JobId); b.AppendLine($"{w.Resources.Single(x => x.Id == s.ResourceId).Name} / {c.Kilograms:0.###} kg");
            b.AppendLine("FROM: " + w.Locations.Single(x => x.Id == s.OriginLocationId).Name);
            b.AppendLine("DELIVER TO: " + w.Locations.Single(x => x.Id == s.DestinationLocationId).Name);
            b.AppendLine(s.DestinationLocationId == m.LocationId ? "UNLOAD HERE only after qualified arrival proof." : "RETAIN ABOARD for subsequent destination."); Rule();
        }
        b.AppendLine($"TOTAL COMMITTED CARGO: {m.Cargo.Sum(x => x.Kilograms):0.###} kg");
        b.AppendLine("PASSENGERS: none under this cargo manifest.");
        b.AppendLine("Mixed transport pending shared ownership qualification."); Rule();
        b.AppendLine("STATIONS / UNRELATED BASE + FRONTIER = COMMITTED TARGET");
        foreach (var s in m.Stations)
            b.AppendLine($"{s.StationIndex,2}: {s.BaselineKilograms:0.###} + {s.FrontierCargoKilograms:0.###} = {s.TargetKilograms:0.###} kg / observed {live?.PayloadStations.SingleOrDefault(x => x.Index == s.StationIndex)?.CurrentWeightKilograms:0.###}");
        b.AppendLine("Simulator observation is live information, not ownership.");
        if (m.Pending is {} p)
        {
            if(p.RestoreCommittedCargo)b.AppendLine("RESTORE SAVED CARGO / NO CONSIGNMENT, INVENTORY OR PAYMENT CHANGE");
            if(p.CancelJobId is {} cancel)b.AppendLine("CANCEL JOB AFTER VERIFIED UNLOAD: "+cancel+" / NO PENALTY / NO DELIVERY PAY");
            Rule(); b.AppendLine("PROPOSED / PENDING - NOT CONFIRMED ABOARD"); b.AppendLine(p.Id);
            foreach (var c in p.Changes) b.AppendLine($"{c.JobId}: {c.Before:0.###} -> {c.After:0.###} kg aboard");
            foreach (var s in p.Targets) b.AppendLine($"Station {s.StationIndex}: TARGET {s.TargetKilograms:0.###} kg / Frontier {s.FrontierCargoKilograms:0.###}");
            if (p.Problem is not null) b.AppendLine("RECOVERY REQUIRED: " + p.Problem);
        }
        Rule(); b.AppendLine("RECENT COMMITTED PICKUPS / DELIVERIES");
        foreach (var h in m.History.TakeLast(6)) b.AppendLine($"{h.Utc:u} / {w.Locations.Single(x => x.Id == h.LocationId).Name}\n{h.Id} / retained {h.KilogramsAboard:0.###} kg"+(h.RestoredCommittedCargo?" / restored saved physical cargo":"")+(h.CancelledJobId is {} cancelled?$" / cancelled {cancelled}, no penalty":""));
        Rule(); b.AppendLine("PILOT RESPONSIBILITY: weight, balance and performance.\nNo dispatch clearance or approval is implied."); return b.ToString();
    }
}

public sealed class CargoJourneyViewModel : INotifyPropertyChanged
{
    private readonly CargoJourneyService service;
    private readonly Func<Task> refreshJobs;
    private readonly Func<EconomyWorld, IEnumerable<PassengerEndpoint>> destinations;
    private readonly Func<string> registration;
    private readonly SynchronizationContext? ui = SynchronizationContext.Current;
    private bool busy;
    private string technicalDetails="No failed operation recorded.";
    private string status = "Accept jobs in Jobs, select your physical airframe in Fleet, then read this aircraft.";
    public ObservableCollection<CargoConsignmentRow> Consignments { get; } = [];
    public ObservableCollection<CargoStationRow> Stations { get; } = [];
    public ObservableCollection<CargoStop> Stops { get; } = [];
    public ObservableCollection<CargoPickupPlan> Pickups { get; } = [];
    public AircraftFleetViewModel? Fleet { get; }
    private string? bindingGuidance;
    public string? HandlingBlocker => bindingGuidance;
    public bool HandlingBusy => busy;
    public bool HasProposedChanges => CanEditCargo && Consignments.Any(c => c.DesiredAboard != c.Aboard);
    public CargoBindingReview? BindingReview { get; private set; }
    public bool CanReviewBinding => BindingReview is not null;

    private void RefreshBinding()
    {
        (string? Guidance, CargoBindingReview? Review) state = default;
        if (CanEditCargo && Fleet is not null && service.Live is {} live)
        {
            try
            {
                state = service.Manifest is {} m && m.Aircraft != live.Aircraft
                    ? ($"Load {m.Aircraft.Title} to continue this saved manifest. Cargo stays with its original aircraft.", null)
                    : Fleet.InspectCargoBinding(live.Aircraft);
            }
            catch (Exception ex)
            {
                state = ("Cannot check the fleet. " + ex.Message, null);
            }
        }
        if (bindingGuidance == state.Guidance && BindingReview == state.Review) return;
        (bindingGuidance, BindingReview) = state;
        foreach (var name in new[] { nameof(NextStep), nameof(CanReviewBinding), nameof(BindingReview) })
            PropertyChanged?.Invoke(this, new(name));
        PrimaryCommand.Refresh();
    }

    public void ConfirmBinding(CargoBindingReview reviewed)
    {
        try
        {
            RefreshBinding();
            if (BindingReview != reviewed || Fleet is null)
                throw new InvalidOperationException("The aircraft changed. Review it again before loading.");
            Fleet.ConfirmCargoBinding(reviewed);
            status = "Aircraft confirmed. Your station choices are unchanged. No payload has been written.";
        }
        catch (Exception ex) { technicalDetails = ex.ToString(); status = "Could not confirm the aircraft. " + ex.Message; }
        Update(false);
    }
    private CargoPickupPlan? changingPickup;
    public string LoadingBayHeading => $"Loading bay · {service.Here?.Name ?? "sync aircraft to locate cargo"}";
    public bool CanChooseAircraft => CanEditCargo && Pickups.Count == 0 && Consignments.All(c=>c.DesiredAboard==c.Aboard);
    public string StationAssignments => SelectedStation is {} station ?
        $"{station.StationLabel}: " + (string.IsNullOrEmpty(station.AssignmentText) ? "No proposed pickup assignments. Confirmed cargo ownership is tracked in the manifest." : station.AssignmentText) : "Click a station to inspect its proposed consignments.";
    public string SelectedStationDetails => SelectedStation is {} station ? $"{station.StationLabel} · {station.Detail}\n{StationAssignments}" : "Click a station to inspect its reported limit and proposed consignments.";
    public CargoConsignmentRow? PickupCargo { get; private set; }
    public CargoConsignmentRow? CancellationJob {get;private set;}
    public bool HasCancellationPreview=>CancellationJob is not null;
    public string CancellationPreview=>CancellationJob is {} c?$"Cancel {c.Description} ({c.JobId})? No financial penalty during playtesting. "+
        (c.IsAtOrigin?"Cargo will be returned/released at its origin.":"Cargo aboard away from origin is recorded as abandoned, without delivery credit. Reserved stock at origin is released.")+
        " Other jobs stay aboard. Any unfinished flight leg will be aborted without arrival credit; start a new leg for remaining cargo.":"";
    public string CancellationActionText=>CancellationJob?.Aboard>0?"Prepare cancellation (outside)":"Confirm cancellation";
    public ActionCommand ConfirmCancellationCommand {get;}
    public ActionCommand KeepJobCommand {get;}
    public string PickupQuantityText { get; set; } = "";
    public bool IsChoosingStation=>CanEditCargo&&PickupCargo is not null;
    public string PickupHeading=>PickupCargo is {} c?$"Load {c.Description} → {c.Destination}":"";
    public string PickupHelp=>PickupCargo is {} c?$"{c.AvailableHere-Math.Max(0,c.DesiredAboard-c.Aboard)+(changingPickup?.Kilograms??0):0.###} kg still available. Choose a station below to add this amount to the plan.":"";
    public CargoStationRow? SelectedStation { get; set; }
    public CargoStop? SelectedStop { get; set; }
    public string Status => status;
    public string TechnicalDetails=>technicalDetails;
    public bool HasCargoMismatch=>service.HasCargoMismatch;
    public string CargoRecoveryPreview=>service.CargoRecoveryPreview;
    public bool CanUseCargoActions=>!busy&&service.Manifest?.Pending is null;
    public bool CanEditCargo=>CanUseCargoActions&&!HasCargoMismatch&&service.Manifest?.Legs.Any(l=>CargoJourneyKernel.IsActive(l))!=true;
    public decimal RequestedKilograms=>Consignments.Sum(c=>c.DesiredAboard);
    public string CargoSummary=>$"Confirmed aboard: {Consignments.Sum(c=>c.Aboard):0.###} kg  |  After this operation: {RequestedKilograms:0.###} kg";
    private bool FuelNeedsRecheck=>service.Manifest?.Pending?.Problem?.StartsWith("Fuel changed",StringComparison.OrdinalIgnoreCase)==true;
    public string PrimaryActionText=>FuelNeedsRecheck?"Recheck fuel outside":service.Manifest?.Pending is not null?"Apply cargo in cockpit":HasCargoMismatch?"Confirm cargo recovery (outside)":"Confirm loading / unloading plan";
    public string NextStep
    {
        get
        {
            if(service.Manifest?.Pending is {} pending)return pending.Problem is not null?
                "Loading needs attention. Read the message below before retrying; the saved plan is retained.":
                "2. Review the proposed dispatch sheet, board this aircraft, then apply cargo. Nothing is aboard until verified.";
            if(HasCargoMismatch)return "Saved cargo differs from MSFS. Review the recovery panel, walk outside near this aircraft and confirm recovery.";
            if(service.Manifest?.Legs.SingleOrDefault(l=>CargoJourneyKernel.IsActive(l)) is {} leg)return leg.Flight is null?
                "3. Remain stopped for ten tracking seconds, then Start flight recording before takeoff.":
                "Flight recording active. Fly to the planned stop; remaining cargo stays aboard.";
            if (bindingGuidance is not null) return bindingGuidance;
            if (service.Live is null) return "Select the intended fleet aircraft, then refresh aircraft & jobs at your current stop.";
            if (HasProposedChanges && Pickups.Count == 0) return "Confirm the unloading plan while outside, then board to apply it.";
            if (Pickups.Count > 0) return $"Review your {RequestedKilograms:0.###} kg plan. Walk outside near the aircraft and confirm the plan, then board to apply it.";
            if (Consignments.Any(c=>c.Status=="DELIVER HERE" && c.Aboard>0)) return "Select the cargo due here for delivery, then confirm the unload outside.";
            return service.Manifest?.Cargo.Length>0?"Cargo confirmed aboard. Choose your next destination below, or select cargo for a pickup or delivery here.":
                "Click cargo, then a station. Confirm the plan while walking near this aircraft.";
        }
    }
    public string DepartureActionText=>service.Manifest?.Legs.Any(l=>CargoJourneyKernel.IsActive(l))==true?"Start flight recording":"Prepare departure";
    public ActionCommand PrimaryCommand { get; }
    public ActionCommand LoadAvailableCommand { get; }
    public ActionCommand DeliverHereCommand { get; }
    public ActionCommand DepartureCommand { get; }
    public string ManifestText
    {
        get
        {
            var document=CargoDispatchDocument.Render(service.World, service.Manifest, registration(), service.Live);
            if(service.Manifest?.Pending is not null || Consignments.All(c=>c.DesiredAboard==c.Aboard))return document;
            var plan=new StringBuilder(document).AppendLine().AppendLine("--------------------------------------------------------")
                .AppendLine("LOCAL PROPOSED PLAN / NOT SAVED OR CONFIRMED ABOARD");
            foreach(var pickup in Pickups)plan.AppendLine(pickup.Summary+" / TO: "+pickup.Destination);
            foreach(var c in Consignments.Where(c=>c.DesiredAboard<c.Aboard))plan.AppendLine($"{c.Description}: unload {c.Aboard-c.DesiredAboard:0.###} kg / {c.JobId}");
            return plan.ToString();
        }
    }
    public string AircraftStatus => service.Live is {} l ? $"{l.Aircraft.Title} / {registration()} / {service.Here?.Name ?? "location unrecognised"} / actual payload {l.PayloadStations.Sum(x=>x.CurrentWeightKilograms):0.###} kg" : "No current simulator readback.";
    public string Warnings => service.Live is {} l ? string.Join("\n", AircraftLoadPlan.EvaluateWarnings(l.Weights, l.Weights.CurrentGrossWeightKilograms, l.Weights.CurrentCgPercent)) +
        (l.Weights.CurrentGrossWeightKilograms is null ? "\nTotal gross is not reported; physical verification uses retained station readback without an independent gross delta." : "") +
        "\nGross weight, CG and aircraft performance are pilot decisions. Actual station limits and verified ownership remain enforced." : "";
    public ActionCommand ReadCommand { get; }
    public ActionCommand PrepareCommand { get; }
    public ActionCommand ApplyCommand { get; }
    public ActionCommand PlanLegCommand { get; }
    public ActionCommand ArmLegCommand { get; }
    public ActionCommand RenewCommand { get; }
    public ActionCommand CancelPlanCommand { get; }
    public ActionCommand MatchMassCommand { get; }
    public CargoJourneyViewModel(CargoJourneyService service, Func<Task> refreshJobs, Func<EconomyWorld, IEnumerable<PassengerEndpoint>> destinations, Func<string> registration, AircraftFleetViewModel? fleet = null)
    {
        Fleet=fleet; this.service = service; this.refreshJobs = refreshJobs; this.destinations = destinations; this.registration = registration;
        PrimaryCommand=new(()=>_=HandleCargoAsync(),()=>!busy&&service.Live is not null&&bindingGuidance is null&&
            (service.Manifest?.Pending is not null||HasCargoMismatch||CanEditCargo&&PickupCargo is null&&Consignments.Any(c=>c.DesiredAboard!=c.Aboard)));
        LoadAvailableCommand=new(()=>SetQuantities(false),()=>CanEditCargo&&Consignments.Any(c=>c.AvailableHere>0));
        DeliverHereCommand=new(()=>SetQuantities(true),()=>CanEditCargo&&Consignments.Any(c=>c.Status=="DELIVER HERE"&&c.Aboard>0));
        DepartureCommand=new(()=>_=PrepareDepartureAsync(),()=>!busy&&service.Manifest is {Pending:null} m&&m.Cargo.Length>0&&m.Legs.All(l=>!CargoJourneyKernel.IsActive(l)||l.Flight is null));
        ReadCommand = new(() => _ = RefreshAsync(), () => !busy);
        PrepareCommand = new(() => _ = Run(async () => { await service.PrepareAsync(Consignments.ToDictionary(x => x.JobId, x => x.DesiredAboard), Stations.Select(x => new CargoStationAllocation(x.Index, x.DesiredCargo)).ToArray()); }, false), () => !busy);
        ApplyCommand = new(() => _ = Run(() => service.ApplyAsync(), true), () => !busy);
        PlanLegCommand = new(() => _ = Run(() => service.PlanLegAsync(SelectedStop?.Endpoint ?? throw new InvalidOperationException("Select the next stop.")), false), () => !busy);
        ArmLegCommand = new(() => _ = Run(() => service.ArmLegAsync(), false), () => !busy);
        RenewCommand = new(() => _ = Run(() => service.RenewAuthorizationAsync(), false), () => !busy);
        CancelPlanCommand = new(() => _ = Run(() => service.CancelUnappliedPlanAsync(), true), () => !busy);
        MatchMassCommand = new(MatchMass, () => !busy);
        ConfirmCancellationCommand=new(()=>_=ConfirmCancellationAsync(),()=>!busy&&CancellationJob is not null&&service.Manifest?.Pending is null);
        KeepJobCommand=new(()=>{CancellationJob=null;Update(false);},()=>!busy);
        service.Changed += () => { if (ui is not null) ui.Post(_ => Update(false), null); else Update(false); };
        if (Fleet is not null) Fleet.FleetChanged += RefreshBinding;
    }
    public async Task ObserveAsync(AircraftTelemetry? sample)
    {
        var active = service.Manifest?.Legs.LastOrDefault(CargoJourneyKernel.IsActive);
        await service.ObserveAsync(sample);
        if (busy) return;
        // Once proof settles a leg the origin cards no longer describe the aircraft.
        // Rebuild exactly on arrival, never on ordinary samples during loading edits.
        var arrived = active != null && service.Manifest?.Legs.Any(l=>l.Id==active.Id && l.SettledUtc!=null)==true;
        if (arrived || service.Manifest?.Legs.Any(CargoJourneyKernel.IsActive)==true)
        {
            void Present()
            {
                if (busy) return;
                if (arrived && !HasProposedChanges && PickupCargo==null) ReloadRows();
                status=service.Reason;
                Update(false);
            }
            if (ui != null && ui != SynchronizationContext.Current) ui.Post(_=>Present(),null);
            else Present();
        }
    }
    public Task RefreshAsync()=>Run(async()=>{await refreshJobs();await service.RefreshAsync();},true);
    public void BeginPickup(CargoConsignmentRow cargo)
    {
        if(!CanEditCargo||!Consignments.Contains(cargo))return;
        var remaining=cargo.AvailableHere-Math.Max(0,cargo.DesiredAboard-cargo.Aboard);
        if(remaining<=0){status="All available cargo for this job is already selected or aboard.";Update(false);return;}
        changingPickup=null;PickupCargo=cargo;PickupQuantityText=remaining.ToString();Update(false);
    }
    public void SelectCargo(CargoConsignmentRow cargo)
    {
        if(!CanEditCargo||!Consignments.Contains(cargo))return;
        ClosePickup();
        if(cargo.CanPickup)BeginPickup(cargo);
        else {status=cargo.HasProposedAssignment ? "Proposed pickup selected. Use Change or Remove below to edit its assignment." : "Confirmed cargo stays aboard until a permitted delivery.";Update(false);}
    }
    public void ChooseStation(CargoStationRow station)
    {
        if(!Stations.Contains(station))return;
        SelectedStation=station;
        if(PickupCargo is not null)AddPickup(station);
        else Update(false);
    }
    public void ChangePickup(CargoPickupPlan pickup)
    {
        if(!CanEditCargo||!Pickups.Contains(pickup))return;
        changingPickup=pickup;PickupCargo=Consignments.Single(c=>c.JobId==pickup.JobId);
        PickupQuantityText=pickup.Kilograms.ToString();Update(false);
    }
    public void ClosePickup(){PickupCargo=null;changingPickup=null;Update(false);}
    public void AddPickup(CargoStationRow station)
    {
        if(!CanEditCargo||PickupCargo is not {} cargo)return;
        try
        {
            if(!Stations.Contains(station)||!station.Writable)throw new InvalidOperationException("This simulator station is not writable. Choose another station.");
            if(!decimal.TryParse(PickupQuantityText,out var pickupQuantity))throw new InvalidOperationException("Enter a valid cargo amount in kilograms.");
            var remaining=cargo.AvailableHere-Math.Max(0,cargo.DesiredAboard-cargo.Aboard)+(changingPickup?.Kilograms??0);
            if(pickupQuantity<=0||pickupQuantity>remaining)throw new InvalidOperationException($"Choose an amount greater than zero and no more than {remaining:0.###} kg.");
            if(station.Maximum is {} max&&station.Unrelated+station.DesiredCargo+pickupQuantity-(changingPickup?.StationIndex==station.Index?changingPickup.Kilograms:0)>max)
                throw new InvalidOperationException("This amount exceeds the simulator-reported station limit. Choose a smaller amount or another station.");
            if(changingPickup is {} previous)
            {
                var old=Stations.Single(s=>s.Index==previous.StationIndex);
                if(cargo.DesiredAboard-cargo.Aboard<previous.Kilograms||old.DesiredCargo<previous.Kilograms)
                    throw new InvalidOperationException("Advanced totals changed this assignment. Refresh before changing it.");
                old.DesiredCargo-=previous.Kilograms;cargo.DesiredAboard-=previous.Kilograms;Pickups.Remove(previous);
            }
            // A station choice is an explicit pickup target; MSFS still receives aggregate mass, not job identity.
            station.DesiredCargo+=pickupQuantity;cargo.DesiredAboard+=pickupQuantity;
            var existing=Pickups.SingleOrDefault(p=>p.JobId==cargo.JobId&&p.StationIndex==station.Index);
            if(existing is not null)Pickups.Remove(existing);
            Pickups.Add(new(cargo.JobId,cargo.Description,cargo.Destination,station.Index,station.Name,pickupQuantity+(existing?.Kilograms??0)));
            status=$"Added {pickupQuantity:0.###} kg of {cargo.Description} to {station.Name} in the plan. Nothing has been loaded yet.";
            PickupCargo=null;changingPickup=null;RefreshEditableRows();
        }
        catch(Exception ex){status=ex.Message;}
        Update(false);
    }
    public void RemovePickup(CargoPickupPlan pickup)
    {
        if(!CanEditCargo||!Pickups.Contains(pickup))return;
        var cargo=Consignments.Single(c=>c.JobId==pickup.JobId);var station=Stations.Single(s=>s.Index==pickup.StationIndex);
        if(cargo.DesiredAboard-cargo.Aboard<pickup.Kilograms||station.DesiredCargo<pickup.Kilograms)
        {status="Station totals were edited in advanced details. Refresh aircraft & jobs to start a new plan.";Update(false);return;}
        cargo.DesiredAboard-=pickup.Kilograms;station.DesiredCargo-=pickup.Kilograms;Pickups.Remove(pickup);PickupCargo=null;
        RefreshEditableRows();Update(false);
    }
    public void DeliverConsignment(CargoConsignmentRow cargo)
    {
        if(!CanEditCargo||!Consignments.Contains(cargo)||cargo.Status!="DELIVER HERE"||cargo.Aboard<=0)return;
        var before=cargo.DesiredAboard;
        try{cargo.DesiredAboard=0;DistributeMass();status=$"Selected {cargo.Aboard:0.###} kg of {cargo.Description} for delivery. Confirm and apply to unload.";}
        catch(Exception ex){cargo.DesiredAboard=before;status=ex.Message;}
        PickupCargo=null;RefreshEditableRows();Update(false);
    }
    public void ReturnConsignment(CargoConsignmentRow cargo)
    {
        if(!CanEditCargo||!Consignments.Contains(cargo)||!cargo.CanReturnAtOrigin)return;
        var before=cargo.DesiredAboard;
        try{cargo.DesiredAboard=0;DistributeMass();status="Return selected at origin. Confirm outside and apply in cockpit; the job remains accepted until you cancel it.";}
        catch(Exception ex){cargo.DesiredAboard=before;status=ex.Message;}
        PickupCargo=null;Update(false);
    }
    public void PreviewCancellation(CargoConsignmentRow cargo)
    {
        if(busy||service.Manifest?.Pending is not null||!Consignments.Contains(cargo)||!cargo.CanCancelJob)return;
        CancellationJob=cargo;Update(false);
    }
    public Task ConfirmCancellationAsync()=>Run(async()=>
    {
        var job=CancellationJob??throw new InvalidOperationException("Select a job to cancel.");
        if(Pickups.Count>0||Consignments.Any(c=>c.Aboard!=c.DesiredAboard))throw new InvalidOperationException("Apply or clear other loading edits before cancelling a job.");
        await service.PrepareCancellationAsync(job.JobId);
        CancellationJob=null;
        await refreshJobs();
        ReloadRows();
    },false);
    private void RefreshEditableRows()
    {
        RefreshCards();
    }
    private void SetQuantities(bool deliver)
    {
        foreach(var c in Consignments)
        {
            if(deliver&&c.Status=="DELIVER HERE")c.DesiredAboard=0;
            else if(!deliver&&c.AvailableHere>0)c.DesiredAboard=c.Aboard+c.AvailableHere;
        }
        var rows=Consignments.ToArray();Consignments.Clear();foreach(var c in rows)Consignments.Add(c);
        Update(false);
    }
    public Task HandleCargoAsync()=>Run(async()=>
    {
        if(FuelNeedsRecheck){await service.RenewAuthorizationAsync();ReloadRows();return;}
        if(service.Manifest?.Pending is not null){await service.ApplyAsync();await refreshJobs();ReloadRows();return;}
        if(HasCargoMismatch)
        {
            if(Pickups.Count>0||Consignments.Any(c=>c.DesiredAboard!=c.Aboard))throw new InvalidOperationException("Refresh aircraft & jobs to clear local loading edits before restoring saved cargo.");
            await service.PrepareCargoRestorationAsync();ReloadRows();return;
        }
        DistributeMass();
        await service.PrepareAsync(Consignments.ToDictionary(c=>c.JobId,c=>c.DesiredAboard),Stations.Select(s=>new CargoStationAllocation(s.Index,s.DesiredCargo)).ToArray());
    },false);
    public Task PrepareDepartureAsync()=>Run(async()=>
    {
        if(service.Manifest?.Legs.Any(l=>CargoJourneyKernel.IsActive(l))==true)await service.ArmLegAsync();
        else await service.PlanLegAsync(SelectedStop?.Endpoint??throw new InvalidOperationException("Choose your next destination first."));
    },false);
    private void MatchMass()
    {
        try
        {
            DistributeMass();
            status=$"Suggested distribution: {RequestedKilograms:0.###} kg. Confirm the plan outside; no simulator write has occurred.";
        }
        catch(Exception ex){status=ex.Message;}
        Update(false);
    }
    private void DistributeMass()
    {
            if (Consignments.Any(x=>x.DesiredAboard<0)) throw new InvalidOperationException("Consignment quantities must be nonnegative.");
            var total=Consignments.Sum(x=>x.DesiredAboard); var delta=total-Stations.Sum(x=>x.DesiredCargo);
            if (delta>0)
            {
                var target=SelectedStation ?? (Stations.Count(x=>x.CargoAboard>0)==1 ? Stations.Single(x=>x.CargoAboard>0) : null);
                if(target is null || !target.Writable) throw new InvalidOperationException("Choose a cargo compartment below. The app will place the selected cargo there; it cannot safely guess which stations are cargo areas.");
                target.DesiredCargo+=delta;
            }
            else
            {
                var remove=-delta;
                if(Stations.Where(x=>x.Writable).Sum(x=>Math.Max(0,x.DesiredCargo-Pickups.Where(p=>p.StationIndex==x.Index).Sum(p=>p.Kilograms)))<remove)
                    throw new InvalidOperationException("The current writable station allocations cannot supply this reduction.");
                foreach(var station in Stations.Where(x=>x.Writable).OrderByDescending(x=>x.DesiredCargo))
                { var retainedPickup=Pickups.Where(p=>p.StationIndex==station.Index).Sum(p=>p.Kilograms);
                  var take=Math.Min(remove,Math.Max(0,station.DesiredCargo-retainedPickup)); station.DesiredCargo-=take;remove-=take; }
                if(remove>0)throw new InvalidOperationException("The current writable station allocations cannot supply this reduction.");
            }
            var selectedIndex=SelectedStation?.Index;
            var rows=Stations.ToArray();Stations.Clear();foreach(var row in rows)Stations.Add(row);
            SelectedStation=Stations.SingleOrDefault(s=>s.Index==selectedIndex);
    }
    private async Task Run(Func<Task> action, bool rows)
    {
        busy = true; Update();
        try { await action(); status = service.Reason; if (rows) ReloadRows(); }
        catch (Exception ex) { technicalDetails=ex.ToString();status="Could not complete this step: "+ex.Message; }
        finally { busy = false; Update(false); }
    }
    private void ReloadRows()
    {
        Consignments.Clear(); Stations.Clear(); Stops.Clear();Pickups.Clear();PickupCargo=null;changingPickup=null;CancellationJob=null;
        if (service.World is not {} w) return;
        var m = service.Manifest; var here = service.Here?.Id;
        foreach (var job in w.Jobs.Where(j => j.State == EconomyJobState.Accepted))
        {
            var s = w.Shipments.Single(x => x.JobId == job.Id);
            var aboard = m?.Cargo.SingleOrDefault(x => x.JobId == job.Id)?.Kilograms ?? 0;
            if(w.CargoAirframes.Any(a=>a.AirframeId!=m?.AirframeId&&a.ManagedJobs.Contains(job.Id)))continue;
            Consignments.Add(new() { JobId = job.Id, Description = w.Resources.Single(x=>x.Id==s.ResourceId).Name,
                Origin = w.Locations.Single(x=>x.Id==s.OriginLocationId).Name, Destination = destinations(w).SingleOrDefault(p=>p.Id==s.DestinationLocationId)?.Name ?? w.Locations.Single(x=>x.Id==s.DestinationLocationId).Name,
                Aboard = aboard, AvailableHere = s.OriginLocationId == here ? s.Quantity - s.DeliveredQuantity - s.LoadedQuantity : 0,
                CanReturnAtOrigin=s.OriginLocationId==here&&aboard>0,
                IsAtOrigin=s.OriginLocationId==here,
                CanCancelJob=!w.LogisticsContracts.Any(c=>c.JobId==job.Id),
                Delivered = s.DeliveredQuantity, DesiredAboard = m?.Pending?.Changes.SingleOrDefault(c=>c.JobId==job.Id)?.After??aboard, Status = s.DestinationLocationId == here ? "DELIVER HERE" : s.State.ToString(), Edited=()=>Update(false) });
        }
        foreach (var s in (service.Live?.PayloadStations ?? []).OrderBy(s=>s.Index))
        {
            var claim = m?.Stations.SingleOrDefault(x=>x.StationIndex==s.Index)?.FrontierCargoKilograms ?? 0;
            var pending=m?.Pending?.Targets.SingleOrDefault(x=>x.StationIndex==s.Index);
            Stations.Add(new() { Index=s.Index, Name=s.Name, Actual=s.CurrentWeightKilograms, Unrelated=pending?.BaselineKilograms??(claim>0?m!.Stations.Single(x=>x.StationIndex==s.Index).BaselineKilograms:s.CurrentWeightKilograms),
                CargoAboard=claim, DesiredCargo=pending?.FrontierCargoKilograms??claim, Writable=s.IsWritable, Maximum=s.AuthoritativeMaximumKilograms, Limit=s.AuthoritativeMaximumKilograms?.ToString("0.###") ?? "Not reported" });
        }
        var selectedStationIndex=SelectedStation?.Index;
        SelectedStation=Stations.SingleOrDefault(s=>s.Index==selectedStationIndex)??(Stations.Count(s=>s.CargoAboard>0)==1?Stations.Single(s=>s.CargoAboard>0):null);
        var stopId=SelectedStop?.Endpoint.Id;
        foreach (var p in destinations(w).Where(p=>p.Id!=here)) Stops.Add(new(p));
        SelectedStop=Stops.SingleOrDefault(s=>s.Endpoint.Id==stopId);
    }
    private void RefreshCards()
    {
        foreach(var cargo in Consignments)
        {
            var assignments=Pickups.Where(p=>p.JobId==cargo.JobId).ToArray();
            cargo.IsSelected=IsChoosingStation&&ReferenceEquals(cargo,PickupCargo);
            cargo.HasProposedAssignment=assignments.Length>0;
            cargo.AssignmentText=string.Join("; ",assignments.Select(p=>$"{p.Kilograms:0.###} kg → {p.StationIndex}: {p.StationName}"));
            cargo.RefreshPresentation();
        }
        foreach(var station in Stations)
        {
            var assignments=Pickups.Where(p=>p.StationIndex==station.Index).ToArray();
            station.IsSelected=ReferenceEquals(station,SelectedStation);
            station.HasProposedAssignment=assignments.Length>0;
            station.AssignmentText=string.Join("; ",assignments.Select(p=>$"{p.Description}: {p.Kilograms:0.###} kg → {p.Destination}"));
            station.RefreshPresentation();
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Update(bool reason = true)
    {
        RefreshBinding();
        if (reason && !busy) status = service.Reason;
        RefreshCards();
        foreach (var name in new[] { nameof(Status), nameof(ManifestText), nameof(AircraftStatus), nameof(Warnings), nameof(SelectedStop),nameof(SelectedStation),nameof(TechnicalDetails),nameof(CanEditCargo),nameof(CanUseCargoActions),nameof(CargoSummary),nameof(PrimaryActionText),nameof(NextStep),nameof(DepartureActionText),nameof(IsChoosingStation),nameof(PickupQuantityText),nameof(PickupHeading),nameof(PickupHelp), nameof(StationAssignments), nameof(SelectedStationDetails), nameof(LoadingBayHeading), nameof(CanChooseAircraft) }) PropertyChanged?.Invoke(this, new(name));
        PrimaryCommand?.Refresh();LoadAvailableCommand?.Refresh();DeliverHereCommand?.Refresh();DepartureCommand?.Refresh();
        foreach(var name in new[]{nameof(HasCancellationPreview),nameof(CancellationPreview),nameof(CancellationActionText)})PropertyChanged?.Invoke(this,new(name));
        ConfirmCancellationCommand?.Refresh();KeepJobCommand?.Refresh();
        PropertyChanged?.Invoke(this,new(nameof(HasCargoMismatch)));PropertyChanged?.Invoke(this,new(nameof(CargoRecoveryPreview)));
        ReadCommand.Refresh(); PrepareCommand.Refresh(); ApplyCommand.Refresh(); PlanLegCommand.Refresh(); ArmLegCommand.Refresh(); RenewCommand.Refresh(); CancelPlanCommand.Refresh(); MatchMassCommand.Refresh();
    }
}
