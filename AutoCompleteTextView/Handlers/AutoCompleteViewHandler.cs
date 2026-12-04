using AutoCompleteTextView.Controls;
using Microsoft.Maui.Handlers;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;
#if ANDROID
using PlatformView = AndroidX.AppCompat.Widget.AppCompatAutoCompleteTextView;
#elif WINDOWS
using PlatformView = Microsoft.UI.Xaml.Controls.AutoSuggestBox;
#elif IOS || MACCATALYST
using PlatformView = UIKit.UITextField;
#else
using PlatformView = System.Object;
#endif

namespace AutoCompleteTextView.Handlers;

public partial class AutoCompleteViewHandler : ViewHandler<AutoCompleteTextViewControl, PlatformView>
{
	public static readonly IPropertyMapper<AutoCompleteTextViewControl, AutoCompleteViewHandler> Mapper =
		new PropertyMapper<AutoCompleteTextViewControl, AutoCompleteViewHandler>(ViewMapper)
		{
			[nameof(AutoCompleteTextViewControl.ItemsSource)] = MapItemsSource,
			[nameof(AutoCompleteTextViewControl.DisplayMemberPath)] = MapItemsSource,
			[nameof(AutoCompleteTextViewControl.Text)] = MapText,
			[nameof(AutoCompleteTextViewControl.SelectedItem)] = MapSelectedItem,
			[nameof(AutoCompleteTextViewControl.Placeholder)] = MapPlaceholder,
			[nameof(AutoCompleteTextViewControl.Threshold)] = MapThreshold,
		};

	// Snapshot of (item, display text) pairs taken from ItemsSource on the UI thread.
	List<AutoCompleteSuggestion> _suggestions = [];

	public AutoCompleteViewHandler() : base(Mapper)
	{
	}

	List<AutoCompleteSuggestion> GetMatches(string? text) =>
		_suggestions.Where(s => AutoCompleteTextViewControl.IsMatch(s.DisplayText, text)).ToList();

	static void MapItemsSource(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view)
	{
		handler._suggestions = view.CreateSuggestions();
		handler.UpdateItemsSource();
	}

	static void MapSelectedItem(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view)
	{
		if (view.SelectedItem is not null)
			view.Text = view.GetDisplayText(view.SelectedItem);
	}

#if !(ANDROID || WINDOWS || IOS || MACCATALYST)
	protected override object CreatePlatformView() => throw new PlatformNotSupportedException();
	void UpdateItemsSource() { }
	static void MapText(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) { }
	static void MapSelectedItem(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) { }
	static void MapPlaceholder(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) { }
	static void MapThreshold(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) { }
#endif
}
