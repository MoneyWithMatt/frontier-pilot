using System.ComponentModel;
using FrontierAirportBuilder.Core;

namespace FrontierAirportBuilder.Workflow;

public sealed record MarketListingRow(AircraftMarketListing Listing, bool Available)
{
    public string Model=>Listing.Model;
    public string Variant=>Listing.TypeId;
    public string Offer=>Listing.Kind.ToString();
    public string Price=>Listing.Kind==AircraftOfferKind.Rental?DollarDisplay.Format(Listing.HourlyRate)+" / validated airborne hour":DollarDisplay.Format(Listing.Price);
    public string Hours=>Listing.InitialHours.ToString("0");
    public string Condition=>(Listing.Condition*100).ToString("0")+"% (game estimate)";
    public string Capacity=>$"{Listing.CargoBudget} kg game dispatch budget · passenger seats unverified";
    public string Status=>!Listing.Enabled?"Coming Soon":Available?"Available · installation unverified":"Acquired / historical listing";
}
public sealed record AircraftAccessRow(IndependentAircraft Access,AircraftMarketListing Listing,bool Committed=false,double ObservedSeconds=0)
{
    public Guid Id=>Access.AirframeId;
    public string Model=>Listing.Model;
    public string Ownership=>Access.Rental?"Dealer owned · rental access":"Personally owned";
    public string Hours=>$"{Listing.InitialHours:0} listing hours + {ObservedSeconds/3600:0.00} observed since acquisition";
    public string Condition=>$"{Listing.Condition*100:0}% listing estimate; actual components in Fleet";
    public string Status=>Access.ReturnedUtc is not null?"Returned":Access.Debt>0?"Rental payment outstanding":Committed?"Active commitment":"Independent access";
    public string Costs=>Access.Rental?$"{DollarDisplay.Format(Access.HourlyRate)}/hr · deposit {DollarDisplay.Format(Access.Deposit)} · accrued {DollarDisplay.Format(Access.Accrued)} · unpaid {DollarDisplay.Format(Access.Debt)}":"Purchase paid";
}

