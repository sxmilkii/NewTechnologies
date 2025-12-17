using NewTechnologies.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace NewTechnologies
{
    public partial class MainWindow : Window
    {
        private ModulyEntities _context;

        private Dictionary<int, Partners> partnersDict;
        private Dictionary<int, Products> productsDict;
        private Dictionary<int, PartnerTypes> partnerTypesDict;
        private Dictionary<int, Directors> directorsDict;

        public MainWindow()
        {
            InitializeComponent();
            _context = new ModulyEntities();
            LoadDictionaries();
            LoadProductPartners();
        }

        private void LoadDictionaries()
        {
            partnersDict = _context.Partners.ToDictionary(p => p.PartnerID);
            productsDict = _context.Products.ToDictionary(p => p.ProductID);
            partnerTypesDict = _context.PartnerTypes.ToDictionary(pt => pt.PartnerTypeID);
            directorsDict = _context.Directors.ToDictionary(d => d.DirectorID);
        }

        private void LoadProductPartners()
        {
            try
            {
                var productPartners = _context.ProductPartners
                    .OrderByDescending(pp => pp.PartnerProductID)
                    .ToList();

                var totalSalesDict = productPartners
                    .GroupBy(pp => pp.PartnerID)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => (decimal)x.Quantity)
                    );

                var viewModels = productPartners.Select(pp =>
                {
                    partnersDict.TryGetValue(pp.PartnerID, out var partner);
                    productsDict.TryGetValue(pp.ProductID, out var product);

                    decimal totalSales = totalSalesDict.ContainsKey(pp.PartnerID) ? totalSalesDict[pp.PartnerID] : 0m;
                    decimal discount = CalculateDiscount(totalSales);

                    string directorFullName = "Нет данных";
                    if (partner != null && directorsDict.TryGetValue(partner.DirectorID, out var director))
                        directorFullName = $"{director.Surname} {director.Name} {director.MiddleName}";

                    string partnerTypeName = "Не указан";
                    if (partner != null && partnerTypesDict.TryGetValue(partner.PartnerTypeID, out var pt))
                        partnerTypeName = pt.Name;

                    return new RequestViewModel
                    {
                        RequestID = pp.PartnerProductID,
                        Partner = partner,
                        PartnerName = partner?.Name ?? "Не указан",
                        PartnerTypeName = partnerTypeName,
                        ProductQuantity = pp.Quantity,
                        DirectorFullName = directorFullName,
                        Discount = discount,
                        SaleDate = pp.DateSales,
                        ProductName = product?.Name ?? "Неизвестный товар"
                    };
                }).ToList();

                RequestsListBox.ItemsSource = viewModels;
                StatusText.Text = $"Данные загружены успешно. Продаж: {viewModels.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private decimal CalculateDiscount(decimal totalSales)
        {
            if (totalSales > 300000) return 15;
            if (totalSales > 50000) return 10;
            if (totalSales > 10000) return 5;
            return 0;
        }

        private void AddPartnerButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditPartnerWindow(null, LoadProductPartners);
            editWindow.ShowDialog();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is RequestViewModel vm && vm.Partner != null)
            {
                var editWindow = new EditPartnerWindow(vm.Partner, LoadProductPartners);
                editWindow.ShowDialog();
            }
        }

        private void ViewSalesHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (RequestsListBox.SelectedItem is RequestViewModel selectedVm)
                {
                    if (selectedVm.Partner != null)
                    {
                        ShowSalesHistory(selectedVm.Partner.PartnerID);
                    }
                    else
                    {
                        MessageBox.Show("Не удалось получить данные партнера.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("Выберите партнера из списка.",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии истории продаж: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowSalesHistory(int partnerId)
        {
            try
            {
                var salesHistory = (from pp in _context.ProductPartners
                                    join p in _context.Products on pp.ProductID equals p.ProductID
                                    where pp.PartnerID == partnerId
                                    orderby pp.DateSales descending
                                    select new
                                    {
                                        pp.DateSales,
                                        p.Name,
                                        pp.Quantity,
                                        p.MinCostForPartner,
                                        Total = pp.Quantity * p.MinCostForPartner
                                    }).ToList();

                if (salesHistory.Any())
                {
                    string message = "=== История реализации продукции ===\n\n";

                    int totalQuantity = salesHistory.Sum(s => s.Quantity);
                    decimal totalAmount = (decimal)salesHistory.Sum(s => s.Total);

                    message += $"Всего продаж: {salesHistory.Count}\n";
                    message += $"Общее количество: {totalQuantity}\n";
                    message += $"Общая сумма: {totalAmount:C}\n\n";

                    message += "Детализация продаж:\n";
                    message += "------------------------------------------------\n";

                    foreach (var sale in salesHistory)
                    {
                        message += $"{sale.DateSales:dd.MM.yyyy} | {sale.Name} | {sale.Quantity} шт. | {sale.MinCostForPartner:C} | Итого: {sale.Total:C}\n";
                    }

                    var historyWindow = new SalesHistoryWindow(message,
                        partnersDict.ContainsKey(partnerId) ? partnersDict[partnerId].Name : "Неизвестный партнер");
                    historyWindow.Owner = this;
                    historyWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show("Нет данных о продажах для данного партнера.",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке истории продаж: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }

        // НОВЫЙ МЕТОД: Открытие калькулятора материала
        private void MaterialCalculatorButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Открываем окно калькулятора
                var calculatorWindow = new MaterialCalculatorWindow();
                calculatorWindow.Owner = this;
                calculatorWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии калькулятора: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class RequestViewModel
    {
        public int RequestID { get; set; }
        public Partners Partner { get; set; }
        public string PartnerName { get; set; }
        public string PartnerTypeName { get; set; }
        public int ProductQuantity { get; set; }
        public string DirectorFullName { get; set; }
        public DateTime SaleDate { get; set; }
        public string ProductName { get; set; }

        public decimal Discount { get; set; }
        public string DiscountDisplay => $"{Discount}%";

        public string PartnerPhoneFormatted =>
            string.IsNullOrWhiteSpace(Partner?.PhoneNumber)
                ? "Не указан"
                : Partner.PhoneNumber.StartsWith("+7")
                    ? Partner.PhoneNumber
                    : "+7 " + Partner.PhoneNumber;

        public string SaleDateFormatted => SaleDate.ToString("dd.MM.yyyy HH:mm");
    }
}