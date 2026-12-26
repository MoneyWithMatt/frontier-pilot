using System.Windows;
using System.Windows.Controls;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Desktop;

public partial class FlightLogControl : UserControl
{
    public FlightLogControl() { InitializeComponent(); DataContext = FlightLog.Empty; }
    public event Action<DeskDestination,string?>? Navigate;
    public void Present(FlightBriefing briefing, bool latest)
    {
        var selected = (History.SelectedItem as FlightReport)?.Id;
        var journal = briefing.Journal;
        DataContext = journal;
        History.ItemsSource = journal.Reports;
        History.SelectedItem = latest ? journal.Latest : journal.Reports.FirstOrDefault(x=>x.Id==selected) ?? journal.Latest;
        GoalName.Text = briefing.Goal.Title;
        GoalHint.Text = briefing.Goal.Detail;
        GoalBar.Value = (double)briefing.Goal.Progress;
        if (latest) { JournalScroll.ScrollToTop(); if (journal.Latest!=null) History.ScrollIntoView(journal.Latest); }
    }
    private void ChooseFlight(object sender,RoutedEventArgs e) => Navigate?.Invoke(DeskDestination.Map,null);
    private void OpenEnterprise(object sender,RoutedEventArgs e) => Navigate?.Invoke(DeskDestination.Business,null);
}
