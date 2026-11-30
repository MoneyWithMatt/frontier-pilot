namespace FrontierAirportBuilder.Core;

public enum PassengerEndpointKind { Airport, Platform }
public enum PassengerTransferState { Offered, Reserved, Boarded, Delivered, Expired, Cancelled }

/// <summary>Immutable route snapshot. Platform integration is reserved, never airport-radius qualified.</summary>
public sealed record PassengerEndpoint(string Id, string Name, double Latitude, double Longitude,
    PassengerEndpointKind Kind = PassengerEndpointKind.Airport)
{
    // There is deliberately no user-settable "qualified" flag. A future platform adapter and
    // exact live qualification record must replace this gate before platforms can generate work.
    public bool CanGenerate => Kind == PassengerEndpointKind.Airport;
    public void EnsureValid()
    {
        EconomyValidation.Id(Id, "passenger endpoint"); EconomyValidation.Text(Name, "passenger endpoint name", 128);
        if (!Enum.IsDefined(Kind) || !double.IsFinite(Latitude) || !double.IsFinite(Longitude) ||
            Latitude is <= -90 or >= 90 || Longitude is < -180 or > 180)
            throw new InvalidDataException("Invalid passenger endpoint.");
    }
}

public sealed record PassengerTransfer(string Id, string EmployerId, string PlayerId, PassengerEndpoint Origin,
    PassengerEndpoint Destination, int PassengerCount, string[] EligibleAircraftTypes, decimal HourlyRate,
    DateTimeOffset OfferedUtc, DateTimeOffset ExpiresUtc, PassengerTransferState State = PassengerTransferState.Offered,
    string? AircraftTypeId = null, DateTimeOffset? AcceptedUtc = null, FlightAttempt? Flight = null,
    DateTimeOffset? DisembarkedUtc = null, PilotWage? CompletedWage = null, Guid? AirframeId = null,
    string? TransportId = null, string? Purpose = null, FlightAttempt? BoardingAuthorization = null)
{
    public decimal? ContractPayment {get;init;}
    public Guid? IndependentAirframeId {get;init;}
    public DateTimeOffset? CancelledUtc {get;init;}
    public string Route => Origin.Name + " → " + Destination.Name;
    public string People => $"{PassengerCount} passenger(s) · {Purpose ?? "legacy specialist transfer"}";
    public string Status => State == PassengerTransferState.Boarded ? Flight?.DeliveryProof is null ? "Aboard / flight in progress" : "Ready to disembark" : State.ToString();
    public string Pay => ContractPayment is {} fee ? DollarDisplay.Format(fee)+" · freelance contract" : CompletedWage is {} wage
        ? $"{DollarDisplay.Format(wage.Amount)} · {TimeSpan.FromTicks(wage.AirborneTicks).TotalMinutes:0.##} min @ {DollarDisplay.Format(wage.HourlyRate)}/hr"
        : DollarDisplay.Format(HourlyRate) + " / flight hour";

    public void EnsureValid()
    {
        EconomyValidation.Id(Id, "passenger transfer"); EconomyValidation.Id(EmployerId, "passenger employer"); EconomyValidation.Id(PlayerId, "passenger player");
        if (Origin is null || Destination is null) throw new InvalidDataException("Passenger endpoints are missing.");
        Origin.EnsureValid(); Destination.EnsureValid();
        if (!Enum.IsDefined(State) || !Origin.CanGenerate || !Destination.CanGenerate || Origin.Id == Destination.Id ||
            PassengerCount is < 1 or > 1000 || HourlyRate <= 0 || OfferedUtc == default || ExpiresUtc <= OfferedUtc ||
            EligibleAircraftTypes is null || EligibleAircraftTypes.Length == 0 || EligibleAircraftTypes.Distinct().Count() != EligibleAircraftTypes.Length)
            throw new InvalidDataException("Passenger transfer route, count or policy is invalid. Platforms remain unavailable.");
        foreach (var type in EligibleAircraftTypes) EconomyValidation.Id(type, "passenger aircraft type");
        if(State==PassengerTransferState.Cancelled)
        {
            if(CancelledUtc is null||AcceptedUtc is null||CancelledUtc<AcceptedUtc||Flight is not null||AirframeId is not null||CompletedWage is not null||BoardingAuthorization is not null)throw new InvalidDataException("Cancelled passenger reservation contains flight/payload authority.");
            return;
        }
        if(CancelledUtc is not null)throw new InvalidDataException("Active passenger assignment contains cancellation data.");
        if (TransportId is not null) EconomyValidation.Id(TransportId, "passenger transport reference");
        if (Purpose is not null) EconomyValidation.Text(Purpose, "passenger mission purpose", 256);
        if (BoardingAuthorization is {} authorization)
        {
            authorization.EnsureValid();
            if (TransportId is null || State != PassengerTransferState.Reserved || authorization.JobId != Id || authorization.DeliveryProof is not null || authorization.FirstAirborneUtc is not null)
                throw new InvalidDataException("Passenger boarding authorization is inconsistent.");
        }
        if (State is PassengerTransferState.Offered or PassengerTransferState.Expired)
        {
            if (AircraftTypeId is not null || AcceptedUtc is not null || Flight is not null || DisembarkedUtc is not null || CompletedWage is not null || AirframeId is not null)
                throw new InvalidDataException("Unaccepted passenger offer contains flight state.");
            return;
        }
        if (AcceptedUtc is null || AcceptedUtc < OfferedUtc || AcceptedUtc >= ExpiresUtc || AircraftTypeId is null || !EligibleAircraftTypes.Contains(AircraftTypeId))
            throw new InvalidDataException("Passenger reservation is inconsistent.");
        if (State == PassengerTransferState.Reserved && Flight is not null || State != PassengerTransferState.Reserved && Flight is null)
            throw new InvalidDataException("Passenger boarding state is inconsistent.");
        if (AirframeId == Guid.Empty || State == PassengerTransferState.Reserved && AirframeId is not null)
            throw new InvalidDataException("Passenger airframe association is inconsistent.");
        if (Flight is {} flight)
        {
            flight.EnsureValid();
            if (flight.Id != FlightAttemptIds.Attempt(Id) || flight.JobId != Id || flight.ShipmentId != Id ||
                flight.OriginLocationId != Origin.Id || flight.DestinationLocationId != Destination.Id || flight.LoadedUtc < AcceptedUtc ||
                (State == PassengerTransferState.Delivered) != (flight.State == FlightAttemptState.Delivered) || !Enum.IsDefined(flight.State) ||
                !flight.TransitBeginsAtDeparture || flight.LoadedPosition.GroundSpeedKnots > 5 ||
                WorldTracking.DistanceMeters(flight.LoadedPosition.Latitude, flight.LoadedPosition.Longitude, Origin.Latitude, Origin.Longitude) > 2778)
                throw new InvalidDataException("Passenger flight identity/state is inconsistent.");
            if (flight.DeliveryProof is {} proof && (!proof.ArrivalPosition.IsOnGround || proof.ArrivalPosition.GroundSpeedKnots > 5 ||
                WorldTracking.DistanceMeters(proof.ArrivalPosition.Latitude, proof.ArrivalPosition.Longitude, Destination.Latitude, Destination.Longitude) > 2778 ||
                flight.OriginDepartedUtc is null || flight.MaximumDistanceFromOriginNauticalMiles < flight.RequiredMaximumDistanceNauticalMiles))
                throw new InvalidDataException("Passenger arrival proof does not qualify at its accepted endpoint.");
        }
        if(ContractPayment is not null&&State==PassengerTransferState.Delivered&&(DisembarkedUtc is null||DisembarkedUtc<Flight!.DeliveryProof!.ReadyUtc))throw new InvalidDataException("Passenger contract lacks its disembarkation time.");
        if(ContractPayment is <=0||IndependentAirframeId==Guid.Empty||ContractPayment is null&&IndependentAirframeId is not null)throw new InvalidDataException("Invalid passenger compensation/access policy.");
        if (State == PassengerTransferState.Delivered && ContractPayment is null)
        {
            if (DisembarkedUtc is null || DisembarkedUtc < Flight!.DeliveryProof!.ReadyUtc || CompletedWage is null ||
                CompletedWage.EnsureValid().EmployerId != EmployerId || CompletedWage.HourlyRate != HourlyRate ||
                CompletedWage.AirborneTicks != Flight.VerifiedAirborneTicks || CompletedWage.FlightId != Flight.Id)
                throw new InvalidDataException("Passenger completion receipt is inconsistent.");
        }
        else if (State!=PassengerTransferState.Delivered && (DisembarkedUtc is not null || CompletedWage is not null) || ContractPayment is not null&&CompletedWage is not null)
            throw new InvalidDataException("Incomplete passenger transfer contains a completion receipt.");
    }
}

