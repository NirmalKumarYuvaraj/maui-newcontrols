using System.Collections;
using System.Collections.Specialized;
using System.Reflection;

namespace AutoCompleteTextView.Controls;

/// <summary>
/// Text box with a suggestion drop down, rendered with the native control of each platform:
/// Android AutoCompleteTextView, Windows AutoSuggestBox and a UITextField + UITableView on iOS/Mac Catalyst.
/// </summary>
public class AutoCompleteTextView : View
{
	public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
		nameof(ItemsSource), typeof(IEnumerable), typeof(AutoCompleteTextView),
		propertyChanged: (b, o, n) => ((AutoCompleteTextView)b).OnItemsSourceChanged(o as IEnumerable, n as IEnumerable));

	public static readonly BindableProperty TextProperty = BindableProperty.Create(
		nameof(Text), typeof(string), typeof(AutoCompleteTextView), string.Empty, BindingMode.TwoWay,
		propertyChanged: (b, o, n) => ((AutoCompleteTextView)b).OnTextChanged((string?)n));

	public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
		nameof(SelectedItem), typeof(object), typeof(AutoCompleteTextView), null, BindingMode.TwoWay,
		propertyChanged: (b, o, n) => ((AutoCompleteTextView)b).SelectionChanged?.Invoke(b, new AutoCompleteSelectionChangedEventArgs(n)));

	public static readonly BindableProperty DisplayMemberPathProperty = BindableProperty.Create(
		nameof(DisplayMemberPath), typeof(string), typeof(AutoCompleteTextView));

	public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
		nameof(Placeholder), typeof(string), typeof(AutoCompleteTextView));

	public static readonly BindableProperty ThresholdProperty = BindableProperty.Create(
		nameof(Threshold), typeof(int), typeof(AutoCompleteTextView), 1);

	public IEnumerable? ItemsSource
	{
		get => (IEnumerable?)GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public string? Text
	{
		get => (string?)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public object? SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	/// <summary>Property of each item used as the display text. When null, ToString() is used.</summary>
	public string? DisplayMemberPath
	{
		get => (string?)GetValue(DisplayMemberPathProperty);
		set => SetValue(DisplayMemberPathProperty, value);
	}

	public string? Placeholder
	{
		get => (string?)GetValue(PlaceholderProperty);
		set => SetValue(PlaceholderProperty, value);
	}

	/// <summary>Minimum number of typed characters before suggestions are shown.</summary>
	public int Threshold
	{
		get => (int)GetValue(ThresholdProperty);
		set => SetValue(ThresholdProperty, value);
	}

	public event EventHandler<AutoCompleteSelectionChangedEventArgs>? SelectionChanged;

	public static bool IsMatch(string displayText, string? text) =>
		!string.IsNullOrEmpty(text) && displayText.StartsWith(text, StringComparison.CurrentCultureIgnoreCase);

	public string GetDisplayText(object? item)
	{
		if (item is null)
			return string.Empty;

		var path = DisplayMemberPath;
		if (!string.IsNullOrEmpty(path))
		{
			var property = item.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance);
			if (property is not null)
				return property.GetValue(item)?.ToString() ?? string.Empty;
		}

		return item.ToString() ?? string.Empty;
	}

	/// <summary>Snapshot of the items source, safe to filter from any thread.</summary>
	public List<AutoCompleteSuggestion> CreateSuggestions()
	{
		var result = new List<AutoCompleteSuggestion>();
		if (ItemsSource is null)
			return result;

		foreach (var item in ItemsSource)
		{
			if (item is not null)
				result.Add(new AutoCompleteSuggestion(item, GetDisplayText(item)));
		}

		return result;
	}

	/// <summary>Called by the platform handlers when the user picks a suggestion.</summary>
	public void ChooseSuggestion(object item)
	{
		SelectedItem = item;
		Text = GetDisplayText(item);
	}

	void OnTextChanged(string? text)
	{
		// Editing the text after a selection invalidates the selection (free text is allowed).
		if (SelectedItem is not null && GetDisplayText(SelectedItem) != (text ?? string.Empty))
			SelectedItem = null;
	}

	void OnItemsSourceChanged(IEnumerable? oldValue, IEnumerable? newValue)
	{
		if (oldValue is INotifyCollectionChanged oldCollection)
			oldCollection.CollectionChanged -= OnCollectionChanged;
		if (newValue is INotifyCollectionChanged newCollection)
			newCollection.CollectionChanged += OnCollectionChanged;
	}

	void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
		MainThread.BeginInvokeOnMainThread(() => Handler?.UpdateValue(nameof(ItemsSource)));
}

public sealed class AutoCompleteSuggestion(object item, string displayText)
{
	public object Item { get; } = item;
	public string DisplayText { get; } = displayText;
	public override string ToString() => DisplayText;
}

public sealed class AutoCompleteSelectionChangedEventArgs(object? selectedItem) : EventArgs
{
	public object? SelectedItem { get; } = selectedItem;
}
