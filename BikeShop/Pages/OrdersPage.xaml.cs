using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BikeShop.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            if (!App.IsManager && !App.IsAdmin)
            {
                MessageBox.Show("У вас нет доступа к заказам.");
                return;
            }
            AddOrderButton.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteOrderButton.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                {
                    var orders = db.Orders.ToList();
                    var orderItems = db.OrderItems.ToList();
                    var products = db.Products.ToList();
                    var statuses = db.OrderStatuses.ToList();
                    var pickupPoints = db.PickupPoints.ToList();
                    var users = db.Users.ToList();

                    var orderList = orders.Select(o => new
                    {
                        Order = o,
                        OrderNumber = o.OrderNumber,
                        Articles = string.Join(", ", orderItems.Where(i => i.OrderId == o.Id).Select(i =>
                        {
                            var product = products.FirstOrDefault(p => p.Id == i.ProductId);
                            return product == null ? "" : product.Article + " (" + i.Quantity + " шт.)";
                        }).Where(a => a != "")),
                        StatusName = statuses.FirstOrDefault(s => s.Id == o.StatusId)?.Name ?? "",
                        PickupAddress = pickupPoints.FirstOrDefault(p => p.Id == o.PickupPointId)?.Address ?? "",
                        UserName = users.FirstOrDefault(u => u.Id == o.UserId)?.FullName ?? "",
                        OrderDate = o.OrderDate,
                        DeliveryDate = o.DeliveryDate,
                        PickupCode = o.PickupCode
                    }).ToList();

                    string search = SearchTextBox.Text.Trim().ToLower();
                    if (!string.IsNullOrWhiteSpace(search))
                        orderList = orderList.Where(o => o.OrderNumber.ToString().Contains(search) || o.Articles.ToLower().Contains(search) || o.StatusName.ToLower().Contains(search) || o.PickupAddress.ToLower().Contains(search) || o.UserName.ToLower().Contains(search)).ToList();

                    OrdersDataGrid.ItemsSource = orderList;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказов: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) LoadOrders();
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin) return;
            OrderEditWindow window = new OrderEditWindow { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true) LoadOrders();
        }

        private void OrdersDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!App.IsAdmin || OrdersDataGrid.SelectedItem == null) return;
            dynamic selected = OrdersDataGrid.SelectedItem;
            int id = selected.Order.Id;
            OrderEditWindow window = new OrderEditWindow(id) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true) LoadOrders();
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin) return;
            if (OrdersDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            dynamic selected = OrdersDataGrid.SelectedItem;
            int id = selected.Order.Id;
            if (MessageBox.Show("Удалить выбранный заказ и его состав?", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                using (var transaction = db.Database.BeginTransaction())
                {
                    var items = db.OrderItems.Where(i => i.OrderId == id).ToList();
                    foreach (var item in items)
                    {
                        var product = db.Products.FirstOrDefault(p => p.Id == item.ProductId);
                        if (product != null) product.StockQuantity += item.Quantity;
                    }
                    db.OrderItems.RemoveRange(items);
                    var order = db.Orders.FirstOrDefault(o => o.Id == id);
                    if (order != null) db.Orders.Remove(order);
                    db.SaveChanges();
                    transaction.Commit();
                }
                LoadOrders();
                MessageBox.Show("Заказ удалён.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления заказа: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
