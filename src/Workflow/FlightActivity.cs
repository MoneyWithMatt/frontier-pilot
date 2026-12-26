using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

// Publish immutable committed snapshots only. The shell never polls disk or
// executes a mutation to find out what the player should do next.
public sealed class FlightActivityStore(IEconomyStateStore inner) : IEconomyStateStore
{
    private EconomyWorld? latest;
    public EconomyWorld? Latest => Volatile.Read(ref latest);
    public string StoragePath => inner.StoragePath;

    private void Publish(EconomyWorld world)
    {
        EconomyWorld? prior;
        do
        {
            prior = Latest;
            if (prior?.Revision >= world.Revision) return;
        } while (!ReferenceEquals(Interlocked.CompareExchange(ref latest, world, prior), prior));
    }

    public async Task<EconomyWorld?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var world = await inner.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (world is not null) Publish(world);
        return world;
    }
    public async Task InitializeAsync(EconomyWorld initial, CancellationToken cancellationToken = default)
    {
        await inner.InitializeAsync(initial, cancellationToken).ConfigureAwait(false);
        Publish(initial);
    }
    public async Task<EconomyTransition> ApplyAsync(Func<EconomyWorld, EconomyTransition> mutation, CancellationToken cancellationToken = default)
    {
        var result = await inner.ApplyAsync(mutation, cancellationToken).ConfigureAwait(false);
        Publish(result.World);
        return result;
    }
}

public sealed record FlightPhase(string Title, string Instruction, DeskDestination Target, string? Id = null, bool Attention = false)
{
    public static FlightPhase Current(EconomyWorld? w, Guid? selected, CargoJourneyViewModel? cargo = null,
        bool tracking = true, bool stopped = false, DateTimeOffset? utc = null)
    {
        var idle = new FlightPhase("On duty", "Choose your next assignment on the mission map.", DeskDestination.Map);
        if (w is null) return idle;
        var m = w.CargoAirframes.FirstOrDefault(a => a.Pending != null || a.Legs.Any(CargoJourneyKernel.IsActive) || a.Cargo.Length > 0);
        var leg = m?.Legs.LastOrDefault(CargoJourneyKernel.IsActive);
        var passenger = w.PassengerTransfers.FirstOrDefault(p => p.State == PassengerTransferState.Boarded)
            ?? w.PassengerTransfers.FirstOrDefault(p => p.State == PassengerTransferState.Reserved);
        var patrol = w.OffshoreMissions.FirstOrDefault(o => o.Active);
        if (patrol is not null && (patrol.State != OffshoreMissionState.Accepted || m is null)) return Patrol(patrol);
        if (passenger is not null && (passenger.State == PassengerTransferState.Boarded || m is null &&
            w.PassengerTransports.Any(t => t.Id == passenger.TransportId && t.State == PassengerCarriageState.Boarding)))
            return Transfer(passenger, w, tracking, stopped);
        FlightPhase Cargo(string title, string hint, bool attention = false) => new(title, hint, DeskDestination.Cargo, null, attention);
        if (m != null && selected != m.AirframeId)
            return new("Check aircraft", $"Select the fleet aircraft carrying the manifest for {m.Aircraft.Title}.", DeskDestination.Fleet, null, true);
        if (m?.Pending is {} pending)
        {
            if (pending.Problem != null)
                return Cargo("Check load", pending.Problem.StartsWith("Fuel changed",StringComparison.OrdinalIgnoreCase)
                    ? "Walk outside and recheck fuel before applying the saved plan." : "Review the saved plan and recovery instructions in Cargo.", true);
            if (CargoJourneyService.AuthorizationExpired(pending,utc??DateTimeOffset.UtcNow))
                return Cargo("Renew approval", "Walk outside near the aircraft and renew the saved handling plan.", true);
            if (pending.WriteStarted || pending.Verified) return cargo?.HandlingBusy==true
                ? Cargo("Verifying payload", "Keep the aircraft stopped. Check readback in Cargo before departure.")
                : Cargo("Check readback", "Open Cargo to resume the saved handling step. Do not start another load.", true);
            var removing = pending.Changes.Any(c => c.After < c.Before);
            return Cargo(pending.RestoreCommittedCargo ? "Recovery planned" : removing ? "Unload planned" : "Load planned",
                "Board this aircraft and select Apply cargo in cockpit. Await verified readback.");
        }
        if (cargo?.HasCargoMismatch == true && m is not null)
            return Cargo("Payload mismatch", "Check the saved cargo and follow the recovery instructions before flying.", true);
        if (leg != null)
        {
            if (!tracking) return Cargo("Tracking paused", "Reconnect Tracking in the same aircraft before continuing this leg.", true);
            if (leg.Flight == null) return Cargo("Departure planned", $"Stay stopped for ten seconds, then start flight recording for {leg.Destination.Name}.");
            if (leg.Flight.FirstAirborneUtc == null) return Cargo("Ready to fly", $"Cargo aboard and recording active  ·  Next stop {leg.Destination.Name}");
            if (stopped) return Cargo("Verifying arrival", $"Stay stopped at {leg.Destination.Name} until arrival is verified.");
            return Cargo("In flight", $"{leg.Destination.Name}  ·  {TimeSpan.FromTicks(leg.Flight.VerifiedAirborneTicks).TotalMinutes:0.0} min verified");
        }
        var assigned = w.Jobs.Any(j => j.State == EconomyJobState.Accepted);
        if (m != null || assigned)
        {
            if (cargo?.CanReviewBinding == true) return Cargo("Check aircraft", "Review the simulator aircraft link before confirming the load.", true);
            if (cargo?.HandlingBlocker is {} blocker) return Cargo("Awaiting aircraft", blocker, true);
            if (cargo?.IsChoosingStation == true) return Cargo("Choose a station", "Check the quantity, then choose a loading station for this consignment.");
            if (cargo?.HasProposedChanges == true)
                return Cargo("Confirm plan", $"Planned aboard {cargo.RequestedKilograms:0.###} kg  ·  Walk outside near the aircraft and confirm.");
            if (m != null)
            {
                var due = m.Cargo.Where(c=>w.Shipments.Any(s=>s.JobId==c.JobId && s.DestinationLocationId==m.LocationId)).Sum(c=>c.Kilograms);
                if (due>0 && m.Legs.Any(l=>l.SettledUtc!=null && l.Destination.Id==m.LocationId))
                    return Cargo("Unload cargo", $"Arrival verified  ·  Select {due:0.###} kg for delivery here and confirm outside.");
                return Cargo("Cargo loaded", $"{m.Cargo.Sum(c=>c.Kilograms):0.###} kg aboard  ·  Choose the next stop and prepare departure before recording.");
            }
            return Cargo("Load cargo", "Refresh aircraft & jobs at the origin. Select a consignment, then its station.");
        }
        if (passenger != null) return Transfer(passenger, w, tracking, stopped);
        return idle;
    }

