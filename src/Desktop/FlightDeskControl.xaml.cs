using System.Windows;
using System.Windows.Controls;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Desktop;

public partial class FlightDeskControl : UserControl
{
    public FlightDeskControl() { InitializeComponent(); DataContext=null; }
    public event Action<DeskDestination,string?>? Navigate;
    public event Action? FleetRequested;
    public void ShowNotice(string text)=>Notice.Text=text;
    private void OpenFleet(object sender,RoutedEventArgs args)=>FleetRequested?.Invoke();
    private void OpenMap(object sender,RoutedEventArgs args)=>Navigate?.Invoke(DeskDestination.Map,null);
    private void OpenLog(object sender,RoutedEventArgs args)=>Navigate?.Invoke(DeskDestination.Log,null);
    private void OpenFlight(object sender,RoutedEventArgs args)
    {
        if(sender is Button { DataContext: DeskFlight flight })Navigate?.Invoke(flight.Destination,flight.Id);
    }
    private void OpenGoal(object sender,RoutedEventArgs args)
    {
        if(DataContext is FlightBriefing b)Navigate?.Invoke(b.Goal.Destination,null);
    }
    private void OpenJobs(object sender,RoutedEventArgs args)=>Navigate?.Invoke(DeskDestination.Jobs,null);
    private void OpenCargo(object sender,RoutedEventArgs args)=>Navigate?.Invoke(DeskDestination.Cargo,null);
}
