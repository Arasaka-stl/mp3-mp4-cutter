using System.Windows;

namespace MediaEditor.App.Views;

public partial class ErrorDialog : Window
{
    public ErrorDialog(string message, string? details)
    {
        InitializeComponent();
        MessageText.Text = message;
        DetailsText.Text = details ?? "";
        DetailsExpander.Visibility = string.IsNullOrWhiteSpace(details) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => Close();
}
