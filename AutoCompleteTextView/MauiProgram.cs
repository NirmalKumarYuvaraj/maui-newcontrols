using AutoCompleteTextView.Controls;
using AutoCompleteTextView.Handlers;
using Microsoft.Extensions.Logging;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;

namespace AutoCompleteTextView;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureMauiHandlers(handlers =>
			{
#if ANDROID
				if (AppContext.TryGetSwitch("Microsoft.Maui.RuntimeFeature.IsMaterial3Enabled", out var useMaterial3)
					&& useMaterial3)
					handlers.AddHandler<AutoCompleteTextViewControl, AutoCompleteViewHandler2>();
				else
#endif
					handlers.AddHandler<AutoCompleteTextViewControl, AutoCompleteViewHandler>();
			})
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
