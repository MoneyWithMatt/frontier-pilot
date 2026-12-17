using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Desktop;

public partial class MainWindow
{
    private int deskRefresh;
    private async Task UpdateDeskAsync()
    {
        if(!DeskTab.IsSelected)return;
        int revision=++deskRefresh;
        try
        {
            var briefing=await model.Desk.ReadAsync();
            if(revision!=deskRefresh)return;
            Home.DataContext=briefing;
            Home.ShowNotice(briefing is null ? "Waiting for the career account. Check Jobs for details." : "");
        }
        catch(Exception ex)
        {
            if(revision==deskRefresh)Home.ShowNotice("Could not update your briefing. "+ex.Message);
        }
    }

    // Resolve the current item by ID. A replaced or expired offer must never
    // open another assignment, accept a job or switch the selected aircraft.
    private void NavigateFromDesk(DeskDestination target,string? id)
    {
        void Unavailable()=>Home.ShowNotice("That assignment has changed. Return to its board to check current availability.");
        switch(target)
        {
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