public sealed class AlphaProgressionViewModel : INotifyPropertyChanged
{
    public PassengerTransfersViewModel? PassengerJobs {get;set;}
    public OffshoreMissionsViewModel? ObservationJobs {get;set;}
    public IReadOnlyList<PlayerCompany> PurchasingCompanies=>market.World?.PlayerCompanies??[];
    private PlayerCompany? purchasingCompany;
    public PlayerCompany? PurchasingCompany {get=>purchasingCompany;set{purchasingCompany=value;PropertyChanged?.Invoke(this,new(nameof(PurchasingCompany)));}}
    private readonly AircraftMarketService market;
    private readonly FreelanceJobsService jobs;
    private readonly AircraftFleetViewModel fleet;
    private readonly Func<Task> refreshJobs;
    private bool busy;
    private string status="Earn wages in Jobs, then rent your first aircraft here. Employment continues alongside freelance flying.";
    public AlphaProgressionViewModel(AircraftMarketService market,FreelanceJobsService jobs,AircraftFleetViewModel fleet,Func<Task> refreshJobs)
    {
        this.market=market;this.jobs=jobs;this.fleet=fleet;this.refreshJobs=refreshJobs;
        RefreshCommand=new(()=>_=RefreshAsync(),()=>!busy);
        AcquireCommand=new(()=>_=Run(async()=>{await market.AcquireAsync(SelectedListing!.Listing.Id,companyId:PurchasingCompany?.Id);await refreshJobs();}),()=>!busy&&SelectedListing is {Available:true,Listing.Enabled:true});
        ReturnCommand=new(()=>_=Run(()=>market.ReturnAsync(SelectedAccess!.Id)),()=>!busy&&SelectedAccess is {Access.Rental:true,Access.ReturnedUtc:null});
        AcceptCommand=new(()=>_=Run(async()=>{await market.RefreshAsync();await jobs.AcceptAsync(SelectedOffer!.JobId);await refreshJobs();}),()=>!busy&&CanFreelance&&SelectedOffer is not null);
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ActionCommand RefreshCommand {get;}
    public ActionCommand AcquireCommand {get;}
    public ActionCommand ReturnCommand {get;}
    public ActionCommand AcceptCommand {get;}
    public IReadOnlyList<MarketListingRow> Listings {get;private set;}=[];
    public IReadOnlyList<AircraftAccessRow> Access {get;private set;}=[];
    public IReadOnlyList<CargoJobDisplay> Offers {get;private set;}=[];
    public bool CanFreelance=>market.World is {} w&&w.IndependentAircraft.Any(a=>AircraftMarketKernel.HasAccess(w,a.AirframeId));
    public bool CanOpenFreelance=>CanFreelance||market.World is {} w&&(w.Jobs.Any(j=>j.IndependentAirframeId is not null&&j.State==EconomyJobState.Accepted)||w.PassengerTransfers.Any(t=>t.ContractPayment is not null&&t.State is PassengerTransferState.Reserved or PassengerTransferState.Boarded)||w.OffshoreMissions.Any(m=>m.ContractPayment is not null&&m.Active));
    public string AccessGuidance=>CanFreelance?"Freelance unlocked. Select an independent aircraft in Aircraft / Fleet, accept a compatible offer, then use the existing cargo manifest to load and fly it.":"Freelance locked: buy or rent an aircraft in Aircraft Market. Employer aircraft provide employment access only. Outstanding rental charges must be settled before new freelance commitments.";
    public string Balance=>market.World?.Players.SingleOrDefault(p=>p.Id==EmployedCargoPrototype.PlayerId) is {} p?"Balance: "+DollarDisplay.Format(p.CachedBalance):"Start a career to open the market.";
    public string Agreement=>$"Rental agreement: {DollarDisplay.Format(market.Policy.EntryDeposit)} deposit, applied to actual validated airborne hours at the listing's rate. Unused deposit is refunded on return. No flat flight charge. Hours come from the existing physical-fleet observer; paused/invalid intervals do not qualify. Additional charges use available cash; unpaid debt blocks new work and return. Finish all commitments and land before returning. Select and explicitly bind the acquired GUID in Aircraft / Fleet; a market acquisition never installs or moves an MSFS aircraft.";
    public string Status=>status;
    private MarketListingRow? selectedListing;
    public MarketListingRow? SelectedListing {get=>selectedListing;set{if(selectedListing==value)return;selectedListing=value;PropertyChanged?.Invoke(this,new(nameof(SelectedListing)));PropertyChanged?.Invoke(this,new(nameof(ListingDetails)));AcquireCommand.Refresh();}}
    public string ListingDetails=>SelectedListing?.Listing.Limitations??"Select an aircraft to review its capabilities and limitations.";
    private AircraftAccessRow? selectedAccess;
    public AircraftAccessRow? SelectedAccess {get=>selectedAccess;set{if(selectedAccess==value)return;selectedAccess=value;PropertyChanged?.Invoke(this,new(nameof(SelectedAccess)));ReturnCommand.Refresh();}}
    private CargoJobDisplay? selectedOffer;
    public CargoJobDisplay? SelectedOffer {get=>selectedOffer;set{if(selectedOffer==value)return;selectedOffer=value;PropertyChanged?.Invoke(this,new(nameof(SelectedOffer)));PropertyChanged?.Invoke(this,new(nameof(OfferDetails)));AcceptCommand.Refresh();}}
    public string OfferDetails
    {
        get
        {
            if(SelectedOffer is not {} job)return "Select an offer. Cargo, company logistics and regional career demand share the existing mission system. Passenger and platform work remain in their capability-gated career workflows.";
            var miles=job.OriginLatitude is {} a&&job.OriginLongitude is {} b&&job.DestinationLatitude is {} c&&job.DestinationLongitude is {} d?Geodesy.Inverse(new(a,b),new(c,d)).DistanceMeters/1852:0;
            var hours=miles/120;
            var rate=market.World?.IndependentAircraft.SingleOrDefault(x=>x.AirframeId==fleet.Selected?.Id&&x.ReturnedUtc is null)?.HourlyRate??0;
            var rental=market.World?.IndependentAircraft.Any(x=>x.AirframeId==fleet.Selected?.Id&&x.Rental&&x.ReturnedUtc is null)==true?(decimal)hours*rate:0;
            return $"{job.CustomerPurpose}\n{job.KnownDestinationInformation}\nPlanning at 120 kt: {hours*60:0} min · rental {DollarDisplay.Format(rental)} · net {DollarDisplay.Format(job.PaymentAmount-rental)}. Actual route/time may differ. Fuel/other MSFS operating costs are not charged by Frontier. Runway suitability is your decision; unverified scenery is not accepted scenery.\nUse Jobs / accepted cargo and Aircraft / cargo manifest for loading, flight and delivery. Payment follows existing tracker proof and physical unload.";
        }
    }
    public Task RefreshAsync()=>Run(()=>Task.CompletedTask);
    private async Task Run(Func<Task> action)
    {
        if(busy)return;busy=true;Notify();
        try
        {
            await action();await market.RefreshAsync();
            if(market.World is not null)Offers=(await jobs.LoadAsync()).Offers;
            Listings=market.World?.AircraftListings.Select(l=>new MarketListingRow(l,!market.World.IndependentAircraft.Any(a=>a.ListingId==l.Id))).ToArray()??[];
            Access=market.World?.IndependentAircraft.Select(a=>new AircraftAccessRow(a,market.World.AircraftListings.Single(l=>l.Id==a.ListingId),AircraftMarketKernel.Committed(market.World,a.AirframeId),fleet.FindAirframe(a.AirframeId)?.ObservedAirborneSeconds??0)).ToArray()??[];
            selectedListing=Listings.SingleOrDefault(l=>l.Listing.Id==selectedListing?.Listing.Id);
            selectedAccess=Access.SingleOrDefault(a=>a.Id==selectedAccess?.Id);
            selectedOffer=Offers.SingleOrDefault(o=>o.JobId==selectedOffer?.JobId);
            status="Market and agreements saved. Company jobs use the existing Operations / Create Job flow; funded self-delivery preserves the existing cargo value and payment accounting.";
        }
        catch(Exception ex){status=ex.Message;}
        finally{busy=false;Notify();}
    }
    public void RefreshSelection()=>Notify();
    private void Notify(){PropertyChanged?.Invoke(this,new(null));RefreshCommand.Refresh();AcquireCommand.Refresh();ReturnCommand.Refresh();AcceptCommand.Refresh();}
}
