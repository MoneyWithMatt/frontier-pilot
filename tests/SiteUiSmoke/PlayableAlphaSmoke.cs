using System.IO;
using System.Windows;
using System.Windows.Controls;
using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;
using FrontierAirportBuilder.Desktop;

internal static partial class Program
{
    private static async Task CheckPlayableAlpha(string folder)
    {
        var store=new MemoryEconomyStateStore();var service=new EmployedCargoJobsService(store);
        var board=await service.LoadAsync();var offer=board.Offers.First();
        await store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,offer.JobId,DateTimeOffset.UtcNow));
        await store.ApplyAsync(w=>EconomyKernel.MarkShipmentInTransit(w,offer.JobId));
        // Explicit synthetic funding fixture, never simulator qualification.
        await store.ApplyAsync(w=>EconomyKernel.CompleteDelivery(w,new("alpha-ui-proof","synthetic-wpf",offer.JobId,w.Jobs.Single(j=>j.Id==offer.JobId).ShipmentId,offer.OriginLocationId!,offer.DestinationLocationId!,DateTimeOffset.UtcNow,"Synthetic UI funding only.")));
        var fleet=new AircraftFleetViewModel(new AircraftFleetStore(Path.Combine(folder,"synthetic-alpha-fleet","aircraft-fleet.json")),()=>throw new Exception("No native source in smoke."));
        var market=new AircraftMarketService(store,fleet,()=>[new("Synthetic C152","C152","c152")],new(EntryDeposit:100));
        var freelance=new FreelanceJobsService(store,service,()=>fleet.Selected?.Id,[]);
        var vm=new AlphaProgressionViewModel(market,freelance,fleet,()=>Task.CompletedTask);await vm.RefreshAsync();
        var marketPanel=new AircraftMarketControl{DataContext=vm};var jobsPanel=new FreelanceControl{DataContext=vm};
        var tabs=new TabControl();var marketTab=new TabItem{Header="Aircraft Market",Content=marketPanel};
        var freeTab=new TabItem{Header="Freelance",Content=jobsPanel};freeTab.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("CanFreelance"));
        tabs.Items.Add(marketTab);tabs.Items.Add(freeTab);tabs.DataContext=vm;
        var window=new Window{Content=tabs,Width=1280,Height=900,ShowInTaskbar=false};window.Show();Pump();
        Check(!freeTab.IsEnabled&&vm.AccessGuidance.Contains("Employer aircraft"),"Freelance visible, disabled and explained before independent access");
        var grid=Descendants<DataGrid>(marketPanel).First();
        grid.SelectedItem=vm.Listings.Single(x=>x.Listing.TypeId=="c152"&&x.Listing.Kind==AircraftOfferKind.Rental);Pump();
        Check(vm.SelectedListing is not null&&vm.AcquireCommand.CanExecute(null),"Actual market grid selects a rentable aircraft without selection reentrancy");
        Save(window,Path.Combine(folder,"alpha-market-agreement.png"));
        var acquire=Descendants<Button>(marketPanel).Single(b=>b.Content?.ToString()=="Purchase / agree to rental");
        acquire.Command.Execute(null);
        for(var i=0;i<200&&vm.Access.Count==0;i++){await Task.Delay(10);Pump();}
        Check(vm.Access.Count==1&&freeTab.IsEnabled,"Actual acquisition command persists agreement and automatically enables Freelance");
        Check(fleet.Aircraft.Count==1&&fleet.Aircraft[0].OwnerEntityId==AircraftMarketKernel.Dealer,"Rental projection retains dealer ownership");
        tabs.SelectedItem=freeTab;Pump();Save(window,Path.Combine(folder,"alpha-freelance.png"));
        Check(Descendants<TextBlock>(jobsPanel).Any(t=>t.Text.Contains("Empty board?")),"Freelance explains missing airport data and player-company job creation");
        tabs.SelectedItem=marketTab;Pump();var accessGrid=Descendants<DataGrid>(marketPanel).Last();accessGrid.SelectedItem=vm.Access.Single();Pump();
        var end=Descendants<Button>(marketPanel).Single(b=>b.Content?.ToString()=="End selected rental / refund unused deposit");end.Command.Execute(null);
        for(var i=0;i<200&&vm.Access.Single().Access.ReturnedUtc is null;i++){await Task.Delay(10);Pump();}
        Check(!vm.CanFreelance&&!freeTab.IsEnabled&&vm.Access.Single().Access.ReturnedUtc is not null,"Rental return retains history and revokes new freelance access");
        await fleet.ShutdownAsync();window.Close();
    }
}
