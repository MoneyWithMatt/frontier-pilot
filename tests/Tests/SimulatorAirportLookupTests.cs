using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.MsfsSdk;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Tests;

public sealed class SimulatorAirportLookupTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"FrontierAirportLookupTests",Guid.NewGuid().ToString("N"));
    private static readonly DateTimeOffset Now=DateTimeOffset.Parse("2026-10-16T12:00:00Z");
    private static SimulatorAirportScan Scan(params SimulatorAirport[] airports)=>new(Now,"Synthetic test; not live simulator evidence",airports);
    private static SimulatorAirportScan All()=>Scan(EmployerDestinationCatalogue.Research.Where(x=>x.Identifier.Length>0).DistinctBy(x=>x.Identifier).Select((x,i)=>new SimulatorAirport(x.Identifier,-22-i*.01,16)).ToArray());
    private static byte[] Packet(uint number,uint total, string id="FYNG")
    {
        var bytes=new byte[64];
        void U(int offset,uint value)=>BitConverter.GetBytes(value).CopyTo(bytes,offset);
        U(0,64);U(8,18);U(12,700);U(16,1);U(20,number);U(24,total);
        Encoding.ASCII.GetBytes(id).CopyTo(bytes,28);Encoding.ASCII.GetBytes("FY").CopyTo(bytes,37);
        BitConverter.GetBytes(-22.5).CopyTo(bytes,40);BitConverter.GetBytes(16.25).CopyTo(bytes,48);
        return bytes;
    }
    [Fact] public void WorldListRequiresEveryPacketAndUses2024RegionFieldLayout()
    {
        var reader=new AirportListPackets();Assert.False(reader.Add(Packet(1,2)));Assert.True(reader.Add(Packet(0,2,"FYWE")));
        Assert.Equal(-22.5,reader.Airports[0].Latitude);Assert.Equal(16.25,reader.Airports[0].Longitude);
        Assert.Equal("FYNG",reader.Airports[0].Identifier);
    }
    [Fact] public void MalformedDuplicateAndInconsistentPacketsCannotCompleteLookup()
    {
        Assert.Throws<IOException>(()=>new AirportListPackets().Add(Packet(0,1)[..61]));
        Assert.Throws<IOException>(()=>new AirportListPackets().Add(Packet(2,2)));
        var reader=new AirportListPackets();reader.Add(Packet(0,2));Assert.Throws<IOException>(()=>reader.Add(Packet(0,2)));
        reader=new();reader.Add(Packet(0,2));Assert.Throws<IOException>(()=>reader.Add(Packet(1,3)));
    }
    [Fact] public void Live2024TrailingArraySlotIsIgnoredWithoutDroppingPacketCompleteness()
    {
        var bytes=Packet(0,2).Concat(Enumerable.Repeat((byte)255,36)).ToArray();
        BitConverter.GetBytes((uint)bytes.Length).CopyTo(bytes,0);
        var reader=new AirportListPackets();Assert.False(reader.Add(bytes));
        Assert.Single(reader.Airports);Assert.Equal("FYNG",reader.Airports[0].Identifier);
        Assert.True(reader.Add(Packet(1,2,"FYWE")));Assert.Equal(2,reader.Airports.Count);
        // Reproduce the observed first packet's exact dimensions: 1,139 records plus one slot.
        var full=new byte[41068];Packet(0,75).AsSpan(0,28).CopyTo(full);
        BitConverter.GetBytes(41068u).CopyTo(full,0);BitConverter.GetBytes(1139u).CopyTo(full,16);
        for(var i=0;i<1139;i++)Packet(0,1).AsSpan(28,36).CopyTo(full.AsSpan(28+i*36,36));
        reader=new();Assert.False(reader.Add(full));Assert.Equal(1139,reader.Airports.Count);
    }
    [Fact] public void ArbitraryTrailingBytesAndInconsistentDeclaredSizesAreRejected()
    {
        var bytes=Packet(0,1).Concat(new byte[1]).ToArray();BitConverter.GetBytes((uint)bytes.Length).CopyTo(bytes,0);
        Assert.Throws<IOException>(()=>new AirportListPackets().Add(bytes));
        bytes=Packet(0,1);BitConverter.GetBytes(63u).CopyTo(bytes,0);
        Assert.Throws<IOException>(()=>new AirportListPackets().Add(bytes));
    }
    [Theory][InlineData("Missionary")][InlineData("Industrial")][InlineData("Safari")][InlineData("Offshore")]
    public async Task FoundAirportsEnableJobsWithoutManualReviews(string category)
    {
        new SimulatorAirportStore(root).Save(All());var catalogue=new DestinationReviewStore(root).Load();
        Assert.Empty(catalogue.Reviews);
        var employer=CareerCatalogue.Employers.Single(x=>x.Category==category);
        var store=new MemoryEconomyStateStore();var service=new EmployedCargoJobsService(store,utcNow:()=>Now,employer:employer,destinations:catalogue);
        var board=await service.LoadAsync();Assert.NotEmpty(board.Offers);
        var enabled=catalogue.Diagnose(category).Where(x=>x.Enabled).Select(x=>x.Resolved!.StableId).ToHashSet();
        Assert.All(board.Offers,x=>Assert.Contains(x.DestinationLocationId!,enabled));
        Assert.All(catalogue.Diagnose().Where(x=>x.Research.Identifier.Length==0),x=>Assert.False(x.Enabled));
        Assert.Equal("SimConnectAirportCatalogue",catalogue.Resolve(EmployerDestinationCatalogue.Research.First(x=>x.Identifier=="FYNG"))!.VerificationEvidence!.Method);
    }
    [Fact] public void MissingAndAmbiguousAirportsAreFlaggedAndExcluded()
    {
        new SimulatorAirportStore(root).Save(Scan(new("FYWE",-22.6,17),new("FYNG",-22,16),new("FYNG",-21,16)));
        var catalogue=new DestinationReviewStore(root).Load();
        Assert.Contains("Ambiguous",catalogue.Diagnose("Safari").Single(x=>x.Identifier=="FYNG").Recognition);
        Assert.Contains("Not found",catalogue.Diagnose("Industrial").Single(x=>x.Identifier=="FYAR").Recognition);
        Assert.Empty(catalogue.Diagnose().Where(x=>x.Enabled));
        Assert.Empty(CompanyEmployment.Create(CareerCatalogue.Employers.First(),catalogue,Now).Jobs);
    }
    [Fact] public void ChangedAndMissingAirportsRetainAcceptedRouteCoordinates()
    {
        var store=new SimulatorAirportStore(root);store.Save(All());var catalogue=new DestinationReviewStore(root).Load();
        var row=EmployerDestinationCatalogue.Research.First(x=>x.Identifier=="FYNG");var first=catalogue.Resolve(row)!;
        var changed=All();changed=changed with {Airports=changed.Airports.Select(x=>x.Identifier=="FYNG"?x with {Latitude=-20}:x).ToArray()};
        catalogue.ApplySimulatorCache(store.Save(changed));Assert.Equal(first.ApproximateCoordinates,catalogue.Resolve(row)!.ApproximateCoordinates);
        Assert.False(catalogue.Diagnose("Safari").Single(x=>x.Identifier=="FYNG").Enabled);
        catalogue.ApplySimulatorCache(store.Save(Scan()));Assert.NotNull(catalogue.Find(first.StableId));Assert.Empty(catalogue.Diagnose().Where(x=>x.Enabled));
    }
    [Fact] public void PilotReportsRemainAdvisoryAndResetPreservesCache()
    {
        new SimulatorAirportStore(root).Save(All());var reviews=new DestinationReviewStore(root);
        reviews.Save(new("FYNG","Needs scenery","FYNG",null,null,"Synthetic review",Now,[]));
        new CareerStore(root).RequestReset(true);new CareerStore(root).Load();
        Assert.True(reviews.Load().Diagnose("Safari").Single(x=>x.Identifier=="FYNG").Enabled);
        Assert.Contains("Needs scenery",reviews.Load().Diagnose("Safari").Single(x=>x.Identifier=="FYNG").Reason);
        Assert.NotNull(new SimulatorAirportStore(root).Load());
    }
    [Fact] public void CorruptAndFutureCacheIsPreservedInsteadOfOverwritten()
    {
        Directory.CreateDirectory(root);var path=Path.Combine(root,"simulator-airports.json");
        foreach(var value in new[]{"broken","{\"SchemaVersion\":999}"})
        {
            File.WriteAllText(path,value);Assert.ThrowsAny<Exception>(()=>new SimulatorAirportStore(root).Save(All()));Assert.Equal(value,File.ReadAllText(path));
        }
    }
    [Fact] public void LegacySchemaOneWithoutConflictsLoadsWithoutRewriting()
    {
        Directory.CreateDirectory(root);var path=Path.Combine(root,"simulator-airports.json");
        var data=new SimulatorAirportCache(1,All(),[]);
        var json=JsonNode.Parse(JsonSerializer.Serialize(data))!.AsObject();json.Remove("Conflicts");
        File.WriteAllText(path,json.ToJsonString());var before=File.ReadAllBytes(path);
        Assert.Empty(new DestinationReviewStore(root).Load().SimulatorCache!.Conflicts);
        Assert.Equal(before,File.ReadAllBytes(path));
    }
    [Fact] public void ExistingSchemaTwoConflictsLoadThroughCareerStartupAndSurviveRefresh()
    {
        Directory.CreateDirectory(root);var path=Path.Combine(root,"simulator-airports.json");
        var scan=Scan(new("FYWE",-22.6,17),new("FYNG",-22,16));
        var routes=scan.Airports.Select(a=>new SavedSimulatorAirport(a,Now,"Synthetic historical route")).ToArray();
        var conflict=new SavedAirportConflict("FYNG","Facility point conflicts with published geography by over 5 NM; reconcile identity",Now);
        var data=new SimulatorAirportCache(2,scan,routes){Conflicts=[conflict]};
        File.WriteAllText(path,JsonSerializer.Serialize(data));var before=File.ReadAllBytes(path);
        var catalogue=new DestinationReviewStore(root).Load();
        Assert.Equal(conflict,Assert.Single(catalogue.SimulatorCache!.Conflicts));Assert.Equal(before,File.ReadAllBytes(path));
        var destination=catalogue.Diagnose("Safari").Single(d=>d.Identifier=="FYNG");
        Assert.False(destination.Enabled);Assert.Equal(conflict.Reason,destination.Reason);
        var refreshed=new SimulatorAirportStore(root).Save(scan with {ObservedUtc=Now.AddHours(1)});
        Assert.Equal(2,refreshed.SchemaVersion);Assert.Equal(conflict,Assert.Single(refreshed.Conflicts));Assert.Equal(routes,refreshed.Routes);
        Assert.Equal(conflict.Reason,new DestinationReviewStore(root).Load().SimulatorCache!.Problem("FYNG"));
    }
    [Fact]
    public void EarlierExtendedCatalogueLoadsAsHistoryWithoutAddingJobDestinations()
    {
        Directory.CreateDirectory(root);
        var path=Path.Combine(root,"simulator-airports.json");
        string[] historical=["FYAM","FYDC","FYEA","FYGB","FYHH","FYHI","FYKN","FYKR","FYNA","FYSO","FYWD"];
        var scan=Scan(All().Airports.Concat(historical.Select(id=>new SimulatorAirport(id,-22,16))).ToArray());
        var routes=scan.Airports.Select(a=>new SavedSimulatorAirport(a,Now,"Synthetic earlier scan")).ToArray();
        var conflicts=new[]{new SavedAirportConflict("FYWD","Retained historical warning",Now),
            new SavedAirportConflict("FYNG","Retained active warning",Now)};
        var cache=new SimulatorAirportCache(2,scan,routes){Conflicts=conflicts};
        File.WriteAllText(path,JsonSerializer.Serialize(cache));
        var before=File.ReadAllBytes(path);
        var catalogue=new DestinationReviewStore(root).Load();
        Assert.Equal(before,File.ReadAllBytes(path));
        Assert.Equal(scan.Airports,catalogue.SimulatorCache!.Scan.Airports);
        Assert.DoesNotContain(catalogue.Diagnose(),d=>historical.Contains(d.Identifier));
        Assert.DoesNotContain(catalogue.Diagnose(),d=>d.Identifier=="FYNG"&&d.Enabled);
        var refreshed=new SimulatorAirportStore(root).Save(scan with {ObservedUtc=Now.AddHours(1)});
        Assert.DoesNotContain(refreshed.Scan.Airports,a=>historical.Contains(a.Identifier));
        var reloaded=new DestinationReviewStore(root).Load().SimulatorCache!;
        Assert.Equal(routes,reloaded.Routes);
        Assert.Equal(conflicts,reloaded.Conflicts);
    }

    [Theory]
    [InlineData(1,"FYAM",0,true)]
    [InlineData(2,"FAKE",0,true)]
    [InlineData(2,"FAKE",0,false)]
    [InlineData(2,"FYAM",91,true)]
    [InlineData(2,"FYAM",91,false)]
    public void InvalidScanOrHistoricalRouteCannotBeOverwritten(int schema,string id,double latitude,bool inScan)
    {
        Directory.CreateDirectory(root);
        var path=Path.Combine(root,"simulator-airports.json");
        var airport=new SimulatorAirport(id,latitude,16);
        var data=new SimulatorAirportCache(schema,inScan?Scan(airport):All(),
            inScan?[]:[new SavedSimulatorAirport(airport,Now,"Synthetic")]);
        File.WriteAllText(path,JsonSerializer.Serialize(data));
        var before=File.ReadAllBytes(path);
        Assert.Throws<IOException>(()=>new DestinationReviewStore(root).Load());
        Assert.Throws<IOException>(()=>new SimulatorAirportStore(root).Save(All()));
        Assert.Equal(before,File.ReadAllBytes(path));
    }
    [Theory][InlineData("null")][InlineData("duplicate")][InlineData("identifier")][InlineData("reason")][InlineData("timestamp")][InlineData("unknown")][InlineData("future")]
    public void InvalidSchemaTwoOrUnknownMembersNeverOverwriteCache(string issue)
    {
        Directory.CreateDirectory(root);var path=Path.Combine(root,"simulator-airports.json");
        var conflict=new SavedAirportConflict("FYNG","Synthetic identity conflict",Now);
        var json=JsonNode.Parse(JsonSerializer.Serialize(new SimulatorAirportCache(2,All(),[]){Conflicts=[conflict]}))!;
        switch(issue)
        {
            case "null":json["Conflicts"]=null;break;
            case "duplicate":json["Conflicts"]!.AsArray().Add(json["Conflicts"]![0]!.DeepClone());break;
            case "identifier":json["Conflicts"]![0]!["Identifier"]="UNKNOWN";break;
            case "reason":json["Conflicts"]![0]!["Reason"]="";break;
            case "timestamp":json["Conflicts"]![0]!["ObservedUtc"]=DateTimeOffset.MinValue;break;
            case "unknown":json["UnexpectedFutureField"]=true;break;
            case "future":json["SchemaVersion"]=3;break;
        }
        File.WriteAllText(path,json.ToJsonString());var bytes=File.ReadAllBytes(path);
        Assert.ThrowsAny<Exception>(()=>new DestinationReviewStore(root).Load());
        Assert.ThrowsAny<Exception>(()=>new SimulatorAirportStore(root).Save(All()));
        Assert.Equal(bytes,File.ReadAllBytes(path));
    }
    [Theory][InlineData(false)][InlineData(true)]
    public void NewIdentityConflictsRemainLatchedAfterCleanScan(bool ambiguous)
    {
        var store=new SimulatorAirportStore(root);var original=Scan(new SimulatorAirport("FYNG",-22,16));store.Save(original);
        store.Save(ambiguous?Scan(new("FYNG",-22,16),new("FYNG",-21,16)):Scan(new SimulatorAirport("FYNG",-21,16)));
        var refreshed=store.Save(original);
        Assert.Single(refreshed.Conflicts);Assert.Equal(original.Airports.Single(),Assert.Single(refreshed.Routes).Airport);
        Assert.NotNull(refreshed.Problem("FYNG"));
    }
    public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
}
