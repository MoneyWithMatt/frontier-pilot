using System.Windows.Controls;
using System.Windows;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Desktop;

public partial class CargoJourneyControl : UserControl
{
    private Guid? displayedAirframe;
    public CargoJourneyControl() => InitializeComponent();
    private void ReviewCargoAircraft_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not CargoJourneyViewModel vm || vm.BindingReview is not {} review) return;
        var question = review.Reconfirm ? "Confirm the new MSFS aircraft object for this fleet aircraft?" :
            "Link this MSFS aircraft to the selected fleet aircraft?";
        var details = $"{question}\n\nMSFS   {review.Aircraft.Title}\nModel   {review.Aircraft.Type}\nFleet   {review.Registration}\nPrevious link   {review.PreviousTitle}" +
            "\n\nConfirm only if this is the same fleet aircraft. Existing links and history stay in place. Package version is unverified. Cargo loading is a separate step.";
        if (MessageBox.Show(Window.GetWindow(this), details, "Confirm aircraft link", MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            vm.ConfirmBinding(review);
    }
    private void LoadCargo_Click(object sender,RoutedEventArgs e)
    {
        if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoConsignmentRow cargo)
        {vm.SelectCargo(cargo);CargoStationPicker.UpdateLayout();if(vm.IsChoosingStation)CargoStationPicker.BringIntoView();}
    }
    private void ChooseStation_Click(object sender,RoutedEventArgs e)
    {
        if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoStationRow station)
        {vm.ChooseStation(station);}
    }
    private void ChangePickup_Click(object sender,RoutedEventArgs e)
    {if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoPickupPlan pickup){vm.ChangePickup(pickup);CargoStationPicker.BringIntoView();}}
    private void AircraftSelection_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(DataContext is not CargoJourneyViewModel vm || vm.Fleet?.Selected is not {} aircraft)return;
        if(displayedAirframe==aircraft.Id)return;
        displayedAirframe=aircraft.Id;
        if(IsLoaded && vm.CanChooseAircraft)_=vm.RefreshAsync();
    }
    private void DeliverCargo_Click(object sender,RoutedEventArgs e)
    {if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoConsignmentRow cargo)vm.DeliverConsignment(cargo);}
    private void ReturnCargo_Click(object sender,RoutedEventArgs e)
    {if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoConsignmentRow cargo)vm.ReturnConsignment(cargo);}
    private void CancelCargo_Click(object sender,RoutedEventArgs e)
    {
        if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoConsignmentRow cargo)
        {vm.PreviewCancellation(cargo);CancellationPanel.UpdateLayout();if(vm.HasCancellationPreview)CancellationPanel.BringIntoView();}
    }
    private void RemovePickup_Click(object sender,RoutedEventArgs e)
    {if(DataContext is CargoJourneyViewModel vm && ((FrameworkElement)sender).DataContext is CargoPickupPlan pickup)vm.RemovePickup(pickup);}
    private void ClosePicker_Click(object sender,RoutedEventArgs e)
    {if(DataContext is CargoJourneyViewModel vm)vm.ClosePickup();}
}
