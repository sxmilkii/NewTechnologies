using NewTechnologies.Model;
using System;
using System.Linq;
using System.Windows;

namespace NewTechnologies
{
    public partial class MaterialCalculatorWindow : Window
    {
        private ModulyEntities _context;

        public MaterialCalculatorWindow()
        {
            InitializeComponent();
            _context = new ModulyEntities();
            LoadComboBoxes();
        }

        private void LoadComboBoxes()
        {
            try
            {
                // Загружаем типы продукции
                var productTypes = _context.ProductTypes.ToList();
                ProductTypeComboBox.ItemsSource = productTypes;
                if (productTypes.Any())
                    ProductTypeComboBox.SelectedIndex = 0;

                // Загружаем типы материалов
                var materialTypes = _context.MaterialTypes.ToList();
                MaterialTypeComboBox.ItemsSource = materialTypes;
                if (materialTypes.Any())
                    MaterialTypeComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем выбран ли тип продукции (старый синтаксис для C# 7.3)
                var selectedProductType = ProductTypeComboBox.SelectedItem as ProductTypes;
                if (selectedProductType == null)
                {
                    MessageBox.Show("Выберите тип продукции", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем выбран ли тип материала (старый синтаксис для C# 7.3)
                var selectedMaterialType = MaterialTypeComboBox.SelectedItem as MaterialTypes;
                if (selectedMaterialType == null)
                {
                    MessageBox.Show("Выберите тип материала", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем количество продукции
                if (!int.TryParse(QuantityTextBox.Text, out int quantity) || quantity <= 0)
                {
                    MessageBox.Show("Количество продукции должно быть положительным целым числом", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем параметр 1
                if (!double.TryParse(Parameter1TextBox.Text, out double parameter1) || parameter1 <= 0)
                {
                    MessageBox.Show("Параметр 1 должен быть положительным числом", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверяем параметр 2
                if (!double.TryParse(Parameter2TextBox.Text, out double parameter2) || parameter2 <= 0)
                {
                    MessageBox.Show("Параметр 2 должен быть положительным числом", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Получаем ID выбранных элементов
                int productTypeId = selectedProductType.ProductTypeID;
                int materialTypeId = selectedMaterialType.MaterialTypeID;

                // Вызываем метод расчета
                int result = MaterialCalculator.CalculateMaterialRequired(
                    productTypeId, materialTypeId, quantity, parameter1, parameter2);

                // Отображаем результат
                if (result > 0)
                {
                    ResultText.Text = $"✅ Требуется материала: {result} единиц\n" +
                                     $"Тип продукции: {selectedProductType.Name}\n" +
                                     $"Тип материала: {selectedMaterialType.Name}\n" +
                                     $"Количество продукции: {quantity} шт.\n" +
                                     $"Параметры: {parameter1} x {parameter2}";
                    ResultText.Foreground = System.Windows.Media.Brushes.Green;

                    // Показываем детали расчета
                    ShowCalculationDetails(selectedProductType, selectedMaterialType,
                                          quantity, parameter1, parameter2, result);
                }
                else
                {
                    ResultText.Text = "❌ Ошибка расчета. Проверьте введенные данные.";
                    ResultText.Foreground = System.Windows.Media.Brushes.Red;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при расчете: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowCalculationDetails(ProductTypes productType, MaterialTypes materialType,
                                           int quantity, double param1, double param2, int result)
        {
            // Рассчитываем промежуточные значения для отображения
            double productCoefficient = (double)productType.ProductCoefficient;
            double defectPercentage = materialType.PercentBrake;

            double materialPerUnit = param1 * param2 * productCoefficient;
            double totalWithoutDefect = materialPerUnit * quantity;
            double totalWithDefect = totalWithoutDefect * (1 + defectPercentage / 100);

            string details = "=== Детали расчета ===\n\n";
            details += $"Тип продукции: {productType.Name} (ID: {productType.ProductTypeID})\n";
            details += $"Коэффициент продукции: {productType.ProductCoefficient:F2}\n";
            details += $"Тип материала: {materialType.Name} (ID: {materialType.MaterialTypeID})\n";
            details += $"Процент брака: {materialType.PercentBrake:F2}%\n";
            details += $"Количество продукции: {quantity} шт.\n";
            details += $"Параметр 1: {param1:F2}\n";
            details += $"Параметр 2: {param2:F2}\n";
            details += $"\n📊 РАСЧЕТ:\n";
            details += $"1. Материала на единицу:\n";
            details += $"   {param1:F2} × {param2:F2} × {productCoefficient:F2} = {materialPerUnit:F2}\n\n";
            details += $"2. Всего без брака:\n";
            details += $"   {materialPerUnit:F2} × {quantity} = {totalWithoutDefect:F2}\n\n";
            details += $"3. С учетом брака ({defectPercentage:F2}%):\n";
            details += $"   {totalWithoutDefect:F2} × {1 + defectPercentage / 100:F2} = {totalWithDefect:F2}\n\n";
            details += $"4. Округление вверх:\n";
            details += $"   Ceiling({totalWithDefect:F2}) = {result}\n\n";
            details += $"🎯 ИТОГО ТРЕБУЕТСЯ: {result} единиц материала";

            MessageBox.Show(details, "Детали расчета",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _context?.Dispose();
            this.Close();
        }

        private void Parameter1TextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }
    }
}