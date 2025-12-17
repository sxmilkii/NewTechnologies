using NewTechnologies.Model;
using System;
using System.Linq;

namespace NewTechnologies
{
    public static class MaterialCalculator
    {
        /// <summary>
        /// Метод расчета необходимого количества материала
        /// </summary>
        public static int CalculateMaterialRequired(
            int productTypeId,
            int materialTypeId,
            int productQuantity,
            double parameter1,
            double parameter2)
        {
            try
            {
                // Валидация входных параметров
                if (productTypeId <= 0 || materialTypeId <= 0 ||
                    productQuantity <= 0 || parameter1 <= 0 || parameter2 <= 0)
                {
                    return -1;
                }

                using (var db = new ModulyEntities())
                {
                    // Проверяем существование типа продукции
                    var productType = db.ProductTypes
                        .FirstOrDefault(pt => pt.ProductTypeID == productTypeId);

                    if (productType == null)
                    {
                        // Дополнительная проверка в таблице Products
                        var product = db.Products
                            .FirstOrDefault(p => p.ProductTypeID == productTypeId);
                        if (product == null) return -1;
                    }

                    // Проверяем существование типа материала
                    var materialType = db.MaterialTypes
                        .FirstOrDefault(mt => mt.MaterialTypeID == materialTypeId);

                    if (materialType == null)
                    {
                        // Дополнительная проверка в таблице Products
                        var product = db.Products
                            .FirstOrDefault(p => p.MaterialTypeID == materialTypeId);
                        if (product == null) return -1;
                    }

                    // Получаем коэффициенты
                    double productCoefficient = (double)productType.ProductCoefficient;
                    double defectPercentage = materialType.PercentBrake;

                    // Логирование для отладки
                    System.Diagnostics.Debug.WriteLine($"Расчет материала:");
                    System.Diagnostics.Debug.WriteLine($"- Коэффициент продукции: {productCoefficient}");
                    System.Diagnostics.Debug.WriteLine($"- Процент брака: {defectPercentage}%");
                    System.Diagnostics.Debug.WriteLine($"- Параметры: {parameter1} x {parameter2}");
                    System.Diagnostics.Debug.WriteLine($"- Количество: {productQuantity}");

                    // Расчет материала на одну единицу продукции
                    double materialPerUnit = parameter1 * parameter2 * productCoefficient;

                    // Общее количество без брака
                    double totalWithoutDefect = materialPerUnit * productQuantity;

                    // Учитываем брак материала
                    double totalWithDefect = totalWithoutDefect * (1 + defectPercentage / 100);

                    // Округление вверх до целого числа
                    int result = (int)Math.Ceiling(totalWithDefect);

                    System.Diagnostics.Debug.WriteLine($"- Результат: {result} единиц");

                    return result;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка расчета: {ex.Message}");
                return -1;
            }
        }

        /// <summary>
        /// Примеры использования для тестирования
        /// </summary>
        public static void TestExamples()
        {
            Console.WriteLine("=== Примеры расчета материала ===");

            // Пример 1: Производство 100 единиц продукции
            int example1 = CalculateMaterialRequired(1, 1, 100, 10.0, 20.0);
            Console.WriteLine($"Пример 1: Производство 100 шт (10x20 см) -> {example1} ед. материала");

            // Пример 2: Производство 50 единиц продукции
            int example2 = CalculateMaterialRequired(2, 2, 50, 15.5, 25.5);
            Console.WriteLine($"Пример 2: Производство 50 шт (15.5x25.5 см) -> {example2} ед. материала");

            // Пример 3: Ошибка (отрицательное количество)
            int example3 = CalculateMaterialRequired(1, 1, -10, 10.0, 20.0);
            Console.WriteLine($"Пример 3: Ошибка (отрицательное количество) -> {example3} (должно быть -1)");
        }
    }
}