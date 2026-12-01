using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class Category
    {
        public string Emoji { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<string> SubCategories { get; set; } = new();
        public CategoryType Type { get; set; }
        public string Color { get; set; } = "#6366f1";
        public bool IsInvestment { get; set; }
        public InvestmentType? InvestmentCategory { get; set; }

        public Category() { }

        public Category(string emoji, string name, List<string> subCategories, CategoryType type, string color = "#6366f1", bool isInvestment = false, InvestmentType? investmentType = null)
        {
            Emoji = emoji;
            Name = name;
            SubCategories = subCategories;
            Type = type;
            Color = color;
            IsInvestment = isInvestment;
            InvestmentCategory = investmentType;
        }

        public string DisplayName => $"{Emoji} {Name}";
    }

    public enum CategoryType
    {
        Expense,
        Income
    }

    public enum InvestmentType
    {
        FireCashFlow,
        Growth,
        Protection,
        ProfessionalLeverage,
        Emerging,
        OtherVehicles
    }
}