    private static FlightPhase Transfer(PassengerTransfer p, EconomyWorld w, bool tracking, bool stopped)
    {
        var state = w.PassengerTransports.FirstOrDefault(t => t.Id == p.TransportId)?.State;
        var (title, detail) = state switch
        {
            PassengerCarriageState.Boarding => ("Boarding", "Finish passenger payload verification at the origin."),
            PassengerCarriageState.Disembarking => ("Disembarking", "Complete the cabin readback to settle this transfer."),
            _ when p.Flight?.DeliveryProof != null => ("Disembark", $"Arrival verified  ·  Disembark {p.PassengerCount} at {p.Destination.Name}."),
            _ when p.State == PassengerTransferState.Reserved => ("Board passengers", $"Prepare the manifest for {p.PassengerCount} at {p.Origin.Name}."),
            _ when !tracking => ("Tracking paused", "Reconnect Tracking before continuing the transfer."),
            _ when p.Flight?.FirstAirborneUtc == null => ("Passengers aboard", $"Fly to {p.Destination.Name} with tracking connected."),
            _ when stopped => ("Verifying arrival", $"Stay stopped at {p.Destination.Name} until verified."),
            _ => ("In flight", $"{p.PassengerCount} passengers  ·  {p.Destination.Name}")
        };
        return new(title, detail, p.ContractPayment.HasValue ? DeskDestination.ContractPassenger : DeskDestination.Passenger, p.Id);
    }

    private static FlightPhase Patrol(OffshoreMission p)
    {
        var (title,detail) = p.State switch
        {
            _ when p.RecoveryRequired => ("Patrol paused", "Open the patrol and check resume requirements."),
            OffshoreMissionState.Accepted => ("Begin at base", $"Connect mission tracking and stop for ten seconds at {p.Base.Name}."),
            OffshoreMissionState.Outbound => ("Outbound", $"Fly to {p.Area.Name} and enter the observation area."),
            OffshoreMissionState.Observing => ("On station", p.ObservationDisplay),
            OffshoreMissionState.Returning => ("Return to base", $"Observation complete  ·  Land and stop at {p.Base.Name}."),
            _ => ("Complete patrol", "Return verified. Complete the mission to settle this flight.")
        };
        return new(title,detail,p.ContractPayment.HasValue ? DeskDestination.ContractObservation : DeskDestination.Offshore,p.Id,p.RecoveryRequired);
    }
}