public static class PassengerTransferKernel
{
    public static string OfferId(string employerId, string destinationId, DateTimeOffset cycle) =>
        EconomyIds.Derive("passenger-", employerId + "-" + destinationId + "-" + cycle.UtcTicks);
    public static void Validate(EconomyWorld world)
    {
        EconomyValidation.Collection(world.PassengerTransfers, "passenger transfers");
        if (world.PassengerTransfers.Any(x => x is null)) throw new InvalidDataException("Passenger transfer record is missing.");
        EconomyValidation.Unique(world.PassengerTransfers.Select(x => x.Id), "passenger transfer");
        foreach (var t in world.PassengerTransfers)
        {
            t.EnsureValid();
            if(t.ContractPayment is not null&&t.State is PassengerTransferState.Reserved or PassengerTransferState.Boarded or PassengerTransferState.Delivered)
            {
                if(t.IndependentAirframeId is not {} id||!world.IndependentAircraft.Any(a=>a.AirframeId==id&&a.PlayerId==t.PlayerId)||t.AirframeId is {} actual&&actual!=id)
                    throw new InvalidDataException("Freelance passenger airframe commitment is inconsistent.");
            }
            if (t.TransportId is {} transportId)
            {
                var carriage = world.PassengerTransports.SingleOrDefault(x => x.Id == transportId);
                if (carriage is null || carriage.Group.Count != t.PassengerCount || transportId != PassengerTransportKernel.TransportId(t.Id) ||
                    t.State == PassengerTransferState.Boarded && carriage.State is not (PassengerCarriageState.Aboard or PassengerCarriageState.Arrived or PassengerCarriageState.Disembarking or PassengerCarriageState.Disembarked) ||
                    t.State == PassengerTransferState.Delivered && carriage.State != PassengerCarriageState.Disembarked)
                    throw new InvalidDataException("Mission and shared passenger carriage are inconsistent.");
                if (carriage.Payload is {} payload && (payload.Configuration.AircraftTypeId != t.AircraftTypeId ||
                    t.AirframeId is {} airframe && payload.AirframeId != airframe || t.Flight is {} flight && payload.Configuration.Aircraft != flight.Aircraft))
                    throw new InvalidDataException("Mission and passenger payload aircraft differ.");
                if (t.State == PassengerTransferState.Delivered && carriage.Payload is {} receipt &&
                    (receipt.VerifiedUtc < t.Flight!.DeliveryProof!.ReadyUtc || WorldTracking.DistanceMeters(receipt.VerifiedPosition!.Latitude, receipt.VerifiedPosition.Longitude, t.Destination.Latitude, t.Destination.Longitude) > 2778))
                    throw new InvalidDataException("Completed passenger mission lacks its destination payload receipt.");
            }
            if (world.Jobs.Any(x => x.Id == t.Id) || !world.Businesses.Any(x => x.Id == t.EmployerId) ||
                !world.Players.Any(x => x.Id == t.PlayerId && (t.ContractPayment is not null||x.EmployerBusinessId == t.EmployerId)))
                throw new InvalidDataException("Passenger assignment identity/employment is inconsistent.");
            var payments = world.FinancialLedger.Where(x => x.JobId == t.Id).ToArray();
            if (t.State == PassengerTransferState.Delivered)
            {
                if (payments.Length != 1) throw new InvalidDataException("Passenger delivery requires exactly one wage receipt.");
                ValidatePayment(world, t, payments[0]);
            }
            else if (payments.Length != 0) throw new InvalidDataException("Undelivered passengers cannot be paid.");
        }
    }

