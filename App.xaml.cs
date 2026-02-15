using VincoMobileApp.Services;

namespace VincoMobileApp;

public partial class App : Application
{
	public App(SyncWorker syncWorker)
	{
		InitializeComponent();
		
		// Start background sync worker
		syncWorker.Start();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new MainPage()) { Title = "VincoMobileApp" };
	}
}
