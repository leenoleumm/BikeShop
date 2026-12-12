using System;
using System.Linq;
using System.Windows;

namespace BikeShop
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordTextBox.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                {
                    var user = db.Users.FirstOrDefault(u => u.Login == login && u.Password == password);
                    if (user == null)
                    {
                        MessageBox.Show("Неверный логин или пароль.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var role = db.Roles.FirstOrDefault(r => r.Id == user.RoleId);
                    if (role == null)
                    {
                        MessageBox.Show("Для пользователя не назначена роль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    App.CurrentUserId = user.Id;
                    App.CurrentUserFullName = user.FullName;
                    App.CurrentUserRole = role.Name;
                }

                OpenMainWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить вход: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUserId = 0;
            App.CurrentUserFullName = "Гость";
            App.CurrentUserRole = "Гость";
            OpenMainWindow();
        }

        private void OpenMainWindow()
        {
            new MainWindow().Show();
            Close();
        }
    }
}
