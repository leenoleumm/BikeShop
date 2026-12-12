using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BikeShop
{
    public partial class OrderEditWindow : Window
    {
        private int? orderId;
        private ObservableCollection<OrderItems> orderItems = new ObservableCollection<OrderItems>();

        public OrderEditWindow()
        {
            InitializeComponent();
            if (!App.IsAdmin)
            {
                MessageBox.Show("У вас нет прав для добавления заказов.");
                Close();
                return;
            }
            Title = "Добавление заказа";
            OrderDatePicker.SelectedDate = DateTime.Today;
            DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(7);
            LoadDirectories();
            OrderItemsDataGrid.ItemsSource = orderItems;
        }

        public OrderEditWindow(int id)
        {
            InitializeComponent();
            if (!App.IsAdmin)
            {
                MessageBox.Show("У вас нет прав для редактирования заказов.");
                Close();
                return;
            }
            orderId = id;
            Title = "Редактирование заказа";
            WindowTitleTextBlock.Text = "Редактирование заказа";
            LoadDirectories();
            LoadOrder();
        }

        private void LoadDirectories()
        {
            using (BikeShopDBEntities db = new BikeShopDBEntities())
            {
                UserComboBox.ItemsSource = db.Users.ToList();
                PickupPointComboBox.ItemsSource = db.PickupPoints.ToList();
                StatusComboBox.ItemsSource = db.OrderStatuses.ToList();
                ProductComboBox.ItemsSource = db.Products.ToList();
            }
        }

        private void LoadOrder()
        {
            using (BikeShopDBEntities db = new BikeShopDBEntities())
            {
                var order = db.Orders.FirstOrDefault(o => o.Id == orderId);
                if (order == null)
                {
                    MessageBox.Show("Заказ не найден.");
                    Close();
                    return;
                }
                OrderNumberTextBox.Text = order.OrderNumber.ToString();
                UserComboBox.SelectedValue = order.UserId;
                PickupPointComboBox.SelectedValue = order.PickupPointId;
                StatusComboBox.SelectedValue = order.StatusId;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;
                PickupCodeTextBox.Text = order.PickupCode.ToString();
                foreach (var item in db.OrderItems.Where(i => i.OrderId == order.Id).ToList())
                    orderItems.Add(new OrderItems { Id = item.Id, OrderId = item.OrderId, ProductId = item.ProductId, Quantity = item.Quantity });
            }
            RefreshOrderItems();
        }

        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }
            int productId = (int)ProductComboBox.SelectedValue;
            int quantity;
            if (!int.TryParse(QuantityTextBox.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }
            var existingItem = orderItems.FirstOrDefault(i => i.ProductId == productId);
            if (existingItem != null) existingItem.Quantity += quantity;
            else orderItems.Add(new OrderItems { ProductId = productId, Quantity = quantity });
            QuantityTextBox.Text = "1";
            RefreshOrderItems();
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrderItemsDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите товар в составе заказа.");
                return;
            }
            dynamic selected = OrderItemsDataGrid.SelectedItem;
            int productId = selected.ProductId;
            var item = orderItems.FirstOrDefault(i => i.ProductId == productId);
            if (item != null) orderItems.Remove(item);
            RefreshOrderItems();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin) return;
            int orderNumber, pickupCode;
            if (!int.TryParse(OrderNumberTextBox.Text, out orderNumber) || orderNumber <= 0)
            {
                MessageBox.Show("Введите корректный номер заказа.");
                return;
            }
            if (!int.TryParse(PickupCodeTextBox.Text, out pickupCode) || pickupCode < 0)
            {
                MessageBox.Show("Введите корректный код получения.");
                return;
            }
            if (UserComboBox.SelectedValue == null || PickupPointComboBox.SelectedValue == null || StatusComboBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните все поля заказа.");
                return;
            }
            if (OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Укажите даты заказа и выдачи.");
                return;
            }
            if (DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.");
                return;
            }
            if (orderItems.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один товар в заказ.");
                return;
            }

            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                using (var transaction = db.Database.BeginTransaction())
                {
                    if (db.Orders.Any(o => o.OrderNumber == orderNumber && o.Id != (orderId ?? 0)))
                    {
                        MessageBox.Show("Заказ с таким номером уже существует.");
                        return;
                    }
                    var order = orderId.HasValue ? db.Orders.FirstOrDefault(o => o.Id == orderId.Value) : new Orders();
                    if (order == null)
                    {
                        MessageBox.Show("Заказ не найден.");
                        return;
                    }
                    order.OrderNumber = orderNumber;
                    order.UserId = (int)UserComboBox.SelectedValue;
                    order.PickupPointId = (int)PickupPointComboBox.SelectedValue;
                    order.StatusId = (int)StatusComboBox.SelectedValue;
                    order.OrderDate = OrderDatePicker.SelectedDate.Value;
                    order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;
                    order.PickupCode = pickupCode;
                    if (!orderId.HasValue)
                    {
                        db.Orders.Add(order);
                        db.SaveChanges();
                    }
                    if (!UpdateStock(db, order.Id)) return;
                    var oldItems = db.OrderItems.Where(i => i.OrderId == order.Id).ToList();
                    db.OrderItems.RemoveRange(oldItems);
                    foreach (var item in orderItems)
                        db.OrderItems.Add(new OrderItems { OrderId = order.Id, ProductId = item.ProductId, Quantity = item.Quantity });
                    db.SaveChanges();
                    transaction.Commit();
                }
                MessageBox.Show("Заказ успешно сохранён.");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения заказа: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshOrderItems()
        {
            using (BikeShopDBEntities db = new BikeShopDBEntities())
            {
                var items = orderItems.Select(item =>
                {
                    Products product = db.Products.FirstOrDefault(p => p.Id == item.ProductId);
                    return new
                    {
                        ProductId = item.ProductId,
                        Article = product?.Article ?? "",
                        ProductName = product?.Name ?? "Товар не найден",
                        Price = product?.Price ?? 0m,
                        Quantity = item.Quantity,
                        Total = (product?.Price ?? 0m) * item.Quantity
                    };
                }).ToList();
                OrderItemsDataGrid.ItemsSource = items;
            }
        }

        private bool UpdateStock(BikeShopDBEntities db, int currentOrderId)
        {
            var oldItems = db.OrderItems.Where(i => i.OrderId == currentOrderId).ToList();
            var oldQuantities = oldItems.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
            var newQuantities = orderItems.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
            var productIds = oldQuantities.Keys.Union(newQuantities.Keys).ToList();

            foreach (int id in productIds)
            {
                Products product = db.Products.FirstOrDefault(p => p.Id == id);
                if (product == null)
                {
                    MessageBox.Show("Один из товаров заказа не найден.");
                    return false;
                }
                int oldQuantity = oldQuantities.ContainsKey(id) ? oldQuantities[id] : 0;
                int newQuantity = newQuantities.ContainsKey(id) ? newQuantities[id] : 0;
                int difference = newQuantity - oldQuantity;
                if (difference > product.StockQuantity)
                {
                    MessageBox.Show("Недостаточно товара на складе: " + product.Name + ". Доступно: " + product.StockQuantity + ".");
                    return false;
                }
            }

            foreach (int id in productIds)
            {
                Products product = db.Products.First(p => p.Id == id);
                int oldQuantity = oldQuantities.ContainsKey(id) ? oldQuantities[id] : 0;
                int newQuantity = newQuantities.ContainsKey(id) ? newQuantities[id] : 0;
                product.StockQuantity -= newQuantity - oldQuantity;
            }
            return true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
