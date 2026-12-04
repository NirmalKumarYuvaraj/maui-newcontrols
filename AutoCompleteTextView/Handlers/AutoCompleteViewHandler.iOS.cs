using AutoCompleteTextView.Controls;
using CoreGraphics;
using Foundation;
using UIKit;
using AutoCompleteTextViewControl = global::AutoCompleteTextView.Controls.AutoCompleteTextView;

namespace AutoCompleteTextView.Handlers;

// iOS / Mac Catalyst: UIKit has no autocomplete control, so a UITextField is paired with
// a UITableView drop down that is hosted in the window and anchored to the text field.
public partial class AutoCompleteViewHandler
{
	const float RowHeight = 44f;
	const int MaxVisibleRows = 5;

	UITableView? _dropDown;
	List<AutoCompleteSuggestion> _matches = [];
	NSObject? _keyboardObserver;
	nfloat _keyboardTop = nfloat.MaxValue;

	protected override UITextField CreatePlatformView() => new()
	{
		BorderStyle = UITextBorderStyle.RoundedRect,
		AutocorrectionType = UITextAutocorrectionType.No,
		AutocapitalizationType = UITextAutocapitalizationType.None,
		ReturnKeyType = UIReturnKeyType.Done,
	};

	protected override void ConnectHandler(UITextField platformView)
	{
		base.ConnectHandler(platformView);
		platformView.EditingChanged += OnEditingChanged;
		platformView.EditingDidBegin += OnEditingChanged;
		platformView.EditingDidEnd += OnEditingDidEnd;
		platformView.ShouldReturn = OnShouldReturn;
		_keyboardObserver = UIKeyboard.Notifications.ObserveWillChangeFrame((s, e) =>
		{
			_keyboardTop = e.FrameEnd.Y;
			if (_dropDown?.Superview is not null)
				UpdateDropDown();
		});
	}

	protected override void DisconnectHandler(UITextField platformView)
	{
		platformView.EditingChanged -= OnEditingChanged;
		platformView.EditingDidBegin -= OnEditingChanged;
		platformView.EditingDidEnd -= OnEditingDidEnd;
		platformView.ShouldReturn = null;
		_keyboardObserver?.Dispose();
		_keyboardObserver = null;
		HideDropDown();
		_dropDown?.Dispose();
		_dropDown = null;
		base.DisconnectHandler(platformView);
	}

	void OnEditingChanged(object? sender, EventArgs e)
	{
		var text = PlatformView.Text ?? string.Empty;
		if (VirtualView is not null && (VirtualView.Text ?? string.Empty) != text)
			VirtualView.Text = text;

		UpdateDropDown();
	}

	void OnEditingDidEnd(object? sender, EventArgs e) => HideDropDown();

	bool OnShouldReturn(UITextField textField)
	{
		// Return picks the first suggestion if the drop down is open.
		if (_dropDown?.Superview is not null && _matches.Count > 0)
			OnSuggestionSelected(0);

		textField.ResignFirstResponder();
		return true;
	}

	void OnSuggestionSelected(int index)
	{
		if (VirtualView is null || index < 0 || index >= _matches.Count)
			return;

		var item = _matches[index].Item;
		HideDropDown();
		VirtualView.ChooseSuggestion(item);
	}

	void UpdateItemsSource()
	{
		if (PlatformView.IsFirstResponder)
			UpdateDropDown();
	}

	static void MapText(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view)
	{
		var text = view.Text ?? string.Empty;
		if (handler.PlatformView.Text != text)
			handler.PlatformView.Text = text;
	}

	static void MapPlaceholder(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.PlatformView.Placeholder = view.Placeholder;

	static void MapThreshold(AutoCompleteViewHandler handler, AutoCompleteTextViewControl view) =>
		handler.UpdateItemsSource();

	void UpdateDropDown()
	{
		var text = PlatformView.Text ?? string.Empty;
		var threshold = Math.Max(1, VirtualView?.Threshold ?? 1);
		_matches = text.Length >= threshold ? GetMatches(text) : [];

		var window = PlatformView.Window;
		if (_matches.Count == 0 || window is null || !PlatformView.IsFirstResponder)
		{
			HideDropDown();
			return;
		}

		_dropDown ??= CreateDropDown();
		_dropDown.ReloadData();

		var anchor = PlatformView.ConvertRectToView(PlatformView.Bounds, window);
		var desired = (nfloat)(Math.Min(_matches.Count, MaxVisibleRows) * RowHeight);
		var bottomLimit = (nfloat)Math.Min((double)_keyboardTop, (double)(window.Bounds.Height - window.SafeAreaInsets.Bottom));
		var spaceBelow = bottomLimit - anchor.Bottom;
		var spaceAbove = anchor.Top - window.SafeAreaInsets.Top;

		CGRect frame;
		if (spaceBelow >= desired || spaceBelow >= spaceAbove)
			frame = new CGRect(anchor.X, anchor.Bottom, anchor.Width, (nfloat)Math.Min((double)desired, Math.Max(0, (double)spaceBelow)));
		else
		{
			var height = (nfloat)Math.Min((double)desired, (double)spaceAbove);
			frame = new CGRect(anchor.X, anchor.Top - height, anchor.Width, height);
		}

		_dropDown.Frame = frame;
		if (_dropDown.Superview != window)
		{
			_dropDown.RemoveFromSuperview();
			window.AddSubview(_dropDown);
		}

		window.BringSubviewToFront(_dropDown);
	}

	void HideDropDown() => _dropDown?.RemoveFromSuperview();

	UITableView CreateDropDown()
	{
		var table = new UITableView(CGRect.Empty, UITableViewStyle.Plain)
		{
			RowHeight = RowHeight,
			Source = new SuggestionSource(this),
			BackgroundColor = UIColor.SystemBackground,
		};
		table.Layer.BorderColor = UIColor.Separator.CGColor;
		table.Layer.BorderWidth = 1;
		table.Layer.CornerRadius = 6;
		return table;
	}

	sealed class SuggestionSource(AutoCompleteViewHandler handler) : UITableViewSource
	{
		const string CellId = "AutoCompleteCell";
		readonly WeakReference<AutoCompleteViewHandler> _handler = new(handler);

		public override nint RowsInSection(UITableView tableView, nint section) =>
			_handler.TryGetTarget(out var h) ? h._matches.Count : 0;

		public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
		{
			var cell = tableView.DequeueReusableCell(CellId) ?? new UITableViewCell(UITableViewCellStyle.Default, CellId);
			var config = UIListContentConfiguration.CellConfiguration;
			if (_handler.TryGetTarget(out var h) && indexPath.Row < h._matches.Count)
				config.Text = h._matches[indexPath.Row].DisplayText;
			cell.ContentConfiguration = config;
			return cell;
		}

		public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
		{
			tableView.DeselectRow(indexPath, false);
			if (_handler.TryGetTarget(out var h))
				h.OnSuggestionSelected(indexPath.Row);
		}
	}
}