    public static void ValidatePayment(EconomyWorld world, PassengerTransfer t, FinancialTransaction payment)
    {
        var player = world.Players.Single(x => x.Id == t.PlayerId);
        if(t.ContractPayment is {} fee)
        {
            if(t.State!=PassengerTransferState.Delivered||t.Flight?.DeliveryProof is not {} proof||payment.Kind!=FinancialTransactionKind.PassengerContractPayment||payment.Wage is not null||payment.Amount!=fee||payment.FromEntityId!=t.EmployerId||payment.ToEntityId!=t.PlayerId||payment.EvidenceId!=proof.EvidenceId||payment.OccurredUtc!=proof.ReadyUtc||payment.CurrencyCode!=player.CurrencyCode||payment.Id!=EconomyIds.Derive("passenger-payment-",t.Id))
                throw new InvalidDataException("Passenger contract lacks its single qualified payment.");
            return;
        }
        if (t.State != PassengerTransferState.Delivered || payment.Kind != FinancialTransactionKind.PilotWage || payment.Wage != t.CompletedWage ||
            payment.Id != EconomyIds.Derive("wage-", t.Flight!.Id) || payment.EvidenceId != t.Flight.DeliveryProof!.EvidenceId ||
            payment.SiteId is not null || payment.FromEntityId != t.EmployerId || payment.ToEntityId != t.PlayerId ||
            payment.CurrencyCode != player.CurrencyCode || payment.OccurredUtc != t.Flight.DeliveryProof.ReadyUtc || payment.Amount != t.CompletedWage!.Amount ||
            world.FinancialLedger.Count(x => x.Kind == FinancialTransactionKind.PilotWage && x.Wage?.FlightId == t.Flight.Id) != 1)
            throw new InvalidDataException("Passenger wage audit/payment is inconsistent.");
    }

