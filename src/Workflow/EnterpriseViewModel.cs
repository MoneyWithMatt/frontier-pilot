using System.ComponentModel;
using FrontierAirportBuilder.Core;
namespace FrontierAirportBuilder.Workflow;

public sealed record CompanyDisplay(PlayerCompany Company,decimal Balance,decimal Available)
{public string Id=>Company.Id;public string Name=>Company.Name;public string Summary=>$"{Company.Name} · {Company.Kind} · {Company.Base.Name} · treasury {DollarDisplay.Format(Balance)} · available {DollarDisplay.Format(Available)}";public override string ToString()=>Company.Name;}
public sealed record EnterpriseDemand(string Id,string Type,string Customer,PassengerEndpoint Origin,PassengerEndpoint Destination,decimal Gross,string Details)
{public string Route=>Origin.Name+" → "+Destination.Name;public string Revenue=>DollarDisplay.Format(Gross);}
public sealed record DevelopmentDisplay(AirportDevelopment Project,decimal Delivered,decimal Incoming)
{public string Id=>Project.Id;public string Name=>Project.Endpoint.Name;public string Summary=>$"{Name} ({Project.Identifier}) · {(Project.CompletedUtc is not null?"Economic construction complete":Project.FundedUtc is null?"Planned / unfunded":"Funded / awaiting materials")} · works {DollarDisplay.Format(Project.EarthworksCost)} · materials {Delivered:0.##}/{Project.RequiredKilograms:0.##} kg, incoming {Incoming:0.##} kg. Scenery compilation/installation is separate.";public override string ToString()=>Name;}

