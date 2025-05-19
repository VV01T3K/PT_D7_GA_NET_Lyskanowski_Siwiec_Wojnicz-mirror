using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

/// <summary>
/// Interaction logic for SearchBar.xaml
/// </summary>
public partial class SearchBar : UserControl
{
    public static readonly DependencyProperty ItemTypeProperty = DependencyProperty.Register(
        nameof(ItemType),
        typeof(Type),
        typeof(SearchBar),
        new PropertyMetadata(null, OnItemTypeChanged)
    );

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(SearchBar),
        new PropertyMetadata(null, OnItemsSourceChanged)
    );

    public static readonly DependencyProperty CollectionViewProperty = DependencyProperty.Register(
        nameof(CollectionView),
        typeof(ICollectionView),
        typeof(SearchBar),
        new PropertyMetadata(null)
    );

    public Type? ItemType
    {
        get => (Type?)GetValue(ItemTypeProperty);
        set => SetValue(ItemTypeProperty, value);
    }

    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public ICollectionView? CollectionView
    {
        get => (ICollectionView?)GetValue(CollectionViewProperty);
        set => SetValue(CollectionViewProperty, value);
    }

    public SearchBar()
    {
        InitializeComponent();
    }

    private static void OnItemTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchBar searchBar && searchBar.ItemType != null)
        {
            searchBar.UpdatePropertyList();
        }
    }

    private static void OnItemsSourceChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e
    )
    {
        if (d is SearchBar searchBar)
        {
            searchBar.CollectionView =
                e.NewValue != null ? CollectionViewSource.GetDefaultView(e.NewValue) : null;
        }
    }

    public void UpdatePropertyList()
    {
        if (ItemType == null)
            return;

        var propertyNames = ItemType
            .GetProperties()
            .Select(p =>
            {
                string name = p.Name;
                if (
                    typeof(IEnumerable).IsAssignableFrom(p.PropertyType)
                    && p.PropertyType != typeof(string)
                )
                    return string.Empty;

                if (p.PropertyType.GetInterface(nameof(IComparable)) == null)
                    return string.Empty;

                return name;
            })
            .Where(name => !string.IsNullOrEmpty(name))
            .ToList();

        SearchComboBox.ItemsSource = propertyNames;

        if (propertyNames.Count > 1)
            SearchComboBox.SelectedItem = propertyNames[1];
        else if (propertyNames.Count > 0)
            SearchComboBox.SelectedItem = propertyNames[0];
    }

    public void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CollectionView == null || SearchComboBox.SelectedItem == null)
                return;

            string propertyName = SearchComboBox.SelectedItem.ToString() ?? string.Empty;
            if (string.IsNullOrEmpty(propertyName))
                return;

            string searchText = SearchTextBox.Text;

            if (string.IsNullOrWhiteSpace(searchText))
            {
                CollectionView.Filter = null;
            }
            else
            {
                CollectionView.Filter = item =>
                    MatchesSearchCriteria(item, propertyName, searchText);
            }
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(
                $"You have to finish editing/adding the item before searching.\n{ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    private static bool MatchesSearchCriteria(object item, string propertyName, string searchText)
    {
        if (item == null)
            return false;

        var property = item.GetType().GetProperty(propertyName);
        if (property == null)
            return false;

        var propertyValue = property.GetValue(item);
        if (propertyValue == null)
            return false;

        if (property.PropertyType == typeof(int))
        {
            return MatchesIntegerSearch(propertyValue, searchText);
        }
        else if (property.PropertyType.IsEnum)
        {
            return MatchesEnumSearch(propertyValue, searchText);
        }
        return MatchesStringSearch(propertyValue, searchText);
    }

    private static bool MatchesIntegerSearch(object propertyValue, string searchText)
    {
        if (!int.TryParse(searchText, out int searchNumber))
            return false;

        return ((int)propertyValue) == searchNumber;
    }

    private static bool MatchesEnumSearch(object propertyValue, string searchText)
    {
        string searchTextUpper = searchText.ToUpper();

        if (
            Enum.GetNames(propertyValue.GetType())
                .Select(name => name.ToUpper())
                .Contains(searchTextUpper)
        )
            return propertyValue.ToString()!.ToUpper().Equals(searchTextUpper);
        else
        {
            return Enum.GetName(propertyValue.GetType(), propertyValue)!
                .ToUpper()
                .Contains(searchTextUpper);
        }
    }

    private static bool MatchesStringSearch(object propertyValue, string searchText)
    {
        var stringValue = propertyValue.ToString();
        return stringValue != null
            && stringValue.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    public void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SearchTextBox.Text = string.Empty;

            if (CollectionView != null)
                CollectionView.Filter = null;
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(
                $"You have to finish editing/adding the item before searching.\n{ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
}
