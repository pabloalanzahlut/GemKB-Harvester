using System;
using System.Collections.Generic;
using System.Linq;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public static class CategoryService
    {
        public static List<Category> Expenses { get; } = InitializeExpenses();
        public static List<Category> Incomes { get; } = InitializeIncomes();

        private static List<Category> InitializeExpenses()
        {
            var list = new List<Category>
            {
                new Category("👶", "Niños", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("💳", "Deuda", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🎓", "Educación", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🎮", "Ocio", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("💰", "Gastos diarios", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🎁", "Regalos", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🏥", "Salud/médicos", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🏠", "Vivienda", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🛡️", "Seguros", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🐶", "Mascotas", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("💻", "Tecnología", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("🚗", "Transporte", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("✈️", "Viajes", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("💡", "Servicios básicos", new List<string>{"Sin Subcategoría"}, CategoryType.Expense),
                new Category("📦", "Otros", new List<string>{"Sin Subcategoría"}, CategoryType.Expense)
            };
            // Subcategories can be extended later if needed.
            return list;
        }

        private static List<Category> InitializeIncomes()
        {
            var list = new List<Category>
            {
                new Category("💼", "Nómina", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("💵", "Propinas y Bonos", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("🔄", "Transferencias y Reembolsos", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("💹", "Ingresos por Inversiones", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("🏢", "Alquileres", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("💻", "Negocios Digitales", new List<string>{"Sin Subcategoría"}, CategoryType.Income),
                new Category("🚀", "Ingresos Alternativos", new List<string>{"Sin Subcategoría"}, CategoryType.Income)
            };
            return list;
        }

        public static string MapToMainCategory(string input, bool isIncome)
        {
            if (string.IsNullOrWhiteSpace(input)) return "Sin Clasificar";
            var categories = isIncome ? Incomes : Expenses;
            var normalized = input.Trim();

            // Exact match
            foreach (var c in categories)
            {
                if (string.Equals(c.Name, normalized, StringComparison.OrdinalIgnoreCase))
                    return c.Name;
            }

            // Containment match
            foreach (var c in categories)
            {
                if (normalized.IndexOf(c.Name, StringComparison.OrdinalIgnoreCase) >= 0)
                    return c.Name;
            }

            return isIncome ? "Sin Clasificar" : "Sin Clasificar";
        }

        public static List<string> GetSubCategories(string mainCategory, bool isIncome)
        {
            var cat = (isIncome ? Incomes : Expenses).FirstOrDefault(c => string.Equals(c.Name, mainCategory, StringComparison.OrdinalIgnoreCase));
            return cat?.SubCategories ?? new List<string> { "Sin Subcategoría" };
        }
    }
}
