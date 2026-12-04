# AutoCompleteTextView sample

This .NET MAUI sample demonstrates an `AutoCompleteTextView` control: an editable text box that shows matching suggestions from an `ItemsSource`. Selecting a suggestion updates both `Text` and `SelectedItem`.

## Platforms

The control uses native platform views:

| Platform | Native view |
| --- | --- |
| Android | `AppCompatAutoCompleteTextView`, or Material 3 `TextInputLayout` with `MaterialAutoCompleteTextView` |
| iOS and Mac Catalyst | `UITextField` with a `UITableView` dropdown |
| Windows | WinUI `AutoSuggestBox` |

Android uses the Material 3 handler when `UseMaterial3` is enabled in the project; otherwise it uses the standard Android handler. Handler registration is in `MauiProgram.cs`.

## Use the control

Add the control namespace to your XAML:

```xml
<ContentPage
    xmlns:controls="clr-namespace:AutoCompleteTextView.Controls">

    <VerticalStackLayout>
        <controls:AutoCompleteTextView
            ItemsSource="{Binding Countries}"
            Text="{Binding SearchText, Mode=TwoWay}"
            SelectedItem="{Binding SelectedCountry, Mode=TwoWay}"
            DisplayMemberPath="Name"
            Placeholder="Type a country"
            Threshold="2" />
    </VerticalStackLayout>
</ContentPage>
```

For example, `Countries` can be a collection of objects with a public `Name` property. Without `DisplayMemberPath`, each item is displayed using its `ToString()` value.

Or set the properties in C#:

```csharp
var countries = new List<Country>
{
    new("India", "IN"),
    new("Indonesia", "ID"),
    new("Iceland", "IS"),
};

var autocomplete = new AutoCompleteTextView.Controls.AutoCompleteTextView
{
    ItemsSource = countries,
    DisplayMemberPath = nameof(Country.Name),
    Placeholder = "Type a country",
    Threshold = 2,
};
```

The sample page also shows binding a collection of strings and handling `SelectionChanged`:

```csharp
autocomplete.SelectionChanged += (_, e) =>
{
    var selected = e.SelectedItem;
};
```

## Control properties

| Property | Description |
| --- | --- |
| `ItemsSource` | `IEnumerable` of suggestion items. Changes to an `INotifyCollectionChanged` source update the suggestions. |
| `Text` | Current text in the input. Two-way bindable; users may enter text that is not one of the suggestions. |
| `SelectedItem` | The selected original item, or `null` when the text no longer matches the selected item. Two-way bindable. |
| `DisplayMemberPath` | Public property name to display for each item. Defaults to `ToString()`. |
| `Placeholder` | Placeholder text shown when the input is empty. |
| `Threshold` | Minimum number of typed characters before suggestions are shown; defaults to `1`. |
| `SelectionChanged` | Event raised when `SelectedItem` changes. The selected value is available as `e.SelectedItem`. |

Suggestions are matched by prefix, using a case-insensitive comparison.
