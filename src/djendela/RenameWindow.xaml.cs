using System.Windows;
using System.Windows.Controls;

namespace Djendela;

public partial class RenameWindow : Window
{
    public RenameWindow(string currentName, bool willDisconnect)
    {
        Theme.Attach(this);
        InitializeComponent();
        WarningText.Visibility = willDisconnect ? Visibility.Visible : Visibility.Collapsed;
        NameBox.Text = currentName;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string NewName => NameBox.Text.Trim();

    private void OnNameChanged(object sender, TextChangedEventArgs e)
    {
        var problem = DeviceName.Problem(NewName);
        ProblemText.Text = problem ?? "";
        ProblemText.Visibility = problem is null ? Visibility.Collapsed : Visibility.Visible;
        SaveButton.IsEnabled = problem is null;
    }

    private void OnSave(object sender, RoutedEventArgs e) => DialogResult = true;
}
