using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PersonalFinanceTracker
{
    class Transaction
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }

        public string Type => Amount >= 0 ? "Дохід" : "Витрата";

        public override string ToString()
        {
            return $"{Date:yyyy-MM-dd}\t{Math.Abs(Amount):F2}\t{Type}\t{Description}\t{Category}";
        }
    }

    class Program
    {
        static readonly List<Transaction> transactions = new List<Transaction>();
        const string FileName = "transactions.txt";

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            LoadTransactions();

            while (true)
            {
                Console.WriteLine("\n=== Облік особистих фінансів ===");
                Console.WriteLine("1. Додати транзакцію");
                Console.WriteLine("2. Переглянути всі транзакції");
                Console.WriteLine("3. Показати поточний баланс");
                Console.WriteLine("4. Сформувати звіт за період");
                Console.WriteLine("5. Завершити роботу");
                Console.Write("Оберіть пункт меню (1-5): ");

                string choice = Console.ReadLine()?.Trim() ?? "";

                switch (choice)
                {
                    case "1":
                        AddTransaction();
                        break;
                    case "2":
                        ViewAllTransactions();
                        break;
                    case "3":
                        ShowBalance();
                        break;
                    case "4":
                        PeriodReport();
                        break;
                    case "5":
                        SaveTransactions();
                        Console.WriteLine("Дані збережено. Роботу програми завершено.");
                        return;
                    default:
                        Console.WriteLine("Невірний вибір. Спробуйте ще раз.");
                        break;
                }
            }
        }

        static void AddTransaction()
        {
            Console.WriteLine("\n--- Додавання транзакції ---");

            Transaction transaction = new Transaction
            {
                Date = DateTime.Today
            };

            Console.WriteLine($"Дата операції встановлена автоматично: {transaction.Date:yyyy-MM-dd}");

            Console.Write("Опис операції: ");
            transaction.Description = ReadRequiredText("Опис не може бути порожнім.");

            Console.Write("Сума операції (додатна — дохід, від'ємна — витрата): ");
            string amountInput = (Console.ReadLine() ?? "").Replace(',', '.');

            if (!decimal.TryParse(amountInput, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            {
                Console.WriteLine("Помилка: суму введено некоректно.");
                return;
            }

            transaction.Amount = amount;

            Console.Write("Категорія операції: ");
            transaction.Category = ReadRequiredText("Категорія не може бути порожньою.");

            transactions.Add(transaction);
            Console.WriteLine("Транзакцію успішно додано до списку фінансових операцій.");
        }

        static void ViewAllTransactions()
        {
            if (transactions.Count == 0)
            {
                Console.WriteLine("Фінансові транзакції відсутні.");
                return;
            }

            Console.WriteLine("\nДата\t\tСума\tТип\tОпис\tКатегорія");
            Console.WriteLine(new string('-', 80));

            foreach (Transaction transaction in transactions.OrderBy(t => t.Date))
            {
                Console.WriteLine(transaction);
            }
        }

        static void ShowBalance()
        {
            decimal balance = transactions.Sum(t => t.Amount);
            Console.WriteLine($"\nПоточний баланс: {balance:F2} грн");
        }

        static void PeriodReport()
        {
            Console.Write("Введіть початкову дату (yyyy-MM-dd): ");
            if (!TryReadDate(out DateTime startDate))
            {
                Console.WriteLine("Помилка: дату введено некоректно.");
                return;
            }

            Console.Write("Введіть кінцеву дату (yyyy-MM-dd): ");
            if (!TryReadDate(out DateTime endDate))
            {
                Console.WriteLine("Помилка: дату введено некоректно.");
                return;
            }

            if (startDate > endDate)
            {
                Console.WriteLine("Помилка: початкова дата не може бути пізнішою за кінцеву.");
                return;
            }

            List<Transaction> selectedTransactions = transactions
                .Where(t => t.Date >= startDate && t.Date <= endDate)
                .OrderBy(t => t.Date)
                .ToList();

            decimal income = selectedTransactions.Where(t => t.Amount >= 0).Sum(t => t.Amount);
            decimal expenses = selectedTransactions.Where(t => t.Amount < 0).Sum(t => Math.Abs(t.Amount));
            decimal balance = income - expenses;

            Console.WriteLine($"\nЗвіт за період {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
            Console.WriteLine(new string('-', 80));

            if (selectedTransactions.Count == 0)
            {
                Console.WriteLine("За вибраний період транзакції відсутні.");
            }
            else
            {
                Console.WriteLine("Дата\t\tСума\tТип\tОпис\tКатегорія");
                Console.WriteLine(new string('-', 80));
                foreach (Transaction transaction in selectedTransactions)
                {
                    Console.WriteLine(transaction);
                }
            }

            Console.WriteLine(new string('-', 80));
            Console.WriteLine($"Доходи: {income:F2} грн | Витрати: {expenses:F2} грн | Баланс: {balance:F2} грн");
        }

        static void LoadTransactions()
        {
            if (!File.Exists(FileName))
            {
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(FileName);

                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    string[] parts = line.Split('\t');

                    if (parts.Length >= 4 &&
                        DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) &&
                        decimal.TryParse(parts[1].Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                    {
                        transactions.Add(new Transaction
                        {
                            Date = date,
                            Amount = amount,
                            Description = parts[2],
                            Category = parts[3]
                        });
                    }
                }

                Console.WriteLine($"Завантажено транзакцій: {transactions.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка завантаження даних: {ex.Message}");
            }
        }

        static void SaveTransactions()
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(FileName, false, System.Text.Encoding.UTF8))
                {
                    foreach (Transaction transaction in transactions)
                    {
                        writer.WriteLine($"{transaction.Date:yyyy-MM-dd}\t{transaction.Amount.ToString(CultureInfo.InvariantCulture)}\t{transaction.Description}\t{transaction.Category}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка збереження даних: {ex.Message}");
            }
        }

        static string ReadRequiredText(string errorMessage)
        {
            while (true)
            {
                string value = Console.ReadLine()?.Trim() ?? "";

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }

                Console.WriteLine(errorMessage);
                Console.Write("Введіть значення повторно: ");
            }
        }

        static bool TryReadDate(out DateTime date)
        {
            string input = Console.ReadLine()?.Trim() ?? "";
            return DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
