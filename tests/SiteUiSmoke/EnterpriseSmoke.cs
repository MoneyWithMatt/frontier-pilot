using System.IO;
using System.Windows;
using System.Windows.Controls;
using FrontierAirportBuilder.Core;
using FrontierAirportBuilder.Workflow;
using FrontierAirportBuilder.Desktop;
using FrontierAirportBuilder.TestFixtures;

internal static partial class Program
{
    private static async Task CheckEnterprises(string folder)
    {
        var utc=DateTimeOffset.UtcNow;var store=new MemoryEconomyStateStore();var jobs=new EmployedCargoJobsService(store,options:new(UisPaymentTpc:20000,ArandisPaymentTpc:20000));
        var offer=(await jobs.LoadAsync()).Offers.First();await store.ApplyAsync(w=>EconomyKernel.AcceptJob(w,offer.JobId,utc));await store.ApplyAsync(w=>EconomyKernel.MarkShipmentInTransit(w,offer.JobId));
        await store.ApplyAsync(w=>EconomyKernel.CompleteDelivery(w,new("enterprise-ui-funds","synthetic-wpf",offer.JobId,w.Jobs.Single(j=>j.Id==offer.JobId).ShipmentId,offer.OriginLocationId!,offer.DestinationLocationId!,utc,"Explicit synthetic UI funding fixture.")));
        var builder=new BuilderViewModel(BuilderServices.CreateDryRun(),"");await builder.CheckAsync();await builder.CaptureAsync();builder.AirportName="Enterprise smoke strip";builder.Identifier="ENT1";builder.BeginRunwayPlacement();builder.PlaceRunwayEnd(new(0,0));builder.PlaceRunwayEnd(new(0,200));await builder.SaveAirportAsync();
        Check(builder.Error=="","Saved synthetic development site");var service=new EnterpriseService(store,()=>builder.Airports,jobs,new(),()=>utc);var vm=new EnterpriseViewModel(service,()=>Task.CompletedTask);await vm.RefreshAsync();
        var panel=new EnterpriseControl{DataContext=vm};var host=new Window{Content=panel,Width=1280,Height=950,ShowInTaskbar=false};host.Show();Pump();
        var companyName=Descendants<TextBox>(panel).Single(t=>t.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path?.Path=="CompanyName");companyName.Text="Smoke Airways";companyName.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
        Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Establish company").Command.Execute(null);Pump();
        Check(vm.Companies.Count==1&&vm.Companies[0].Name=="Smoke Airways","Actual company form creates named airline with its own treasury");
        Check(vm.Companies[0].Balance==1000&&service.World!.Players.Single().CachedBalance==18650,"Founding fee and initial capital use separate audited ledger accounts");
        Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Deposit personal funds").Command.Execute(null);Pump();Check(vm.Companies.Single().Balance==1500,"Actual capital deposit command updates company balance");
        Check(Descendants<ComboBox>(panel).Single(c=>ReferenceEquals(c.ItemsSource,vm.Companies)).SelectedItem is CompanyDisplay selectedCompany && selectedCompany.Id==vm.SelectedCompanyId,"Company selector retains the visible selected account after capital refresh");
        host.UpdateLayout(); await Task.Delay(120); Pump(); host.UpdateLayout();
        Save(host,Path.Combine(folder,"alpha-companies-render-check.png"));
        Check(Descendants<TextBlock>(Descendants<ComboBox>(panel).Single(c=>ReferenceEquals(c.ItemsSource,vm.Companies))).Any(t=>t.Text=="Smoke Airways"),"Selected company name is visibly rendered in the collapsed selector");
        for(var cycle=0;cycle<3;cycle++)
        {
            foreach(var action in new[]{"Deposit personal funds","Withdraw available company funds"})
            {
                Descendants<Button>(panel).Single(b=>b.Content?.ToString()==action).Command.Execute(null);
                host.UpdateLayout();await Task.Delay(120);Pump();host.UpdateLayout();
                Check(Descendants<TextBlock>(Descendants<ComboBox>(panel).Single(c=>ReferenceEquals(c.ItemsSource,vm.Companies))).Any(t=>t.Text=="Smoke Airways"),"Selected company remains visible across repeated treasury changes: "+action);
            }
        }
        Check(vm.Companies.Single().Balance==1500,"Repeated deposit/withdraw controls conserve company capital");
        Save(host,Path.Combine(folder,"alpha-companies.png"));
        var tabs=Descendants<TabControl>(panel).Single();tabs.SelectedIndex=1;Pump();
        Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Quote saved runway plan").Command.Execute(null);Pump();Check(vm.Developments.Count==1,"Actual construction quote command persists surveyed plan");
        Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Fund quoted construction works").Command.Execute(null);Pump();Check(service.World!.AirportDevelopments.Single().FundedUtc is not null,"Actual funding command pays quoted construction once");
        var ground=Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Buy materials / arrange ground delivery");ground.Command.Execute(null);Pump();
        Check(service.World!.ConstructionOrders.Count==1&&service.World.ConstructionOrders[0].DeliveredUtc is null,"Ground materials persist as in-transit orders rather than instantaneous free stock");
        utc=utc.AddMinutes(3);await vm.RefreshAsync();Check(vm.Developments.Single().Delivered==10,"Real UTC construction refresh receives first partial material order");
        ground.Command.Execute(null);utc=utc.AddMinutes(3);await vm.RefreshAsync();
        Descendants<Button>(panel).Single(b=>b.Content?.ToString()=="Complete economic construction").Command.Execute(null);Pump();Check(service.World!.AirportDevelopments.Single().CompletedUtc is not null,"Actual completion command consumes all material stock");
        Check(Descendants<ComboBox>(panel).Single(c=>ReferenceEquals(c.ItemsSource,vm.Developments)).SelectedItem is DevelopmentDisplay selectedDevelopment && selectedDevelopment.Id==vm.SelectedDevelopmentId,"Construction selector retains its selected project after completion");
        host.UpdateLayout(); await Task.Delay(120); Pump(); host.UpdateLayout();
        Save(host,Path.Combine(folder,"alpha-construction-render-check.png"));
        Check(Descendants<TextBlock>(Descendants<ComboBox>(panel).Single(c=>ReferenceEquals(c.ItemsSource,vm.Developments))).Any(t=>t.Text=="Enterprise smoke strip"),"Selected development name is visibly rendered in the collapsed selector");
        Save(host,Path.Combine(folder,"alpha-construction.png"));host.Close();

        var l=new AircraftMarketListing("enterprise-ui-rental",Guid.NewGuid(),"c208","Synthetic Caravan",AircraftOfferKind.Rental,26000,180,400,.8,200,null,true,"Synthetic UI profile");await store.ApplyAsync(w=>AircraftMarketKernel.Initialize(w,[l]));await store.ApplyAsync(w=>AircraftMarketKernel.Acquire(w,l.Id,EmployedCargoPrototype.PlayerId,utc,600));
        var company=service.World!.PlayerCompanies.Single();var a=service.Endpoints.First();var b=service.Endpoints.First(e=>e.Id!=a.Id);await service.RequestPassengers(company.Id,a,b,2,250,"Funded company crew request");
        var physical=new SyntheticPassengerAircraft{Sample=new(utc,"Synthetic Caravan","C208",a.Latitude,a.Longitude,500,0,0,true)};
        var passenger=new PassengerTransfersService(store,null,new(),()=>[new("Synthetic Caravan","C208","c208")],()=>utc){FreelanceMode=true,SelectedAirframe=()=>l.AirframeId,Payload=new PassengerPayloadCoordinator(store,physical,physical,()=>"",physical.WaitForRetentionAsync)};
        var passengerVm=new PassengerTransfersViewModel(passenger);await passengerVm.RefreshAsync();passengerVm.SelectedTransfer=passengerVm.Transfers.Single(t=>t.EmployerId==company.Id);passengerVm.SelectedAircraft=passengerVm.AircraftChoices.Single(t=>t.Id=="c208");
        var passengerPanel=new PassengerTransfersControl{DataContext=passengerVm};var passengerHost=new Window{Content=passengerPanel,Width=1280,Height=950,ShowInTaskbar=false};passengerHost.Show();Pump();
        ((Button)passengerPanel.FindName("AcceptTransfer")).Command.Execute(null);Pump();Check(passengerVm.SelectedTransfer?.State==PassengerTransferState.Reserved,"Actual freelance passenger control reserves independent airframe without salary");
        Save(passengerHost,Path.Combine(folder,"alpha-independent-passengers.png"));
        Descendants<Button>(passengerPanel).Single(x=>x.Content?.ToString()=="Cancel unboarded reservation").Command.Execute(null);Pump();Check(passengerVm.SelectedTransfer?.State==PassengerTransferState.Cancelled,"Passenger cancellation releases independent commitment without writing payload");
        Check(!AircraftMarketKernel.Committed((await store.LoadAsync())!,l.AirframeId)&&physical.Writes==0,"Cancelled reservation preserves payload and permits rental return");passengerHost.Close();
    }
}