    public static EconomyTransition Accept(EconomyWorld world, string id, string type, DateTimeOffset utc,Guid? independentAirframe=null)
    {
        world.EnsureValid(); var t = world.PassengerTransfers.Single(x => x.Id == id);
        if (t.State is PassengerTransferState.Reserved or PassengerTransferState.Boarded or PassengerTransferState.Delivered) return new(world, false);
        if (t.State != PassengerTransferState.Offered || utc < t.OfferedUtc || utc >= t.ExpiresUtc || !t.EligibleAircraftTypes.Contains(type))
            throw new InvalidOperationException("Choose an eligible aircraft for an available passenger transfer.");
        if(t.ContractPayment is not null&&(independentAirframe is not {} idAccess||!AircraftMarketKernel.HasAccess(world,idAccess)))throw new InvalidOperationException("Independent aircraft access is required for a freelance passenger commitment.");
        return Replace(world, t with { State = PassengerTransferState.Reserved, AcceptedUtc = utc, AircraftTypeId = type,IndependentAirframeId=independentAirframe });
    }

    public static EconomyTransition Board(EconomyWorld world, string id, FlightAttempt flight, Guid? airframeId = null)
    {
        world.EnsureValid(); var t = world.PassengerTransfers.Single(x => x.Id == id);
        if (t.State == PassengerTransferState.Boarded) return new(world, false);
        if (t.State != PassengerTransferState.Reserved) throw new InvalidOperationException("Reserve the passenger transfer before boarding.");
        if (t.TransportId is {} transport && world.PassengerTransports.Single(x => x.Id == transport) is not { State: PassengerCarriageState.Aboard, Payload: not null })
            throw new InvalidOperationException("Passenger payload has not been verified aboard.");
        if (t.TransportId is {} linked && world.PassengerTransports.Single(x => x.Id == linked).Payload!.AirframeId != airframeId)
            throw new InvalidOperationException("Passenger payload belongs to another airframe.");
        return Replace(world, t with { State = PassengerTransferState.Boarded, Flight = flight, AirframeId = airframeId, BoardingAuthorization = null });
    }

