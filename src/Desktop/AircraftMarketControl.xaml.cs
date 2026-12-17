using System.Windows.Controls;
namespace FrontierAirportBuilder.Desktop;
public partial class AircraftMarketControl : UserControl
{
    public AircraftMarketControl()=>InitializeComponent();
    private void ClearCompany(object sender,System.Windows.RoutedEventArgs e)
    {if(DataContext is FrontierAirportBuilder.Workflow.AlphaProgressionViewModel vm)vm.PurchasingCompany=null;}
}
