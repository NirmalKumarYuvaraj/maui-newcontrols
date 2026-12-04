using System.Collections.ObjectModel;
using AutoCompleteTextView.Controls;

namespace AutoCompleteTextView;

public partial class MainPage : ContentPage
{
	readonly ObservableCollection<string> _fruits =
		["Apple", "Apricot", "Banana", "Blackberry", "Blueberry", "Cherry", "Grape", "Mango", "Orange", "Peach", "Pear", "Pineapple"];

	public MainPage()
	{
		InitializeComponent();

		FruitBox.ItemsSource = _fruits;
		CountryBox.ItemsSource = new List<Country>
		{
			new("India", "IN"), new("Indonesia", "ID"), new("Iceland", "IS"), new("Ireland", "IE"),
			new("United States", "US"), new("United Kingdom", "GB"), new("Germany", "DE"), new("Greece", "GR"),
		};
	}

	void OnFruitSelectionChanged(object? sender, AutoCompleteSelectionChangedEventArgs e) =>
		FruitSelection.Text = $"Selected: {e.SelectedItem ?? "(none)"}";

	void OnCountrySelectionChanged(object? sender, AutoCompleteSelectionChangedEventArgs e) =>
		CountrySelection.Text = e.SelectedItem is Country c ? $"Selected: {c.Name} ({c.Code})" : "Selected: (none)";

	void OnAddFruitClicked(object? sender, EventArgs e)
	{
		if (!_fruits.Contains("Avocado"))
			_fruits.Add("Avocado");
	}
}

public record Country(string Name, string Code);
