using System.ComponentModel;
using System.Collections.ObjectModel;
using FrontierAirportBuilder.Core;
namespace FrontierAirportBuilder.Workflow;

public sealed class CompanyDisplay(PlayerCompany company,decimal balance,decimal available)
{
    public PlayerCompany Company {get;private set;}=company;
    public decimal Balance {get;private set;}=balance;
    public decimal Available {get;private set;}=available;
    internal void Update(CompanyDisplay next){Company=next.Company;Balance=next.Balance;Available=next.Available;}
    public string Id=>Company.Id;public string Name=>Company.Name;public string Summary=>$"{Company.Name} · {Company.Kind} · {Company.Base.Name} · treasury {DollarDisplay.Format(Balance)} · available {DollarDisplay.Format(Available)}";public override string ToString()=>Company.Name;}
public sealed record EnterpriseDemand(string Id,string Type,string Customer,PassengerEndpoint Origin,PassengerEndpoint Destination,decimal Gross,string Details)
{public string Route=>Origin.Name+" → "+Destination.Name;public string Revenue=>DollarDisplay.Format(Gross);}
public sealed record EnterpriseTransaction(DateTimeOffset OccurredUtc,FinancialTransactionKind Kind,string FromEntityId,string ToEntityId,decimal Amount);
public sealed class DevelopmentDisplay(AirportDevelopment project,decimal delivered,decimal incoming)
{
    public AirportDevelopment Project {get;private set;}=project;
    public decimal Delivered {get;private set;}=delivered;
    public decimal Incoming {get;private set;}=incoming;
    internal void Update(DevelopmentDisplay next){Project=next.Project;Delivered=next.Delivered;Incoming=next.Incoming;}
    public string Id=>Project.Id;public string Name=>Project.Endpoint.Name;public string Summary=>$"{Name} ({Project.Identifier}) · {(Project.CompletedUtc is not null?"Economic construction complete":Project.FundedUtc is null?"Planned / unfunded":"Funded / awaiting materials")} · works {DollarDisplay.Format(Project.EarthworksCost)} · materials {(Project.CompletedUtc is not null?Project.RequiredKilograms:Delivered):0.##}/{Project.RequiredKilograms:0.##} kg{(Project.CompletedUtc is not null?" consumed":"")}, incoming {Incoming:0.##} kg. Scenery compilation/installation is separate.";public override string ToString()=>Name;}

