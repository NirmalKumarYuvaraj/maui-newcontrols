using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.Widget;
using AutoCompleteTextView.Controls;
using Java.Lang;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;

namespace AutoCompleteTextView.Handlers;

// Android: native AutoCompleteTextView with a custom adapter/filter so the original items are preserved.
public partial class AutoCompleteViewHandler
{
	SuggestionAdapter? _adapter;

	protected override AppCompatAutoCompleteTextView CreatePlatformView()
	{
		_adapter = new SuggestionAdapter(Context);
		var view = new AppCompatAutoCompleteTextView(Context) { Threshold = 1, Adapter = _adapter };
		view.SetSingleLine(true);
		return view;
	}

	protected override void ConnectHandler(AppCompatAutoCompleteTextView platformView)
	{
		base.ConnectHandler(platformView);
		platformView.TextChanged += OnPlatformTextChanged;
		platformView.ItemClick += OnPlatformItemClick;
	}

	protected override void DisconnectHandler(AppCompatAutoCompleteTextView platformView)
	{
		platformView.TextChanged -= OnPlatformTextChanged;
		platformView.ItemClick -= OnPlatformItemClick;
		base.DisconnectHandler(platformView);
	}

	void OnPlatformTextChanged(object? sender, Android.Text.TextChangedEventArgs e)
	{
		var text = PlatformView.Text ?? string.Empty;
		if (VirtualView is not null && (VirtualView.Text ?? string.Empty) != text)
			VirtualView.Text = text;
	}

	void OnPlatformItemClick(object? sender, AdapterView.ItemClickEventArgs e)
	{
		if (VirtualView is not null && _adapter?.GetSuggestion(e.Position) is { } suggestion)
			VirtualView.ChooseSuggestion(suggestion.Item);
	}

	void UpdateItemsSource()
	{
		if (_adapter is null)
			return;

		_adapter.SetItems(_suggestions);
		if (PlatformView.HasFocus && (PlatformView.Text?.Length ?? 0) >= PlatformView.Threshold)
			_adapter.Filter.InvokeFilter(PlatformView.Text);
	}

	static void MapText(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view)
	{
		var text = view.Text ?? string.Empty;
		if (handler.PlatformView.Text == text)
			return;

		// filter: false updates the text without opening the drop down.
		handler.PlatformView.SetText(new Java.Lang.String(text), false);
		handler.PlatformView.SetSelection(text.Length);
	}

	static void MapPlaceholder(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.PlatformView.Hint = view.Placeholder;

	static void MapThreshold(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.PlatformView.Threshold = System.Math.Max(1, view.Threshold);

	internal sealed class SuggestionAdapter(Context context) : BaseAdapter, IFilterable
	{
		SuggestionFilter? _filter;

		internal volatile List<AutoCompleteSuggestion> AllItems = [];
		List<AutoCompleteSuggestion> _filtered = [];

		public Filter Filter => _filter ??= new SuggestionFilter(this);

		public override int Count => _filtered.Count;

		public void SetItems(List<AutoCompleteSuggestion> items)
		{
			AllItems = items;
			_filtered = [];
			NotifyDataSetChanged();
		}

		internal void Publish(List<AutoCompleteSuggestion> items)
		{
			_filtered = items;
			if (items.Count > 0)
				NotifyDataSetChanged();
			else
				NotifyDataSetInvalidated();
		}

		public AutoCompleteSuggestion? GetSuggestion(int position) =>
			position >= 0 && position < _filtered.Count ? _filtered[position] : null;

		// AutoCompleteTextView writes this value into the text box when an item is clicked.
		public override Java.Lang.Object? GetItem(int position) => new Java.Lang.String(_filtered[position].DisplayText);

		public override long GetItemId(int position) => position;

		public override Android.Views.View GetView(int position, Android.Views.View? convertView, ViewGroup? parent)
		{
			var view = convertView as TextView
				?? (TextView)LayoutInflater.From(context)!.Inflate(Android.Resource.Layout.SimpleDropDownItem1Line, parent, false)!;
			view.Text = _filtered[position].DisplayText;
			return view;
		}
	}

	// Runs on a background thread; it only reads the immutable snapshot.
	sealed class SuggestionFilter(SuggestionAdapter adapter) : Filter
	{
		protected override FilterResults PerformFiltering(ICharSequence? constraint)
		{
			var text = constraint?.ToString();
			var matches = adapter.AllItems.Where(s => AutoCompleteTextViewControl.IsMatch(s.DisplayText, text)).ToList();
			return new FilterResults { Values = new ManagedHolder(matches), Count = matches.Count };
		}

		protected override void PublishResults(ICharSequence? constraint, FilterResults? results) =>
			adapter.Publish((results?.Values as ManagedHolder)?.Items ?? []);
	}

	sealed class ManagedHolder(List<AutoCompleteSuggestion> items) : Java.Lang.Object
	{
		public List<AutoCompleteSuggestion> Items { get; } = items;
	}
}
