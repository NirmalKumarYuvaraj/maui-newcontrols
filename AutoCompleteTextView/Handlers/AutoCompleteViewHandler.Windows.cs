using AutoCompleteTextView.Controls;
using Microsoft.UI.Xaml.Controls;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;

namespace AutoCompleteTextView.Handlers;

// Windows: native WinUI AutoSuggestBox.
public partial class AutoCompleteViewHandler
{
	protected override AutoSuggestBox CreatePlatformView() => new()
	{
		TextMemberPath = nameof(AutoCompleteSuggestion.DisplayText),
	};

	protected override void ConnectHandler(AutoSuggestBox platformView)
	{
		base.ConnectHandler(platformView);
		platformView.TextChanged += OnPlatformTextChanged;
		platformView.QuerySubmitted += OnPlatformQuerySubmitted;
	}

	protected override void DisconnectHandler(AutoSuggestBox platformView)
	{
		platformView.TextChanged -= OnPlatformTextChanged;
		platformView.QuerySubmitted -= OnPlatformQuerySubmitted;
		base.DisconnectHandler(platformView);
	}

	void OnPlatformTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
	{
		if (VirtualView is null)
			return;

		var text = sender.Text ?? string.Empty;
		if ((VirtualView.Text ?? string.Empty) != text)
			VirtualView.Text = text;

		if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
			RefreshSuggestionList();
	}

	void OnPlatformQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
	{
		if (VirtualView is not null && args.ChosenSuggestion is AutoCompleteSuggestion suggestion)
			VirtualView.ChooseSuggestion(suggestion.Item);
	}

	void RefreshSuggestionList()
	{
		var text = PlatformView.Text ?? string.Empty;
		var matches = text.Length >= Math.Max(1, VirtualView?.Threshold ?? 1) ? GetMatches(text) : [];

		// Items are AutoCompleteSuggestion instances; their ToString() is the display text.
		PlatformView.ItemsSource = matches;
		PlatformView.IsSuggestionListOpen = matches.Count > 0;
	}

	void UpdateItemsSource()
	{
		if (PlatformView.FocusState != Microsoft.UI.Xaml.FocusState.Unfocused)
			RefreshSuggestionList();
	}

	static void MapText(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view)
	{
		var text = view.Text ?? string.Empty;
		if (handler.PlatformView.Text != text)
			handler.PlatformView.Text = text;
	}

	static void MapPlaceholder(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.PlatformView.PlaceholderText = view.Placeholder ?? string.Empty;

	static void MapThreshold(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.UpdateItemsSource();
}
