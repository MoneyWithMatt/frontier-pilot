using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

// Position is display-only. The validated avatar never becomes a saved location,
// and the last aircraft observation is not evidence that the pilot is there.
public static class MissionMap
{
    public static ChartPoint? Position(TrackingWorldState? live, AircraftTelemetry? lastKnown)
    {
        if (live?.Player is {} player) return new("On foot", player.Latitude, player.Longitude);
        if (live?.Aircraft is {} aircraft) return new("Live aircraft", aircraft.Latitude, aircraft.Longitude);
        return lastKnown is null ? null : new("Last known aircraft", lastKnown.Latitude, lastKnown.Longitude);
    }

    public static bool SamePlace(ChartPoint? a, ChartPoint? b) =>
        a != null && b != null && a.Latitude == b.Latitude && a.Longitude == b.Longitude;

    // Keep both ends clickable, even when two boards use different names for one field.
    // Active work comes first, then outbound offers before inbound offers.
    public static MissionStop[] Stops(IEnumerable<DeskFlight> flights) =>
        flights.SelectMany(f => new[] { f.From, f.To }.OfType<ChartPoint>()
            .Where(p => p.Latitude is >= -90 and <= 90 && p.Longitude is >= -180 and <= 180)
            .Select(p => (Point:p, Flight:f)))
        .GroupBy(x => (x.Point.Latitude, x.Point.Longitude))
        .Select(group =>
        {
            var point = group.First().Point;
            var choices = group.Select(x => x.Flight).DistinctBy(f => (f.Destination, f.Id))
                .OrderByDescending(f => f.Active).ThenByDescending(f => SamePlace(f.From, point)).ToArray();
            return new MissionStop(point, choices);
        }).ToArray();
}

public sealed record MissionStop(ChartPoint Point, DeskFlight[] Choices);
