using Microsoft.Extensions.DependencyInjection;

namespace AndroidBatteryRegulator;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new AppShell());
		window.Width = 500;
		window.Height = 1100;

#if WINDOWS
		window.HandlerChanged += (s, e) =>
		{
			if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
			{
				var appWindow = Microsoft.Maui.Platform.WindowExtensions.GetAppWindow(nativeWindow);
				if (appWindow != null)
				{
					var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appicon.ico");
					if (File.Exists(iconPath))
					{
						appWindow.SetIcon(iconPath);
					}
				}
			}
		};
#endif

		return window;
	}
}