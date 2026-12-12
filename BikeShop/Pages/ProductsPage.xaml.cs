using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BikeShop.Pages
{
    public partial class ProductsPage : Page
    {
        private static bool isProductWindowOpen;

        public ProductsPage()
        {
            InitializeComponent();
            SearchTextBox.Visibility = App.CanManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            DiscountComboBox.Visibility = App.CanManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            SortComboBox.Visibility = App.CanManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadProducts();
        }

        private string GetImageSource(string imagePath)
        {
            string path = string.IsNullOrWhiteSpace(imagePath) ? "Images/picture.png" : imagePath;
            if (path.StartsWith("/") || path.StartsWith("\\")) path = path.TrimStart('/', '\\');
            string fullPath = Path.IsPathRooted(path) ? path : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            if (!File.Exists(fullPath))
                fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
            return new Uri(fullPath, UriKind.Absolute).AbsoluteUri;
        }

        private void LoadProducts()
        {
            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                {
                    var products = db.Products.ToList();
                    var categories = db.Categories.ToList();
                    var manufacturers = db.Manufacturers.ToList();
                    var suppliers = db.Suppliers.ToList();

                    var productList = products.Select(p => new
                    {
                        Product = p,
                        CategoryName = categories.FirstOrDefault(c => c.Id == p.CategoryId)?.Name ?? "",
                        ManufacturerName = manufacturers.FirstOrDefault(m => m.Id == p.ManufacturerId)?.Name ?? "",
                        SupplierName = suppliers.FirstOrDefault(s => s.Id == p.SupplierId)?.Name ?? "",
                        ImageSource = GetImageSource(p.ImagePath),
                        FinalPrice = p.Price * (100 - p.Discount) / 100m,
                        IsHighDiscount = p.Discount > 15,
                        DiscountVisibility = p.Discount > 0 ? Visibility.Visible : Visibility.Collapsed
                    }).ToList();

                    if (App.CanManageCatalog)
                    {
                        string searchText = SearchTextBox.Text.Trim().ToLower();
                        if (!string.IsNullOrWhiteSpace(searchText))
                        {
                            productList = productList.Where(p =>
                                (p.Product.Article ?? "").ToLower().Contains(searchText) ||
                                (p.Product.Name ?? "").ToLower().Contains(searchText) ||
                                (p.Product.Unit ?? "").ToLower().Contains(searchText) ||
                                (p.Product.Description ?? "").ToLower().Contains(searchText) ||
                                p.CategoryName.ToLower().Contains(searchText) ||
                                p.ManufacturerName.ToLower().Contains(searchText) ||
                                p.SupplierName.ToLower().Contains(searchText)).ToList();
                        }

                        string discountFilter = (DiscountComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
                        if (discountFilter == "0-11.99%")
                            productList = productList.Where(p => p.Product.Discount >= 0 && p.Product.Discount < 12).ToList();
                        else if (discountFilter == "12-18.99%")
                            productList = productList.Where(p => p.Product.Discount >= 12 && p.Product.Discount < 19).ToList();
                        else if (discountFilter == "19% и более")
                            productList = productList.Where(p => p.Product.Discount >= 19).ToList();

                        string sortType = (SortComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
                        switch (sortType)
                        {
                            case "Цена: по возрастанию": productList = productList.OrderBy(p => p.Product.Price).ToList(); break;
                            case "Цена: по убыванию": productList = productList.OrderByDescending(p => p.Product.Price).ToList(); break;
                            case "Количество: по возрастанию": productList = productList.OrderBy(p => p.Product.StockQuantity).ToList(); break;
                            case "Количество: по убыванию": productList = productList.OrderByDescending(p => p.Product.StockQuantity).ToList(); break;
                            case "Скидка: по возрастанию": productList = productList.OrderBy(p => p.Product.Discount).ToList(); break;
                            case "Скидка: по убыванию": productList = productList.OrderByDescending(p => p.Product.Discount).ToList(); break;
                        }
                    }

                    ProductsDataGrid.ItemsSource = productList;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить товары: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded && App.CanManageCatalog) LoadProducts();
        }

        private void DiscountComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && App.CanManageCatalog) LoadProducts();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && App.CanManageCatalog) LoadProducts();
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin || isProductWindowOpen) return;
            isProductWindowOpen = true;
            try
            {
                ProductEditWindow window = new ProductEditWindow { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true) LoadProducts();
            }
            finally { isProductWindowOpen = false; }
        }

        private void ProductsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!App.IsAdmin || isProductWindowOpen || ProductsDataGrid.SelectedItem == null) return;
            dynamic selectedItem = ProductsDataGrid.SelectedItem;
            int id = selectedItem.Product.Id;
            isProductWindowOpen = true;
            try
            {
                ProductEditWindow window = new ProductEditWindow(id) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true) LoadProducts();
            }
            finally { isProductWindowOpen = false; }
        }
    }
}
