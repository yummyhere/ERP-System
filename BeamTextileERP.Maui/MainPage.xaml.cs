namespace BeamTextileERP.Maui;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
#if ANDROID
        SafeAreaEdges = SafeAreaEdges.All;
#endif
    }
}
