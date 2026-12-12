using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BikeShop
{
    public partial class ProductEditWindow : Window
    {
        private int? productId;
        private string selectedImagePath;
        private string oldImagePath;

        public ProductEditWindow()
        {
            InitializeComponent();
            if (!App.IsAdmin)
            {
                MessageBox.Show("У вас нет прав для добавления товаров.");
                Close();
                return;
            }
            Title = "Добавление товара";
            WindowTitleTextBlock.Text = "Добавление товара";
            IdLabel.Visibility = Visibility.Collapsed;
            IdTextBox.Visibility = Visibility.Collapsed;
            LoadDirectories();
        }

        public ProductEditWindow(int id)
        {
            InitializeComponent();
            if (!App.IsAdmin)
            {
                MessageBox.Show("У вас нет прав для редактирования товаров.");
                Close();
                return;
            }
            productId = id;
            Title = "Редактирование товара";
            WindowTitleTextBlock.Text = "Редактирование товара";
            DeleteProductButton.Visibility = Visibility.Visible;
            LoadDirectories();
            LoadProduct();
        }

        private void LoadDirectories()
        {
            using (BikeShopDBEntities db = new BikeShopDBEntities())
            {
                CategoryComboBox.ItemsSource = db.Categories.ToList();
                ManufacturerComboBox.ItemsSource = db.Manufacturers.ToList();
                SupplierComboBox.ItemsSource = db.Suppliers.ToList();
            }
        }

        private void LoadProduct()
        {
            using (BikeShopDBEntities db = new BikeShopDBEntities())
            {
                var product = db.Products.FirstOrDefault(p => p.Id == productId);
                if (product == null)
                {
                    MessageBox.Show("Товар не найден.");
                    Close();
                    return;
                }
                IdTextBox.Text = product.Id.ToString();
                ArticleTextBox.Text = product.Article;
                NameTextBox.Text = product.Name;
                UnitTextBox.Text = product.Unit;
                PriceTextBox.Text = product.Price.ToString(CultureInfo.CurrentCulture);
                DiscountTextBox.Text = product.Discount.ToString();
                StockQuantityTextBox.Text = product.StockQuantity.ToString();
                DescriptionTextBox.Text = product.Description;
                CategoryComboBox.SelectedValue = product.CategoryId;
                ManufacturerComboBox.SelectedValue = product.ManufacturerId;
                SupplierComboBox.SelectedValue = product.SupplierId;
                oldImagePath = product.ImagePath;
                selectedImagePath = null;
                ShowImage(oldImagePath);
                ImagePathTextBlock.Text = string.IsNullOrWhiteSpace(oldImagePath) ? "Изображение не выбрано" : oldImagePath;
            }
        }

        private string ResolveImagePath(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath)) return null;
            if (imagePath.StartsWith("/") || imagePath.StartsWith("\\")) imagePath = imagePath.TrimStart('/', '\\');
            return Path.IsPathRooted(imagePath) ? imagePath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imagePath);
        }

        private void ShowImage(string imagePath)
        {
            string fullPath = ResolveImagePath(imagePath);
            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
            {
                ProductImage.Source = null;
                return;
            }
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            ProductImage.Source = bitmap;
        }

        private string SaveResizedImage(string sourcePath)
        {
            string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            Directory.CreateDirectory(imagesFolder);
            string fileName = Guid.NewGuid().ToString("N") + ".jpg";
            string destination = Path.Combine(imagesFolder, fileName);

            BitmapImage source = new BitmapImage();
            source.BeginInit();
            source.UriSource = new Uri(sourcePath, UriKind.Absolute);
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.EndInit();
            source.Freeze();

            double scale = Math.Min(300.0 / source.PixelWidth, 200.0 / source.PixelHeight);
            double width = source.PixelWidth * scale;
            double height = source.PixelHeight * scale;
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                context.DrawRectangle(Brushes.White, null, new Rect(0, 0, 300, 200));
                context.DrawImage(source, new Rect((300 - width) / 2, (200 - height) / 2, width, height));
            }
            RenderTargetBitmap bitmap = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.QualityLevel = 90;
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = new FileStream(destination, FileMode.Create)) encoder.Save(stream);
            return Path.Combine("Images", fileName);
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp" };
            if (dialog.ShowDialog() == true)
            {
                selectedImagePath = dialog.FileName;
                ShowImage(selectedImagePath);
                ImagePathTextBlock.Text = Path.GetFileName(selectedImagePath);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin) return;
            if (string.IsNullOrWhiteSpace(ArticleTextBox.Text) || string.IsNullOrWhiteSpace(NameTextBox.Text) || string.IsNullOrWhiteSpace(UnitTextBox.Text))
            {
                MessageBox.Show("Заполните обязательные поля.");
                return;
            }

            decimal price;
            int discount, stockQuantity;
            if (!decimal.TryParse(PriceTextBox.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out price) &&
                !decimal.TryParse(PriceTextBox.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                MessageBox.Show("Введите корректную цену.");
                return;
            }
            if (price <= 0)
            {
                MessageBox.Show("Цена должна быть больше нуля.");
                return;
            }
            if (!int.TryParse(DiscountTextBox.Text, out discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100.");
                return;
            }
            if (!int.TryParse(StockQuantityTextBox.Text, out stockQuantity) || stockQuantity < 0)
            {
                MessageBox.Show("Количество не может быть отрицательным.");
                return;
            }
            if (CategoryComboBox.SelectedValue == null || ManufacturerComboBox.SelectedValue == null || SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию, производителя и поставщика.");
                return;
            }

            string savedImagePath = oldImagePath;
            string createdImagePath = null;
            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                {
                    var product = productId.HasValue ? db.Products.FirstOrDefault(p => p.Id == productId.Value) : new Products();
                    if (product == null)
                    {
                        MessageBox.Show("Товар не найден.");
                        return;
                    }
                    if (db.Products.Any(p => p.Article == ArticleTextBox.Text.Trim() && p.Id != (productId ?? 0)))
                    {
                        MessageBox.Show("Товар с таким артикулом уже существует.");
                        return;
                    }
                    if (!string.IsNullOrWhiteSpace(selectedImagePath))
                    {
                        createdImagePath = SaveResizedImage(selectedImagePath);
                        savedImagePath = createdImagePath;
                    }

                    product.Article = ArticleTextBox.Text.Trim();
                    product.Name = NameTextBox.Text.Trim();
                    product.Unit = UnitTextBox.Text.Trim();
                    product.Price = price;
                    product.Discount = discount;
                    product.StockQuantity = stockQuantity;
                    product.Description = DescriptionTextBox.Text.Trim();
                    product.CategoryId = (int)CategoryComboBox.SelectedValue;
                    product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                    product.SupplierId = (int)SupplierComboBox.SelectedValue;
                    product.ImagePath = savedImagePath;
                    if (!productId.HasValue) db.Products.Add(product);
                    db.SaveChanges();
                }

                if (!string.IsNullOrWhiteSpace(oldImagePath) && oldImagePath != savedImagePath)
                {
                    string oldFullPath = ResolveImagePath(oldImagePath);
                    if (!string.IsNullOrWhiteSpace(oldFullPath) && File.Exists(oldFullPath)) File.Delete(oldFullPath);
                }
                MessageBox.Show("Товар успешно сохранён.");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(createdImagePath))
                {
                    string createdFullPath = ResolveImagePath(createdImagePath);
                    if (File.Exists(createdFullPath)) File.Delete(createdFullPath);
                }
                MessageBox.Show("Ошибка сохранения товара: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.IsAdmin || !productId.HasValue) return;
            if (MessageBox.Show("Вы действительно хотите удалить товар?", "Удаление товара", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                using (BikeShopDBEntities db = new BikeShopDBEntities())
                {
                    if (db.OrderItems.Any(i => i.ProductId == productId.Value))
                    {
                        MessageBox.Show("Нельзя удалить товар, который присутствует в заказах.");
                        return;
                    }
                    var product = db.Products.FirstOrDefault(p => p.Id == productId.Value);
                    if (product != null)
                    {
                        string imagePath = product.ImagePath;
                        db.Products.Remove(product);
                        db.SaveChanges();
                        string fullPath = ResolveImagePath(imagePath);
                        if (!string.IsNullOrWhiteSpace(fullPath) && File.Exists(fullPath)) File.Delete(fullPath);
                    }
                }
                MessageBox.Show("Товар удалён.");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
