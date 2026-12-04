using Android.Content;
using Android.Views;
using Android.Widget;
using Google.Android.Material.TextField;
using Microsoft.Maui.Handlers;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;

namespace AutoCompleteTextView.Handlers;

public class AutoCompleteViewHandler2 : ViewHandler<AutoCompleteTextViewControl, MauiMaterialTextInputLayout>
{
	public static readonly IPropertyMapper<AutoCompleteTextViewControl, AutoCompleteViewHandler2> Mapper =
		new PropertyMapper<AutoCompleteTextViewControl, AutoCompleteViewHandler2>(ViewMapper)
		{
			[nameof(AutoCompleteTextViewControl.ItemsSource)] = MapItemsSource,
			[nameof(AutoCompleteTextViewControl.DisplayMemberPath)] = MapItemsSource,
			[nameof(AutoCompleteTextViewControl.Text)] = MapText,
			[nameof(AutoCompleteTextViewControl.SelectedItem)] = MapSelectedItem,
			[nameof(AutoCompleteTextViewControl.Placeholder)] = MapPlaceholder,
			[nameof(AutoCompleteTextViewControl.Threshold)] = MapThreshold,
		};

	AutoCompleteViewHandler.SuggestionAdapter? _adapter;
	MauiMaterialAutoCompleteTextView? _textView;

	public AutoCompleteViewHandler2() : base(Mapper)
	{
	}

	protected override MauiMaterialTextInputLayout CreatePlatformView()
	{
		var layout = new MauiMaterialTextInputLayout(Context)
		{
			BoxBackgroundMode = TextInputLayout.BoxBackgroundOutline,
		};
		_adapter = new AutoCompleteViewHandler.SuggestionAdapter(layout.Context!);
		_textView = new MauiMaterialAutoCompleteTextView(layout.Context!)
		{
			Id = Android.Views.View.GenerateViewId(),
			Threshold = 1,
			Adapter = _adapter,
			InputType = Android.Text.InputTypes.ClassText,
		};
		_textView.SetSingleLine(true);
		layout.AddView(_textView);
		return layout;
	}

	protected override void ConnectHandler(MauiMaterialTextInputLayout platformView)
	{

		base.ConnectHandler(platformView);
		_textView!.TextChanged += OnPlatformTextChanged;
		_textView.ItemClick += OnPlatformItemClick;
	}

	protected override void DisconnectHandler(MauiMaterialTextInputLayout platformView)
	{
		if (_textView is not null)
		{
			_textView.TextChanged -= OnPlatformTextChanged;
			_textView.ItemClick -= OnPlatformItemClick;
			_textView.DismissDropDown();
			_textView.Adapter = null;
		}
		_adapter?.Dispose();
		_adapter = null;
		base.DisconnectHandler(platformView);
	}

	void OnPlatformTextChanged(object? sender, Android.Text.TextChangedEventArgs e)
	{
		var text = _textView!.Text ?? string.Empty;
		if ((VirtualView.Text ?? string.Empty) != text)
			VirtualView.Text = text;
	}

	void OnPlatformItemClick(object? sender, AdapterView.ItemClickEventArgs e)
	{
		if (_adapter?.GetSuggestion(e.Position) is { } suggestion)
			VirtualView.ChooseSuggestion(suggestion.Item);
	}

	void RefreshSuggestions()
	{
		if (_textView is null || _adapter is null)
			return;

		if (_textView.HasFocus && (_textView.Text?.Length ?? 0) >= _textView.Threshold)
			_adapter.Filter.InvokeFilter(_textView.Text);
		else
			_textView.DismissDropDown();
	}

	static void MapItemsSource(AutoCompleteViewHandler2 handler, AutoCompleteTextViewControl view)
	{
		handler._adapter?.SetItems(view.CreateSuggestions());
		handler.RefreshSuggestions();
	}

	static void MapText(AutoCompleteViewHandler2 handler, AutoCompleteTextViewControl view)
	{
		var textView = handler._textView!;
		var text = view.Text ?? string.Empty;
		if (textView.Text == text)
			return;

		textView.SetText(new Java.Lang.String(text), false);
		textView.SetSelection(text.Length);
		textView.DismissDropDown();
	}

	static void MapSelectedItem(AutoCompleteViewHandler2 handler, AutoCompleteTextViewControl view)
	{
		if (view.SelectedItem is not null)
		{
			view.Text = view.GetDisplayText(view.SelectedItem);
			handler._textView?.DismissDropDown();
		}
	}

	static void MapPlaceholder(AutoCompleteViewHandler2 handler, AutoCompleteTextViewControl view) =>
		handler.PlatformView.Hint = view.Placeholder;

	static void MapThreshold(AutoCompleteViewHandler2 handler, AutoCompleteTextViewControl view)
	{
		handler._textView!.Threshold = Math.Max(1, view.Threshold);
		handler.RefreshSuggestions();
	}
}

public class MauiMaterialTextInputLayout : TextInputLayout
{
	public MauiMaterialTextInputLayout(Context context) : base(context)
	{
	}

	protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
	{
		// Same as MAUI's EntryHandler2: fill the available width instead of wrapping content.
		if (MeasureSpec.GetMode(widthMeasureSpec) == MeasureSpecMode.AtMost && MeasureSpec.GetSize(widthMeasureSpec) > 0)
			widthMeasureSpec = MeasureSpec.MakeMeasureSpec(MeasureSpec.GetSize(widthMeasureSpec), MeasureSpecMode.Exactly);

		base.OnMeasure(widthMeasureSpec, heightMeasureSpec);
	}
}

// AutoCompleteTextView resolves autoCompleteTextViewStyle (not editTextStyle), so it does not pick up
// TextInputLayout's outlined padding. Without this overlay it uses compact AppCompat padding and is clipped.
public class MauiMaterialAutoCompleteTextView : MaterialAutoCompleteTextView
{
	public MauiMaterialAutoCompleteTextView(Context context)
		: base(new AndroidX.AppCompat.View.ContextThemeWrapper(context,
			global::AutoCompleteTextView.Resource.Style.ThemeOverlay_Material3_AutoCompleteTextView_OutlinedBox))
	{
	}

	protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
	{
		if (MeasureSpec.GetMode(heightMeasureSpec) == MeasureSpecMode.AtMost && MeasureSpec.GetSize(heightMeasureSpec) > 0 && MaxLines == 1)
			heightMeasureSpec = MeasureSpec.MakeMeasureSpec(MeasureSpec.GetSize(heightMeasureSpec), MeasureSpecMode.Exactly);

		base.OnMeasure(widthMeasureSpec, heightMeasureSpec);
	}
}
