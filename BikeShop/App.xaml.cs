using System.Windows;

namespace BikeShop
{
    public partial class App : Application
    {
        public static int CurrentUserId { get; set; }
        public static string CurrentUserFullName { get; set; }
        public static string CurrentUserRole { get; set; }

        public static bool IsAdmin
        {
            get { return CurrentUserRole == "Администратор"; }
        }

        public static bool IsManager
        {
            get { return CurrentUserRole == "Менеджер"; }
        }

        public static bool CanManageCatalog
        {
            get { return IsAdmin || IsManager; }
        }
    }
}
