using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using FrontierAirportBuilder.Workflow;
using Mapsui.Extensions;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.UI.Wpf;

namespace FrontierAirportBuilder.Desktop;

public partial class MissionMapControl : UserControl, IDisposable
{
    private const string All = "All departures";
    private readonly MapControl map = new();
    private sealed record Marker(MissionStop Stop, Button Pin, TextBlock Caption);
    private readonly List<Marker> pins = [];
    private readonly Ellipse positionDot = new()
    {
        Width=19, Height=19, Fill=Brushes.DodgerBlue, Stroke=Brushes.White, StrokeThickness=3,
        IsHitTestVisible=false
    };
    private readonly Line route = new()
    {
        Stroke=BrushOf("#00776B"), StrokeThickness=3, StrokeDashArray=new DoubleCollection { 5, 2 },
        IsHitTestVisible=false
    };
    private static readonly Brush Mint=BrushOf("#125E52"), Gold=BrushOf("#FFC56F"), Ink=BrushOf("#132C38");
    private static Brush BrushOf(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    private IReadOnlyList<DeskFlight> flights = [];
    private DeskFlight[] filtered = [];
    private MissionStop? airport;
    private ChartPoint? position, home;
    private bool updating, needsCentre=true, drawing;

    public MissionMapControl()
    {
        InitializeComponent();
        var world = new Mapsui.Map { CRS="EPSG:3857", BackColor=new Mapsui.Styles.Color(35,62,71) };
        world.Layers.Add(OpenStreetMap.CreateTileLayer("FrontierPilotPrototype/0.2 (github.com/MoneyWithMatt/frontier-pilot)"));
        world.Navigator.RotationLock=true;
        map.Map=world;
        MapHost.Child=map;
        map.Loaded+=(_,_)=>LayoutMap();
        Chart.Children.Add(route);
        Chart.Children.Add(positionDot);
        world.Navigator.ViewportChanged+=ViewportChanged;
    }

    public void Dispose()
    {
        map.Map.Navigator.ViewportChanged-=ViewportChanged;
        map.Dispose();
    }

    public event Action<DeskDestination,string?>? Navigate;
    public void StartVisit() => needsCentre=true;

    public void Present(IReadOnlyList<DeskFlight> routes, ChartPoint? homeBase, ChartPoint? latest)
    {
        home=homeBase;
        position=latest;
        if (!flights.SequenceEqual(routes) || Origin.ItemsSource==null)
        {
            updating=true;
            var prior=Origin.SelectedItem as string;
            flights=routes;
            var origins=routes.Select(Source).Distinct().Order().Prepend(All).ToArray();
            Origin.ItemsSource=origins;
            Origin.SelectedItem=origins.Contains(prior) ? prior : All;
            updating=false;
            Filter();
        }
        LayoutMap();
    }

    public void UpdatePosition(ChartPoint? latest)
    {
        if (latest==position) return;
        if (position==null && latest!=null) needsCentre=true;
        position=latest;
        LayoutMap();
    }

    private static string Source(DeskFlight f) => f.From?.Name ?? "Other departures";

    private void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updating || Options==null) return;
        airport=null;
        Filter();
        if (Origin.SelectedIndex>0 && ReferenceEquals(sender,Origin)) Frame(null);
    }

    private void Filter()
    {
        var kind=(Category.SelectedItem as ComboBoxItem)?.Content as string;
        filtered=flights.Where(f => (Origin.SelectedIndex==0 || Source(f)==Origin.SelectedItem as string) &&
                (kind=="All flights" || kind=="Accepted" && f.Active || f.Category==kind))
            .OrderByDescending(f=>f.Active).ThenBy(f=>f.Vector?.DistanceMeters??double.MaxValue).ToArray();
        foreach (var (_,pin,caption) in pins)
        {
            Chart.Children.Remove(pin);
            Chart.Children.Remove(caption);
        }
        pins.Clear();
        var stops=MissionMap.Stops(filtered);
        foreach (var stop in stops)
        {
            var pin=new Button
            {
                Content=stop.Choices.Length.ToString(), FontSize=13, FontWeight=FontWeights.Bold,
                Width=30, Height=30, Padding=new Thickness(0), Margin=new Thickness(0),
                BorderThickness=new Thickness(2), BorderBrush=Brushes.White,
                ToolTip=stop.Point.Name+"  ·  "+stop.Choices.Length+" mission choices", Tag=stop
            };
            System.Windows.Automation.AutomationProperties.SetName(pin,pin.ToolTip.ToString());
            pin.Click+=(_,_)=>ShowFlights(stop, false);
            var caption=new TextBlock
            {
                Text=stop.Point.Name, Background=Ink, Foreground=Brushes.White, FontWeight=FontWeights.SemiBold,
                FontSize=12, Padding=new Thickness(5,2,5,2), TextWrapping=TextWrapping.NoWrap,
                MaxWidth=158, TextTrimming=TextTrimming.CharacterEllipsis, Cursor=System.Windows.Input.Cursors.Hand,
                ToolTip=pin.ToolTip
            };
            caption.MouseLeftButtonUp+=(_,_)=>ShowFlights(stop,false);
            caption.Measure(new Size(158,32));
            pins.Add(new(stop,pin,caption));
            Chart.Children.Add(caption);
            Chart.Children.Add(pin);
        }
        ShowFlights(stops.FirstOrDefault(s=>MissionMap.SamePlace(s.Point,airport?.Point)), true);
    }

    private void ClearAirport(object sender, RoutedEventArgs e) => ShowFlights(null, true);

    private void ShowFlights(MissionStop? stop, bool retainSelection)
    {
        var prior=retainSelection ? Options.SelectedItem as DeskFlight : null;
        airport=stop;
        var choices=stop?.Choices ?? filtered;
        StopName.Text=stop?.Point.Name ?? $"Missions  ·  {choices.Length}";
        ClearStop.Visibility=stop==null ? Visibility.Collapsed : Visibility.Visible;
        Empty.Text=choices.Length==0 ? "No matching flights. Try another departure or filter." :
            pins.Count==0 ? "No coordinates available. Choose a mission below." :
            stop==null ? "Select an airport to see its missions." : "";
        updating=true;
        Options.ItemsSource=choices;
        Options.SelectedItem=choices.FirstOrDefault(f=>f.Id==prior?.Id && f.Destination==prior.Destination) ?? choices.FirstOrDefault();
        updating=false;
        if (Options.SelectedItem!=null) Options.ScrollIntoView(Options.SelectedItem);
        SelectRoute();
    }

    private void FlightChanged(object sender,SelectionChangedEventArgs e)
    {
        if (!updating) SelectRoute();
    }

    private void SelectRoute()
    {
        var selected=Options.SelectedItem as DeskFlight;
        ReviewRoute.Visibility=selected==null ? Visibility.Collapsed : Visibility.Visible;
        foreach (var (stop,pin,caption) in pins)
        {
            var active=selected!=null && stop.Choices.Contains(selected);
            pin.Background=active ? Gold : Mint;
            pin.Foreground=active ? Ink : Brushes.White;
            caption.Foreground=active ? Gold : Brushes.White;
            Panel.SetZIndex(pin,active ? 2 : 1);
        }
        LayoutMap();
    }

    private void Review(object sender,RoutedEventArgs e)
    {
        if (Options.SelectedItem is DeskFlight f) Navigate?.Invoke(f.Destination,f.Id);
    }

    private void Resized(object sender,SizeChangedEventArgs e) => LayoutMap();
    private void ZoomIn(object sender,RoutedEventArgs e) => map.Map.Navigator.ZoomIn();
    private void ZoomOut(object sender,RoutedEventArgs e) => map.Map.Navigator.ZoomOut();
    private void Fit(object sender,RoutedEventArgs e) => Frame(null);
    private void Recenter(object sender,RoutedEventArgs e) => Frame(Anchor);
    private void Attribution(object sender,RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri){UseShellExecute=true});
        e.Handled=true;
    }

    private ChartPoint? Anchor => position ?? home ?? pins.FirstOrDefault()?.Stop.Point;
    private static Mapsui.MPoint Project(ChartPoint p) =>
        SphericalMercator.FromLonLat(p.Longitude,Math.Clamp(p.Latitude,-85.05112878,85.05112878)).ToMPoint();

    private void Frame(ChartPoint? anchor)
    {
        var points=pins.Select(p=>Project(p.Stop.Point)).ToArray();
        if (points.Length==0 && anchor==null) return;
        var centre=anchor!=null ? Project(anchor) : new Mapsui.MPoint(
            (points.Min(p=>p.X)+points.Max(p=>p.X))/2, (points.Min(p=>p.Y)+points.Max(p=>p.Y))/2);
        var width=Math.Max(40,Chart.ActualWidth/2-68);
        var height=Math.Max(40,Chart.ActualHeight/2-48);
        var resolution=points.Select(p=>Math.Max(Math.Abs(p.X-centre.X)/width, Math.Abs(p.Y-centre.Y)/height))
            .DefaultIfEmpty(300).Max();
        // A remote offer must not turn the local opening view into a world overview.
        map.Map.Navigator.CenterOnAndZoomTo(centre,Math.Clamp(resolution,100,anchor==null ? 156543 : 2000));
    }

    private void ViewportChanged(object? sender, Mapsui.ViewportChangedEventArgs e)
    {
        if (Dispatcher.CheckAccess()) LayoutMap();
        else Dispatcher.InvokeAsync(LayoutMap);
    }

    private void LayoutMap()
    {
        // The WPF overlay can be measured before Mapsui's render surface. Wait for
        // its own size notification before consuming the initial centre request.
        var view=map.Map.Navigator.Viewport;
        if (drawing || Chart.ActualWidth<1 || Chart.ActualHeight<1 || Origin.ItemsSource==null ||
            !(view.Width>0 && view.Height>0)) return;
        drawing=true;
        try
        {
            Centre.Content="◎  "+(position?.Name ?? (home!=null ? "Career base · "+home.Name : "Departure"));
            Centre.IsEnabled=Anchor!=null;
            if (needsCentre && Anchor!=null)
            {
                needsCentre=false;
                Frame(Anchor);
            }
            Draw();
        }
        finally { drawing=false; }
    }

    private void Draw()
    {
        var view=map.Map.Navigator.Viewport;
        if (!(view.Resolution>0) || !double.IsFinite(view.Resolution) ||
            !double.IsFinite(view.CenterX) || !double.IsFinite(view.CenterY)) return;
        Point Screen(ChartPoint p)
        {
            var s=view.WorldToScreen(Project(p));
            return new(s.X,s.Y);
        }
        void Place(UIElement child,double x,double y)
        {
            Canvas.SetLeft(child,x);
            Canvas.SetTop(child,y);
        }
        var selected=Options.SelectedItem as DeskFlight;
        route.Visibility=Visibility.Collapsed;
        if (selected is { From:{} from, To:{} to } && Math.Abs(from.Longitude-to.Longitude)<=180 &&
            double.IsFinite(from.Latitude) && double.IsFinite(to.Latitude))
        {
            var a=Screen(from);
            var b=Screen(to);
            route.X1=a.X; route.Y1=a.Y; route.X2=b.X; route.Y2=b.Y;
            route.Visibility=Visibility.Visible;
        }
        positionDot.Visibility=position==null ? Visibility.Collapsed : Visibility.Visible;
        var here=position==null ? (Point?)null : Screen(position);
        if (here is {} player) Place(positionDot,player.X-9.5,player.Y-9.5);

        var occupied=new List<Rect>();
        if (here is {} dot) occupied.Add(new Rect(dot.X-10,dot.Y-10,20,20));
        foreach (var (stop,pin,_) in pins)
        {
            var at=Screen(stop.Point);
            var near=here is {} pilot && (pilot-at).Length<26;
            var y=at.Y-15-(near ? 28 : 0);
            Place(pin,at.X-15,y);
            occupied.Add(new Rect(at.X-15,y,30,30));
        }
        foreach (var (_,pin,caption) in pins.OrderByDescending(m=>Panel.GetZIndex(m.Pin)))
        {
            var x=Canvas.GetLeft(pin)+15;
            var y=Canvas.GetTop(pin);
            caption.Visibility=Visibility.Hidden;
            if (x<0 || x>view.Width || y < -15 || y>view.Height) continue;
            var size=caption.DesiredSize;
            var left=Math.Clamp(x-size.Width/2,0,Math.Max(0,view.Width-size.Width));
            foreach (var top in new[] { y+32, y-size.Height-2 })
            {
                var label=new Rect(left,top,size.Width,size.Height);
                if (top<0 || label.Bottom>view.Height || occupied.Any(r=>r.IntersectsWith(label))) continue;
                occupied.Add(label);
                Place(caption,left,top);
                caption.Visibility=Visibility.Visible;
                break;
            }
        }
    }
}
