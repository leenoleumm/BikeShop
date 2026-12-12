using System.Windows;
using BikeShop.Pages;

namespace BikeShop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            UserNameTextBlock.Text = App.CurrentUserFullName + " (" + App.CurrentUserRole + ")";
            OrdersButton.Visibility = App.IsManager || App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            MainFrame.Navigate(new ProductsPage());
        }

        private void ProductsButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ProductsPage());
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (App.IsManager || App.IsAdmin)
                MainFrame.Navigate(new OrdersPage());
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}
