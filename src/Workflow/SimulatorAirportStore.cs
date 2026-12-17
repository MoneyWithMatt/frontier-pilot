using System.Text.Json;
using System.Text.Json.Serialization;
using FrontierAirportBuilder.MsfsSdk;

namespace FrontierAirportBuilder.Workflow;

public sealed record SavedSimulatorAirport(SimulatorAirport Airport, DateTimeOffset ObservedUtc, string Source);
public sealed record SavedAirportConflict(string Identifier, string Reason, DateTimeOffset ObservedUtc);
public sealed record SimulatorAirportCache(int SchemaVersion, SimulatorAirportScan Scan, SavedSimulatorAirport[] Routes)
{
    public SavedAirportConflict[] Conflicts { get; init; } = [];
    public string? Problem(string identifier)
    {
        var found = Scan.Airports.Where(x => x.Identifier == identifier).Distinct().ToArray();
        if (found.Length == 0) return Conflicts.FirstOrDefault(c => c.Identifier == identifier)?.Reason ?? "Not found in MSFS airport catalogue";
        if (found.Length != 1) return "Ambiguous identifier in MSFS airport catalogue";
        var original = Routes.SingleOrDefault(x => x.Airport.Identifier == identifier);
        return original is not null && original.Airport != found[0] ? "Airport coordinates changed; investigate before new jobs" : Conflicts.FirstOrDefault(c => c.Identifier == identifier)?.Reason;
    }
}

/// <summary>Separate from personal careers. Completed scans only; first route coordinates remain stable for accepted flights.</summary>
public sealed class SimulatorAirportStore(string root)
{
    private readonly string path = Path.Combine(Path.GetFullPath(root), "simulator-airports.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    private void Safe()
    {
        for (var dir = new DirectoryInfo(Path.GetDirectoryName(path)!); dir is not null; dir = dir.Parent)
            if (dir.Exists && dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Airport cache cannot use filesystem links.");
        if (File.Exists(path) && (new FileInfo(path).Length > 1_000_000 || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))) throw new IOException("Unsafe airport cache preserved.");
    }
    public SimulatorAirportCache? Load()
    {
        Safe();
        if (!File.Exists(path)) return null;
        var data = JsonSerializer.Deserialize<SimulatorAirportCache>(File.ReadAllText(path), Json) ?? throw new IOException("Empty airport cache preserved.");
        Validate(data); return data;
    }
    // 6c03807 extended the research catalogue when writing schema 2. Accept its
    // additional identifiers as history only. Save and job generation still
    // select new facilities exclusively from the current research catalogue.
    private static bool KnownIdentifier(int schema, string? id) =>
        !string.IsNullOrEmpty(id) && (EmployerDestinationCatalogue.Research.Any(r => r.Identifier == id) ||
            schema == 2 && id is "FYAM" or "FYDC" or "FYEA" or "FYGB" or "FYHH" or "FYHI"
                or "FYKN" or "FYKR" or "FYNA" or "FYSO" or "FYWD");

    private static void Validate(SimulatorAirportCache data)
    {
        if (data.SchemaVersion is < 1 or > 2 || data.Conflicts is null ||
            data.Conflicts.Any(c => c is null || c.ObservedUtc == default || string.IsNullOrWhiteSpace(c.Reason) || c.Reason.Length > 400 || !KnownIdentifier(data.SchemaVersion, c.Identifier)) ||
            data.Conflicts.DistinctBy(c => c.Identifier).Count() != data.Conflicts.Length ||
            data.Scan is null || data.Scan.ObservedUtc == default || string.IsNullOrWhiteSpace(data.Scan.Source) ||
            data.Scan.Airports is null || data.Routes is null || data.Routes.Any(x=>x?.Airport is null||x.ObservedUtc==default||string.IsNullOrWhiteSpace(x.Source)) || data.Routes.DistinctBy(x => x.Airport.Identifier).Count() != data.Routes.Length)
            throw new IOException("Unsupported airport cache preserved.");
        foreach (var row in data.Scan.Airports.Concat(data.Routes.Select(x=>x.Airport)))
            if (row is null || !KnownIdentifier(data.SchemaVersion, row.Identifier) ||
                !double.IsFinite(row.Latitude) || !double.IsFinite(row.Longitude) || row.Latitude is < -90 or > 90 || row.Longitude is < -180 or > 180)
                throw new IOException("Invalid airport cache preserved.");
    }
    public SimulatorAirportCache Save(SimulatorAirportScan completeScan)
    {
        Safe();
        using var gate = new Mutex(false, "Local\\FrontierAirportCache-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path.ToUpperInvariant())))[..24]);
        if (!gate.WaitOne(TimeSpan.FromSeconds(10))) throw new IOException("Another airport lookup is being saved.");
        try
        {
            var prior = Load();
            var codes = EmployerDestinationCatalogue.Research.Select(x => x.Identifier).Where(x => x.Length > 0).ToHashSet();
            var scan = completeScan with { Airports = completeScan.Airports.Where(x => codes.Contains(x.Identifier)).Distinct().ToArray() };
            var routes = (prior?.Routes ?? []).Concat(scan.Airports.GroupBy(x => x.Identifier).Where(x => x.Count() == 1).Select(x => new SavedSimulatorAirport(x.Single(),scan.ObservedUtc,scan.Source))).DistinctBy(x => x.Airport.Identifier).ToArray();
            // Preserve the prior branch's latched identity/coordinate warnings across refresh.
            // A clean latest scan cannot silently clear an unresolved historical conflict.
            var conflicts = (prior?.Conflicts ?? []).ToList();
            foreach (var group in scan.Airports.GroupBy(a => a.Identifier))
            {
                var original = prior?.Routes.FirstOrDefault(r => r.Airport.Identifier == group.Key);
                var reason = group.Count() > 1 ? "Ambiguous identifier retained; reconcile before new jobs" :
                    original is not null && original.Airport != group.First() ? "Airport coordinates changed; reconcile before new jobs" : null;
                if (reason is not null && !conflicts.Any(c => c.Identifier == group.Key))
                    conflicts.Add(new(group.Key, reason, scan.ObservedUtc));
            }
            var result = new SimulatorAirportCache(2, scan, routes) { Conflicts = conflicts.ToArray() }; Validate(result);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { JsonSerializer.Serialize(stream, result, Json); stream.Flush(true); }
                File.Move(temp, path, true);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            return result;
        }
        finally { gate.ReleaseMutex(); }
    }
}
