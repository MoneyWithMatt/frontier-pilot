using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using FrontierAirportBuilder.Workflow;

namespace FrontierAirportBuilder.Desktop;

// North-up range chart. Every point uses the geodesic from the same departure,
// so the rings are meaningful even for routes crossing the date line.
public partial class MissionMapControl : UserControl
{
    private IReadOnlyList<DeskFlight> flights = [];
    private bool updating;
    private double zoom=1;
    private static readonly Brush Mint = BrushOf("#77EAC2"), Gold = BrushOf("#FFCB82"),
        GridLine = BrushOf("#305058"), Ink = BrushOf("#12252A"), Line = BrushOf("#5A858F");
    private static Brush BrushOf(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
    public MissionMapControl() => InitializeComponent();
    public event Action<DeskDestination,string?>? Navigate;
    public void Present(IReadOnlyList<DeskFlight> routes)
    {
        if (flights.SequenceEqual(routes) && Origin.ItemsSource!=null) return;
        updating=true;
        var prior=Origin.SelectedItem as string;
        flights=routes;
        var origins=routes.Select(Source).Distinct().ToArray();
        Origin.ItemsSource=origins;
        Origin.SelectedItem=origins.Contains(prior)?prior:origins.FirstOrDefault();
        updating=false;
        Filter();
    }
    private static string Source(DeskFlight f) => f.From?.Name ?? "Other departures";
    private void FilterChanged(object sender,SelectionChangedEventArgs e)
    {
        if (updating || Options==null) return;
        zoom=1;
        Filter();
    }
    private void Filter()
    {
        var prior=Options.SelectedItem as DeskFlight;
        var kind=(Category.SelectedItem as ComboBoxItem)?.Content as string;
        var filtered=flights.Where(f=>Source(f)==Origin.SelectedItem as string &&
            (kind=="All flights" || kind=="Accepted" && f.Active || f.Category==kind))
            .OrderByDescending(f=>f.Active).ThenBy(f=>f.Vector?.DistanceMeters??double.MaxValue).ToArray();
        updating=true;
        Options.ItemsSource=filtered;
        Options.SelectedItem=filtered.FirstOrDefault(f=>f.Id==prior?.Id && f.Destination==prior.Destination)??filtered.FirstOrDefault();
        updating=false;
        Draw();
    }
    private void FlightChanged(object sender,SelectionChangedEventArgs e)
    {
        if (!updating) Draw();
    }
    private void Review(object sender,RoutedEventArgs e)
    {
        if (Options.SelectedItem is DeskFlight f) Navigate?.Invoke(f.Destination,f.Id);
    }
    private void Resized(object sender,SizeChangedEventArgs e) => Draw();
    private void ZoomIn(object sender,RoutedEventArgs e) => ChangeZoom(1.4);
    private void ZoomOut(object sender,RoutedEventArgs e) => ChangeZoom(1/1.4);
    private void Wheel(object sender,MouseWheelEventArgs e) => ChangeZoom(e.Delta>0?1.4:1/1.4);
    private void Fit(object sender,RoutedEventArgs e) { zoom=1; Draw(); }
    private void ChangeZoom(double by) { zoom=Math.Clamp(zoom*by,1,32); Draw(); }

    private void Draw()
    {
        Chart.Children.Clear();
        var width=Chart.ActualWidth; var height=Chart.ActualHeight;
        if(width<100 || height<100 || Options==null || ReviewRoute==null) return;
        var selected=Options.SelectedItem as DeskFlight;
        ReviewRoute.Visibility=selected==null?Visibility.Collapsed:Visibility.Visible;
        var routes=Options.Items.Cast<DeskFlight>().Where(f=>f.Vector!=null).ToArray();
        Empty.Text=selected==null?"No matching flights here. Try another departure or filter.":
            routes.Length==0?"No position data. Select a flight in the list to review it.":"";
        Scale.Text="";
        if (routes.Length==0) return;

        var range=Math.Max(1,routes.Max(f=>f.Vector!.Value.DistanceMeters)/1852);
        var radius=Math.Max(30,Math.Min(width,height)*.5-60);
        var unit=zoom*radius/range;
        var centre=new Point(width/2,height/2);
        Vector Offset(DeskFlight f)
        {
            var v=f.Vector!.Value;
            var angle=v.InitialBearingDegrees*Math.PI/180;
            return new Vector(Math.Sin(angle),-Math.Cos(angle))*(v.DistanceMeters/1852*unit);
        }
        if(zoom>1 && selected?.Vector!=null) centre-=Offset(selected)*(1-1/zoom);
        void Place(UIElement child,double x,double y)
        {
            Canvas.SetLeft(child,x); Canvas.SetTop(child,y); Chart.Children.Add(child);
        }
        void Stroke(Point a,Point b,Brush brush,double thickness=1) =>
            Chart.Children.Add(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=brush,StrokeThickness=thickness,IsHitTestVisible=false});
        void Label(string text,double x,double y,Brush brush,double max=130) =>
            Place(new TextBlock{Text=text,Foreground=brush,FontSize=12,FontWeight=FontWeights.SemiBold,
                MaxWidth=max,TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis,
                IsHitTestVisible=false,Background=BrushOf("#DA142C36"),Padding=new Thickness(3,1,3,1)},x,y);
        for(double x=centre.X%42;x<width;x+=42)Stroke(new(x,0),new(x,height),GridLine);
        for(double y=centre.Y%42;y<height;y+=42)Stroke(new(0,y),new(width,y),GridLine);
        var step=Math.Pow(10,Math.Floor(Math.Log10(84/unit)));
        while(step*unit<62)step*=2;
        Scale.Text=$"Rings {step:0.###} NM    ·    Select a point to browse flights    ·    Planning only";
        for(double r=step*unit;r<=radius*zoom+width+height;r+=step*unit)
        {
            if(r < (centre-new Point(width/2,height/2)).Length-width-height)continue;
            Place(new Ellipse{Width=r*2,Height=r*2,Stroke=Line,Opacity=.45,IsHitTestVisible=false},centre.X-r,centre.Y-r);
        }
        var groups=routes.GroupBy(f=>(f.To!.Latitude,f.To.Longitude)).OrderBy(g=>g.Contains(selected)).ToArray();
        foreach(var g in groups)
        {
            var end=centre+Offset(g.First());
            Stroke(centre,end,g.Contains(selected)?Gold:Line,g.Contains(selected)?2.5:1.3);
        }
        var labels=new List<Rect>();
        foreach(var g in groups.Reverse())
        {
            var end=centre+Offset(g.First());
            var current=g.Contains(selected);
            var row=new Rect(Math.Clamp(end.X-64,1,Math.Max(1,width-132)),end.Y>height-60?end.Y-31:end.Y+13,130,19);
            if(current || !labels.Any(l=>l.IntersectsWith(row)))
            {
                labels.Add(row);
                Label(g.First().Place,row.X,row.Y,current?Gold:Brushes.WhiteSmoke);
            }
        }
        Place(new Rectangle{Width=12,Height=12,Fill=Mint,RenderTransform=new RotateTransform(45,6,6),IsHitTestVisible=false},centre.X-6,centre.Y-6);
        Label("BASE",centre.X+11,centre.Y-10,Mint);
        foreach(var g in groups)
        {
            var end=centre+Offset(g.First());
            var button=new Button{Width=23,Height=23,Padding=new Thickness(0),Margin=new Thickness(0),FontSize=12,
                Content=new TextBlock{Text=g.Count()>1?g.Count().ToString():"●",Foreground=Ink,FontWeight=FontWeights.Bold},
                Background=g.Contains(selected)?Gold:Mint,BorderBrush=Brushes.White,ToolTip=g.First().Place+"  ·  "+g.Count()+" choices"};
            button.Click+=(_,_)=>{
                var options=g.ToList();
                var next=options[(options.FindIndex(f=>f==selected)+1)%options.Count];
                Options.SelectedItem=next;
                Options.ScrollIntoView(next);
            };
            Place(button,end.X-11.5,end.Y-11.5);
        }
    }
}