public sealed class EnterpriseViewModel : INotifyPropertyChanged
{
    private readonly EnterpriseService service;private readonly Func<Task> refreshGameplay;private bool busy;
    public EnterpriseViewModel(EnterpriseService service,Func<Task> refreshGameplay)
    {
        this.service=service;this.refreshGameplay=refreshGameplay;
        RefreshCommand=Command(()=>Task.CompletedTask);
        CreateCompanyCommand=Command(()=>service.Create(CompanyName,CompanyKind,Base??throw new InvalidOperationException("Choose a base airport."),Number(InitialFunding)));
        DepositCommand=Command(()=>service.Transfer(CompanyId,Number(TransferAmount),true));WithdrawalCommand=Command(()=>service.Transfer(CompanyId,Number(TransferAmount),false));
        RouteCommand=Command(()=>service.Route(CompanyId,Origin??throw new InvalidOperationException("Choose an origin."),Destination??throw new InvalidOperationException("Choose a destination.")));
        PostCommand=Command(async()=>{var d=SelectedDemand??throw new InvalidOperationException("Choose existing customer demand.");if(SelectedCompany?.Company.Kind==PlayerCompanyKind.Airline)await service.Route(CompanyId,d.Origin,d.Destination);await service.Post(CompanyId,d.Id,Number(PilotPayment));});
        PassengerRequestCommand=Command(()=>service.RequestPassengers(CompanyId,Origin??throw new InvalidOperationException("Choose origin."),Destination??throw new InvalidOperationException("Choose destination."),Count(PassengerCount),Number(CustomerBudget),TravelPurpose));
        PlanCommand=Command(()=>service.Plan(SelectedAirport?.Id??throw new InvalidOperationException("Save and select a surveyed runway plan.")));
        FundCommand=Command(()=>service.Fund(DevelopmentId));GroundCommand=Command(()=>service.Order(DevelopmentId,Number(MaterialQuantity),true,null,1));
        AirCommand=Command(()=>service.Order(DevelopmentId,Number(MaterialQuantity),false,MaterialOrigin?.Id,Number(MaterialPilotPayment)));CompleteCommand=Command(()=>service.Complete(DevelopmentId));
        RegisterAirportCommand=Command(()=>service.RegisterAirport(AirportIdentifier,AirportName,Coordinate(AirportLatitude),Coordinate(AirportLongitude)));
        AttachOperationCommand=Command(()=>service.Mutate(w=>PlayerCompanyKernel.AttachOperation(w,SelectedResourceOperation?.Id??throw new InvalidOperationException("Choose a prospecting operation."),CompanyId)));
        PersonalFinanceCommand=new(()=>{showPersonalFinance=true;Notify();},()=>!busy);commands.Add(PersonalFinanceCommand);
    }
    private string CompanyId=>SelectedCompany?.Id??throw new InvalidOperationException("Choose a company.");
    private string DevelopmentId=>SelectedDevelopment?.Id??throw new InvalidOperationException("Choose a construction project.");
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Status {get;private set;}="Start a company at any known airport, or save a surveyed site and develop its runway. Employment and independent flying remain available.";
    public string PersonalBalance=>service.World?.Players.SingleOrDefault(p=>p.Id==EmployedCargoPrototype.PlayerId) is {} p?"Personal funds: "+DollarDisplay.Format(p.CachedBalance):"Start a career first.";
    public string CompanyName {get;set;}="My Aviation Company";
    public PlayerCompanyKind CompanyKind {get;set;}=PlayerCompanyKind.Airline;
    public IReadOnlyList<PlayerCompanyKind> CompanyKinds {get;}=Enum.GetValues<PlayerCompanyKind>();
    public string InitialFunding {get;set;}="1000";
    public string TransferAmount {get;set;}="500";
    public string PilotPayment {get;set;}="200";
    public string CustomerBudget {get;set;}="250";
    public string PassengerCount {get;set;}="2";
    public string TravelPurpose {get;set;}="Company personnel / customer journey";
    public string MaterialQuantity {get;set;}="10";
    public string MaterialPilotPayment {get;set;}="100";
    public string AirportIdentifier {get;set;}="";
    public string AirportName {get;set;}="";
    public string AirportLatitude {get;set;}="";
    public string AirportLongitude {get;set;}="";
    public ObservableCollection<CompanyDisplay> Companies {get;}=[];
    public IReadOnlyList<PassengerEndpoint> Endpoints {get;private set;}=[];
    public IReadOnlyList<EnterpriseDemand> Demand {get;private set;}=[];
    public IReadOnlyList<SavedAirport> Airports=>service.Airports;
    public ObservableCollection<DevelopmentDisplay> Developments {get;}=[];
    public PassengerEndpoint? Base {get;set;}
    public PassengerEndpoint? Origin {get;set;}
    public PassengerEndpoint? Destination {get;set;}
    public PassengerEndpoint? MaterialOrigin {get;set;}
    public SavedAirport? SelectedAirport {get;set;}
    private CompanyDisplay? selectedCompany;
    private bool showPersonalFinance;
    public CompanyDisplay? SelectedCompany {get=>selectedCompany;set{if(value is null||ReferenceEquals(selectedCompany,value))return;selectedCompany=value;showPersonalFinance=false;Notify();}}
    public string? SelectedCompanyId {get=>selectedCompany?.Id;set{if(value is not null&&Companies.FirstOrDefault(c=>c.Id==value) is {} c)SelectedCompany=c;}}
    private DevelopmentDisplay? selectedDevelopment;
    public DevelopmentDisplay? SelectedDevelopment {get=>selectedDevelopment;set{if(value is null||ReferenceEquals(selectedDevelopment,value))return;selectedDevelopment=value;Notify();}}
    public string? SelectedDevelopmentId {get=>selectedDevelopment?.Id;set{if(value is not null&&Developments.FirstOrDefault(d=>d.Id==value) is {} d)SelectedDevelopment=d;}}
    public IReadOnlyList<EconomicOperation> ResourceOperations=>service.World?.Operations??[];
    public EconomicOperation? SelectedResourceOperation {get;set;}
    public ActionCommand AttachOperationCommand {get;}
    private EnterpriseDemand? selectedDemand;
    public EnterpriseDemand? SelectedDemand {get=>selectedDemand;set{selectedDemand=value;if(value is not null){Origin=value.Origin;Destination=value.Destination;PilotPayment=decimal.Round(value.Gross*new EnterprisePolicy().DefaultPilotShare,2).ToString(System.Globalization.CultureInfo.CurrentCulture);}Notify();}}
    public IReadOnlyList<EnterpriseTransaction> Transactions
    {
        get
        {
            if(service.World is not {} w)return [];
            var id=showPersonalFinance?EmployedCargoPrototype.PlayerId:SelectedCompany?.Id??EmployedCargoPrototype.PlayerId;
            string Label(string entity)=>entity==EmployedCargoPrototype.PlayerId?"Personal account":w.Businesses.SingleOrDefault(b=>b.Id==entity)?.Name??entity;
            return w.FinancialLedger.Where(t=>t.FromEntityId==id||t.ToEntityId==id).OrderByDescending(t=>t.OccurredUtc).Take(100).Select(t=>new EnterpriseTransaction(t.OccurredUtc,t.Kind,Label(t.FromEntityId),Label(t.ToEntityId),t.Amount)).ToArray();
        }
    }
    public ActionCommand PersonalFinanceCommand {get;}
    public string CompanyOverview
    {
        get
        {
            if(showPersonalFinance)return PersonalBalance+" · personal wages, tips, rentals, purchases and company capital transfers. Select a company to return to its treasury.";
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
            var companyRows=w.PlayerCompanies.Select(c=>new CompanyDisplay(c,PlayerCompanyKernel.Balance(w,c.Id),PlayerLogisticsKernel.AvailableFunds(w,c.Id,EmployedCargoPrototype.Currency))).ToArray();
            foreach(var old in Companies.Where(c=>!companyRows.Any(n=>n.Id==c.Id)).ToArray())Companies.Remove(old);
            foreach(var row in companyRows){if(Companies.FirstOrDefault(c=>c.Id==row.Id) is {} existing)existing.Update(row);else Companies.Add(row);}
            SelectedCompany=Companies.FirstOrDefault(c=>c.Id==company)??Companies.FirstOrDefault();
            Endpoints=service.Endpoints;Base??=Endpoints.FirstOrDefault();Origin??=Endpoints.FirstOrDefault();Destination??=Endpoints.Skip(1).FirstOrDefault();MaterialOrigin??=Endpoints.FirstOrDefault(e=>e.Id==EmployedCargoPrototype.ErosId);SelectedAirport??=Airports.FirstOrDefault();
            Demand=service.CargoDemand.Select(j=>new EnterpriseDemand(j.JobId,"Cargo",j.Employer,new(j.OriginLocationId!,j.Origin,j.OriginLatitude!.Value,j.OriginLongitude!.Value),new(j.DestinationLocationId!,j.Destination,j.DestinationLatitude!.Value,j.DestinationLongitude!.Value),w.Requirements.Single(r=>r.Id==w.Jobs.Single(x=>x.Id==j.JobId).RequirementId).PaymentAmount,j.Cargo))
                .Concat(service.PassengerDemand.Select(t=>new EnterpriseDemand(t.Id,"Passengers",w.Businesses.Single(b=>b.Id==t.EmployerId).Name,t.Origin,t.Destination,t.ContractPayment!.Value,t.People))).Where(d=>!w.CompanyServices.Any(s=>s.JobId==d.Id)).ToArray();
            var developmentRows=w.AirportDevelopments.GroupBy(d=>d.AirportId).Select(g=>g.Last()).Select(d=>new DevelopmentDisplay(d,w.Inventories.Single(i=>i.LocationId==d.Endpoint.Id&&i.ResourceId==EmployedCargoPrototype.ResourceId).AvailableQuantity,w.ConstructionOrders.Where(o=>o.DevelopmentId==d.Id&&o.CancelledUtc is null&&o.DeliveredUtc is null&&(o.JobId is null||w.Jobs.Single(j=>j.Id==o.JobId).State is EconomyJobState.Offered or EconomyJobState.Accepted)).Sum(o=>o.Kilograms-(o.JobId is null?0:w.Shipments.SingleOrDefault(s=>s.JobId==o.JobId)?.DeliveredQuantity??0)))).ToArray();
            foreach(var old in Developments.Where(d=>!developmentRows.Any(n=>n.Id==d.Id)).ToArray())Developments.Remove(old);
            foreach(var row in developmentRows){if(Developments.FirstOrDefault(d=>d.Id==row.Id) is {} existing)existing.Update(row);else Developments.Add(row);}
            SelectedDevelopment=Developments.FirstOrDefault(d=>d.Id==development)??Developments.FirstOrDefault();
            Status="Saved. Company accounts and commitments are separate from personal cash. Routes describe services; only existing funded demand can earn airline revenue. Economic construction, compiled scenery and installed scenery remain separate.";
        }
        catch(Exception e){Status=e.Message;}
        finally{busy=false;Notify();}
    }
    private static decimal Number(string text)=>decimal.TryParse(text,System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.CurrentCulture,out var value)?value:throw new InvalidOperationException("Enter a valid numeric amount before committing this transaction.");
    private static double Coordinate(string text)=>double.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.CurrentCulture,out var value)&&double.IsFinite(value)?value:throw new InvalidOperationException("Enter both declared airport coordinates explicitly.");
    private static int Count(string text)=>int.TryParse(text,out var value)?value:throw new InvalidOperationException("Enter a whole passenger count.");
    public void Notify(){PropertyChanged?.Invoke(this,new(null));foreach(var c in commands)c.Refresh();}
}
