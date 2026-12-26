using FrontierAirportBuilder.Workflow;
using FrontierAirportBuilder.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace FrontierAirportBuilder.Desktop;

public partial class MainWindow
{
    private int deskRefresh;
    private readonly DispatcherTimer phaseTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private FlightPhase? phase;
    private int observedRevision = -1;
    private (int flights,int drops,int ledger) journalKey = (-1,-1,-1);
    private FlightReport? latest;
    private bool openLatest;
    private bool newReport;

    private void StartActivity()
    {
        SetupButton.Visibility=Visibility.Collapsed;
        PhaseBanner.Visibility=Visibility.Visible;
        UpdateActivity();
        phaseTimer.Tick+=(_,_)=>UpdateActivity();
        phaseTimer.Start();
    }

    private void UpdateActivity()
    {
        var w=model.Activity.Latest;
        if(w!=null && observedRevision!=w.Revision)
        {
            observedRevision=w.Revision;
            var key=(w.CargoAirframes.Sum(a=>a.Legs.Count(l=>l.SettledUtc.HasValue))+
                w.Jobs.Count(j=>j.CompletedWage!=null && j.CompletedCargoLegId==null)+
                w.PassengerTransfers.Count(t=>t.State==PassengerTransferState.Delivered)+
                w.OffshoreMissions.Count(o=>o.State==OffshoreMissionState.Completed),
                w.CargoTransfers.Count, w.FinancialLedger.Count);
            if(key!=journalKey)
            {
                var report=FlightLog.Read(w).Latest;
                if(report!=latest && report!=null)
                {
                    newReport=journalKey.flights>=0;
                    LatestResult.Text=report.Result;
                    LatestReport.ToolTip=report.Route+"\n"+report.Outcome;
                    if(LogTab.IsSelected || DeskTab.IsSelected) _=UpdateDeskAsync();
                }
                latest=report;
                LatestReport.Visibility=report==null?Visibility.Collapsed:Visibility.Visible;
                journalKey=key;
            }
        }
        var sample=model.Tracking.World?.Aircraft;
        var current=FlightPhase.Current(w, model.Fleet.SelectedAirframeId, model.CargoJourney,
            model.Tracking.State==TrackingState.Connected && sample!=null,
            sample is {IsOnGround:true,GroundSpeedKnots:<=5});
        if(current.Target==DeskDestination.Map && newReport && latest!=null)
            current=new("Flight complete",latest.Outcome,DeskDestination.Log);
        if(current==phase)return;
        phase=current;
        PhaseTitle.Text=current.Title;
        PhaseDetail.Text=current.Instruction;
        PhaseTitle.Foreground=current.Attention ? Brushes.PeachPuff : Brushes.Aquamarine;
    }

    private void OpenPhase(object sender,RoutedEventArgs e)
    {
        if(phase is {} p)NavigateFromDesk(p.Target,p.Id);
    }
    private void ReviewLatest(object sender,RoutedEventArgs e)=>NavigateFromDesk(DeskDestination.Log,null);

    private async Task UpdateDeskAsync()
    {
        if(!DeskTab.IsSelected && !MapTab.IsSelected && !LogTab.IsSelected)return;
        int revision=++deskRefresh;
        try
        {
            var briefing=await model.Desk.ReadAsync();
            if(revision!=deskRefresh)return;
            Home.DataContext=briefing;
            if (briefing!=null)
            {
                if(MapTab.IsSelected) Atlas.Present(briefing.Routes, briefing.HomeBase,
                    MissionMap.Position(model.Tracking.World, model.Tracking.Current));
                if(LogTab.IsSelected)
                {
                    Logbook.Present(briefing,openLatest||newReport);
                    openLatest=false;
                    newReport=false;
                }
            }
            Home.ShowNotice(briefing is null ? "Waiting for the career account. Check Jobs for details." : "");
        }
        catch(Exception ex)
        {
            if(revision==deskRefresh)
            {
                MainTabs.SelectedItem=DeskTab;
                Home.ShowNotice("Could not update your briefing. "+ex.Message);
            }
        }
    }

    // Resolve the current item by ID. A replaced or expired offer must never
    // open another assignment, accept a job or switch the selected aircraft.
    private void NavigateFromDesk(DeskDestination target,string? id)
    {
        void Unavailable()
        {
            MainTabs.SelectedItem=DeskTab;
            ++deskRefresh;
            Home.ShowNotice("That assignment has changed. Return to its board to check current availability.");
        }
        switch(target)
        {
            case DeskDestination.Fleet: FleetInner.IsSelected=true;MainTabs.SelectedItem=FleetTab;break;
            case DeskDestination.Map: MainTabs.SelectedItem=MapTab;break;
            case DeskDestination.Log:
                openLatest=true;
                if(LogTab.IsSelected)_=UpdateDeskAsync();
                else MainTabs.SelectedItem=LogTab;
                break;
            case DeskDestination.Market: MainTabs.SelectedItem=MarketTab;break;
            case DeskDestination.Business: MainTabs.SelectedItem=BusinessTab;break;
            case DeskDestination.Sites: MainTabs.SelectedItem=SitesTab;break;
            case DeskDestination.Cargo:
                if(id!=null&&!model.Jobs.ReservedJobs.Any(c=>c.JobId==id)){Unavailable();return;}
                MainTabs.SelectedItem=CargoTab;break;
            case DeskDestination.Jobs:
                if(id!=null)
                {
                    var offer=model.Jobs.Offers.FirstOrDefault(c=>c.JobId==id);
                    if(offer==null){Unavailable();return;}
                    model.Jobs.SelectedOffer=offer;
                }
                JobTabs.SelectedIndex=0;
                MainTabs.SelectedItem=JobsTab;
                if(model.Jobs.SelectedOffer is {} selected)JobOffers.ScrollIntoView(selected);
                break;
            case DeskDestination.Passenger:
            case DeskDestination.ContractPassenger:
                var independent=target==DeskDestination.ContractPassenger;
                var passengers=independent?model.FreelancePassengers:model.Passengers;
                var transfer=passengers.Transfers.FirstOrDefault(t=>t.Id==id);
                if(transfer==null || independent&&!ExchangeTab.IsEnabled){Unavailable();return;}
                passengers.SelectedTransfer=transfer;
                if(independent)Exchange.ContractTabs.SelectedIndex=1;
                MainTabs.SelectedItem=independent?ExchangeTab:PassengerTab;
                break;
            case DeskDestination.Offshore:
            case DeskDestination.ContractObservation:
                var freelance=target==DeskDestination.ContractObservation;
                var offshore=freelance?model.FreelanceObservation:model.Offshore;
                var patrol=offshore.Missions.FirstOrDefault(m=>m.Id==id);
                if(patrol==null || freelance&&!ExchangeTab.IsEnabled){Unavailable();return;}
                offshore.Selected=patrol;
                if(freelance)Exchange.ContractTabs.SelectedIndex=2;
                (freelance?Exchange.Patrol:EmployerOffshore).Modes.SelectedIndex=0;
                MainTabs.SelectedItem=freelance?ExchangeTab:OffshoreTab;
                break;
            case DeskDestination.ContractCargo:
                var contract=model.Progression.Offers.FirstOrDefault(c=>c.JobId==id);
                if(contract==null||!ExchangeTab.IsEnabled){Unavailable();return;}
                model.Progression.SelectedOffer=contract;
                Exchange.ContractTabs.SelectedIndex=0;
                MainTabs.SelectedItem=ExchangeTab;
                break;
        }
    }
}