public sealed class EnterpriseViewModel : INotifyPropertyChanged
{
    private readonly EnterpriseService service;private readonly Func<Task> refreshGameplay;private bool busy;
    public EnterpriseViewModel(EnterpriseService service,Func<Task> refreshGameplay)
    {
        this.service=service;this.refreshGameplay=refreshGameplay;
        RefreshCommand=Command(()=>Task.CompletedTask);
        CreateCompanyCommand=Command(()=>service.Create(CompanyName,CompanyKind,Base??throw new InvalidOperationException("Choose a base airport."),InitialFunding));
        DepositCommand=Command(()=>service.Transfer(CompanyId,TransferAmount,true));WithdrawalCommand=Command(()=>service.Transfer(CompanyId,TransferAmount,false));
        RouteCommand=Command(()=>service.Route(CompanyId,Origin??throw new InvalidOperationException("Choose an origin."),Destination??throw new InvalidOperationException("Choose a destination.")));
        PostCommand=Command(async()=>{var d=SelectedDemand??throw new InvalidOperationException("Choose existing customer demand.");if(SelectedCompany?.Company.Kind==PlayerCompanyKind.Airline)await service.Route(CompanyId,d.Origin,d.Destination);await service.Post(CompanyId,d.Id,PilotPayment);});
        PassengerRequestCommand=Command(()=>service.RequestPassengers(CompanyId,Origin??throw new InvalidOperationException("Choose origin."),Destination??throw new InvalidOperationException("Choose destination."),PassengerCount,CustomerBudget,TravelPurpose));
        PlanCommand=Command(()=>service.Plan(SelectedAirport?.Id??throw new InvalidOperationException("Save and select a surveyed runway plan.")));
        FundCommand=Command(()=>service.Fund(DevelopmentId));GroundCommand=Command(()=>service.Order(DevelopmentId,MaterialQuantity,true,null,MaterialPilotPayment));
        AirCommand=Command(()=>service.Order(DevelopmentId,MaterialQuantity,false,MaterialOrigin?.Id,MaterialPilotPayment));CompleteCommand=Command(()=>service.Complete(DevelopmentId));
        RegisterAirportCommand=Command(()=>service.RegisterAirport(AirportIdentifier,AirportName,AirportLatitude,AirportLongitude));
    }
    private string CompanyId=>SelectedCompany?.Id??throw new InvalidOperationException("Choose a company.");
    private string DevelopmentId=>SelectedDevelopment?.Id??throw new InvalidOperationException("Choose a construction project.");
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Status {get;private set;}="Start a company at any known airport, or save a surveyed site and develop its runway. Employment and independent flying remain available.";
    public string PersonalBalance=>service.World?.Players.SingleOrDefault(p=>p.Id==EmployedCargoPrototype.PlayerId) is {} p?"Personal funds: "+DollarDisplay.Format(p.CachedBalance):"Start a career first.";
    public string CompanyName {get;set;}="My Aviation Company";
    public PlayerCompanyKind CompanyKind {get;set;}=PlayerCompanyKind.Airline;
    public IReadOnlyList<PlayerCompanyKind> CompanyKinds {get;}=Enum.GetValues<PlayerCompanyKind>();
    public decimal InitialFunding {get;set;}=1000;
    public decimal TransferAmount {get;set;}=500;
    public decimal PilotPayment {get;set;}=200;
    public decimal CustomerBudget {get;set;}=250;
    public int PassengerCount {get;set;}=2;
    public string TravelPurpose {get;set;}="Company personnel / customer journey";
    public decimal MaterialQuantity {get;set;}=10;
    public decimal MaterialPilotPayment {get;set;}=100;
    public string AirportIdentifier {get;set;}="";
    public string AirportName {get;set;}="";
    public double AirportLatitude {get;set;}
    public double AirportLongitude {get;set;}
    public IReadOnlyList<CompanyDisplay> Companies {get;private set;}=[];
    public IReadOnlyList<PassengerEndpoint> Endpoints {get;private set;}=[];
    public IReadOnlyList<EnterpriseDemand> Demand {get;private set;}=[];
    public IReadOnlyList<SavedAirport> Airports=>service.Airports;
    public IReadOnlyList<DevelopmentDisplay> Developments {get;private set;}=[];
    public PassengerEndpoint? Base {get;set;}
    public PassengerEndpoint? Origin {get;set;}
    public PassengerEndpoint? Destination {get;set;}
    public PassengerEndpoint? MaterialOrigin {get;set;}
    public SavedAirport? SelectedAirport {get;set;}
    public CompanyDisplay? SelectedCompany {get;set;}
    public DevelopmentDisplay? SelectedDevelopment {get;set;}
    private EnterpriseDemand? selectedDemand;
    public EnterpriseDemand? SelectedDemand {get=>selectedDemand;set{selectedDemand=value;if(value is not null){Origin=value.Origin;Destination=value.Destination;PilotPayment=decimal.Round(value.Gross*new EnterprisePolicy().DefaultPilotShare,2);}Notify();}}
    public IReadOnlyList<FinancialTransaction> Transactions=>service.World?.FinancialLedger.Where(t=>SelectedCompany is {} c&&(t.FromEntityId==c.Id||t.ToEntityId==c.Id)).OrderByDescending(t=>t.OccurredUtc).Take(100).ToArray()??[];
    public string CompanyOverview
    {
        get
        {
            if(SelectedCompany is not {} c||service.World is not {} w)return "Choose a company to inspect its treasury, fleet, services and resource operations.";
            var owned=w.IndependentAircraft.Where(a=>a.CompanyId==c.Id).Select(a=>w.AircraftListings.Single(l=>l.Id==a.ListingId).Model);
            var services=w.CompanyServices.Where(s=>s.CompanyId==c.Id).ToArray();
            var operations=w.Operations.Where(o=>o.CompanyId==c.Id).Select(o=>w.Sites.Single(s=>s.Id==o.SiteId)).ToArray();
            var resources=operations.SelectMany(s=>w.Inventories.Where(i=>i.LocationId==s.LocationId).Select(i=>$"{s.Name}: {w.Resources.Single(r=>r.Id==i.ResourceId).Name} {i.AvailableQuantity:0.##}"));
            return c.Summary+"\nFleet: "+string.Join(", ",owned.DefaultIfEmpty("None; use Aircraft Market and select this company's purchase funding."))+"\nRoutes: "+w.CompanyRoutes.Count(r=>r.CompanyId==c.Id)+" · services posted: "+services.Length+" · completed: "+services.Count(s=>s.SettledUtc is not null)+"\n"+string.Join("\n",resources)+"\nCompany services use existing customers' jobs. Passenger requests below spend this company's cash; they do not create external revenue. Resource operations use Operations to post funded imports/exports.";
        }
    }
    public string ConstructionOverview=>SelectedDevelopment?.Summary??"Save a surveyed runway plan in My Sites first. Basic dirt/grass works cost less than paved/large infrastructure. Ground material delivery avoids needing a completed runway before work can start.";
    public ActionCommand RefreshCommand {get;}public ActionCommand CreateCompanyCommand {get;}public ActionCommand DepositCommand {get;}public ActionCommand WithdrawalCommand {get;}public ActionCommand RouteCommand {get;}public ActionCommand PostCommand {get;}public ActionCommand PassengerRequestCommand {get;}public ActionCommand PlanCommand {get;}public ActionCommand FundCommand {get;}public ActionCommand GroundCommand {get;}public ActionCommand AirCommand {get;}public ActionCommand CompleteCommand {get;}public ActionCommand RegisterAirportCommand {get;}
    public Task RefreshAsync()=>Run(()=>Task.CompletedTask,false);
    private readonly List<ActionCommand> commands=[];
    private ActionCommand Command(Func<Task> action){var c=new ActionCommand(()=>_=Run(action,true),()=>!busy);commands.Add(c);return c;}
    private async Task Run(Func<Task> action,bool refresh)
    {
        if(busy)return;busy=true;Notify();
        try
        {
            await action();if(refresh)await refreshGameplay();await service.RefreshAsync();
            var w=service.World;if(w is null)return;
            var company=SelectedCompany?.Id;var development=SelectedDevelopment?.Id;
            Companies=w.PlayerCompanies.Select(c=>new CompanyDisplay(c,PlayerCompanyKernel.Balance(w,c.Id),PlayerLogisticsKernel.AvailableFunds(w,c.Id,EmployedCargoPrototype.Currency))).ToArray();
            SelectedCompany=Companies.FirstOrDefault(c=>c.Id==company)??Companies.FirstOrDefault();
            Endpoints=service.Endpoints;Base??=Endpoints.FirstOrDefault();Origin??=Endpoints.FirstOrDefault();Destination??=Endpoints.Skip(1).FirstOrDefault();MaterialOrigin??=Endpoints.FirstOrDefault(e=>e.Id==EmployedCargoPrototype.ErosId);SelectedAirport??=Airports.FirstOrDefault();
            Demand=service.CargoDemand.Select(j=>new EnterpriseDemand(j.JobId,"Cargo",j.Employer,new(j.OriginLocationId!,j.Origin,j.OriginLatitude!.Value,j.OriginLongitude!.Value),new(j.DestinationLocationId!,j.Destination,j.DestinationLatitude!.Value,j.DestinationLongitude!.Value),w.Requirements.Single(r=>r.Id==w.Jobs.Single(x=>x.Id==j.JobId).RequirementId).PaymentAmount,j.Cargo))
                .Concat(service.PassengerDemand.Select(t=>new EnterpriseDemand(t.Id,"Passengers",w.Businesses.Single(b=>b.Id==t.EmployerId).Name,t.Origin,t.Destination,t.ContractPayment!.Value,t.People))).Where(d=>!w.CompanyServices.Any(s=>s.JobId==d.Id)).ToArray();
            Developments=w.AirportDevelopments.Select(d=>new DevelopmentDisplay(d,w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id&&i.ResourceId==EmployedCargoPrototype.ResourceId).AvailableQuantity,w.ConstructionOrders.Where(o=>o.DevelopmentId==d.Id&&o.CancelledUtc is null&&o.DeliveredUtc is null&&(o.JobId is null||w.Jobs.Single(j=>j.Id==o.JobId).State is EconomyJobState.Offered or EconomyJobState.Accepted)).Sum(o=>o.Kilograms-(o.JobId is null?0:w.Shipments.SingleOrDefault(s=>s.JobId==o.JobId)?.DeliveredQuantity??0)))).ToArray();
            SelectedDevelopment=Developments.FirstOrDefault(d=>d.Id==development)??Developments.FirstOrDefault();
            Status="Saved. Company accounts and commitments are separate from personal cash. Routes describe services; only existing funded demand can earn airline revenue. Economic construction, compiled scenery and installed scenery remain separate.";
        }
        catch(Exception e){Status=e.Message;}
        finally{busy=false;Notify();}
    }
    public void Notify(){PropertyChanged?.Invoke(this,new(null));foreach(var c in commands)c.Refresh();}
}