    public static EconomyTransition Complete(EconomyWorld world, string id, DateTimeOffset utc)
    {
        world.EnsureValid(); var t = world.PassengerTransfers.Single(x => x.Id == id);
        if (t.State == PassengerTransferState.Delivered) return new(world, false);
        if (t.State != PassengerTransferState.Boarded || t.Flight?.DeliveryProof is not {} proof || utc < proof.ReadyUtc)
            throw new InvalidOperationException("Passenger disembarkation requires the persisted qualified arrival.");
        if (t.TransportId is {} transport && world.PassengerTransports.Single(x => x.Id == transport) is not { State: PassengerCarriageState.Disembarked, Payload.VerifiedPosition: not null })
            throw new InvalidOperationException("Physical disembarkation has not been confirmed.");
        if (t.TransportId is {} completed)
        {
            var receipt = world.PassengerTransports.Single(x => x.Id == completed).Payload!;
            if (receipt.VerifiedUtc < proof.ReadyUtc || WorldTracking.DistanceMeters(receipt.VerifiedPosition!.Latitude, receipt.VerifiedPosition.Longitude, t.Destination.Latitude, t.Destination.Longitude) > 2778)
                throw new InvalidOperationException("Passenger unloading receipt does not qualify at the destination.");
        }
        var employer = world.Businesses.Single(x => x.Id == t.EmployerId);
        var wage = t.ContractPayment is null?new PilotWage(t.Flight.Id, t.EmployerId, employer.Name, t.Flight.VerifiedAirborneTicks, t.HourlyRate).EnsureValid():null;
        var player = world.Players.Single(x => x.Id == t.PlayerId);
        var payment = new FinancialTransaction(t.ContractPayment is null?EconomyIds.Derive("wage-", t.Flight.Id):EconomyIds.Derive("passenger-payment-",t.Id), t.ContractPayment is null?FinancialTransactionKind.PilotWage:FinancialTransactionKind.PassengerContractPayment, t.Id, proof.EvidenceId,
            t.EmployerId, t.PlayerId, t.ContractPayment??wage!.Amount, player.CurrencyCode, proof.ReadyUtc) { Wage = wage };
        var updated = t with { State = PassengerTransferState.Delivered, DisembarkedUtc = utc, CompletedWage = wage,
            Flight = t.Flight with { State = FlightAttemptState.Delivered, DeliveredUtc = proof.ReadyUtc } };
        var interim = world with { PassengerTransfers = world.PassengerTransfers.Select(x => x.Id == id ? updated : x).ToArray(),
            FinancialLedger = world.FinancialLedger.Append(payment).ToArray() };
        interim=PlayerCompanyKernel.Settle(interim,id,proof.ReadyUtc);
        return new((interim with { Revision = world.Revision + 1, Players = interim.Players.Select(x => x.Id == player.Id
            ? x with { CachedBalance = EconomyLedger.Balance(interim, x.Id, x.CurrencyCode) } : x).ToArray() }).EnsureValid(), true);
    }

    public static EconomyTransition Replace(EconomyWorld world, PassengerTransfer transfer) =>
        new((world with { Revision = world.Revision + 1, PassengerTransfers = world.PassengerTransfers.Select(x => x.Id == transfer.Id ? transfer : x).ToArray() }).EnsureValid(), true);
    public static EconomyTransition CancelReservation(EconomyWorld w,string id,DateTimeOffset utc)
    {
        w.EnsureValid();var t=w.PassengerTransfers.Single(t=>t.Id==id);if(t.State==PassengerTransferState.Cancelled)return new(w,false);
        if(t.State!=PassengerTransferState.Reserved||t.BoardingAuthorization is not null||t.TransportId is {} transport&&w.PassengerTransports.Single(x=>x.Id==transport).Payload is not null)
            throw new InvalidOperationException("Only an unboarded reservation without a physical loading/recovery intent can be cancelled. Resolve physical passenger custody first.");
        return Replace(w,t with {State=PassengerTransferState.Cancelled,CancelledUtc=utc});
    }
}
