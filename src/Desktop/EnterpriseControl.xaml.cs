using System.Windows;
using System.Windows.Controls;
using FrontierAirportBuilder.Workflow;
namespace FrontierAirportBuilder.Desktop;
public partial class EnterpriseControl : UserControl
{
    public EnterpriseControl()=>InitializeComponent();
    private void RefreshDetails(object sender,SelectionChangedEventArgs e){if(ReferenceEquals(e.OriginalSource,sender)&&DataContext is EnterpriseViewModel vm)vm.Notify();}
}
