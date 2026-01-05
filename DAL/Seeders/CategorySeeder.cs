using DAL.Data;
using DTO.Enums;

namespace DAL.Seeders
{
    public static class CategorySeeder
    {
        public static void SeedCategories(ApplicationDbContext context)
        {
            if (context.Categories.Any())
                return;

            var defaultCategories = new List<Category>
            {
                // Expense categories
                new Category { Name = "Foods & Drinks", Type = TransactionType.EXPENSE, Color = "#18D2E6", Icon = "utensils" },
                new Category { Name = "Shopping", Type = TransactionType.EXPENSE, Color = "#F6BDE9", Icon = "shopping-bag" },
                new Category { Name = "Housing", Type = TransactionType.EXPENSE, Color = "#FFAB4C", Icon = "home" },
                new Category { Name = "Transportation", Type = TransactionType.EXPENSE, Color = "#AE45FF", Icon = "bus" },
                new Category { Name = "Vehicle", Type = TransactionType.EXPENSE, Color = "#403BD7", Icon = "car" },
                new Category { Name = "Entertainment", Type = TransactionType.EXPENSE, Color = "#E53838", Icon = "film" },
                new Category { Name = "Communication", Type = TransactionType.EXPENSE, Color = "#FFCB66", Icon = "phone" },
                new Category { Name = "Investments", Type = TransactionType.EXPENSE, Color = "#53D258", Icon = "chart-line" },
                new Category { Name = "Others", Type = TransactionType.EXPENSE, Color = "#4E5C75", Icon = "ellipsis-h" },
                
                // Income categories
                new Category { Name = "Refunds", Type = TransactionType.INCOME, Color = "#18E637", Icon = "arrow-in" },
                new Category { Name = "Rental Income", Type = TransactionType.INCOME, Color = "#D90BAA", Icon = "home" },
                new Category { Name = "Gambling", Type = TransactionType.INCOME, Color = "#AC5C02", Icon = "cards" },
                new Category { Name = "Lending", Type = TransactionType.INCOME, Color = "#1676BA", Icon = "arrow-out" },
                new Category { Name = "Sale", Type = TransactionType.INCOME, Color = "#ABC418", Icon = "coins" },
                new Category { Name = "Wage, invoices", Type = TransactionType.INCOME, Color = "#16A0A4", Icon = "money-hand" },
                new Category { Name = "Gifts", Type = TransactionType.INCOME, Color = "#CFA147", Icon = "gift" },
                new Category { Name = "Dues & grants", Type = TransactionType.INCOME, Color = "#0F6AD2", Icon = "check" },
                new Category { Name = "Interests", Type = TransactionType.INCOME, Color = "#4520DE", Icon = "pencentage" },
                new Category { Name = "Others", Type = TransactionType.INCOME, Color = "#4E5C75", Icon = "ellipsis-h" },
                
                // Transfer categories (system categories - no user_id)
                new Category { Name = "Transfer Out", Type = TransactionType.TRANSFER, Color = "#FFA500", Icon = "arrow-up", UserId = null },
                new Category { Name = "Transfer In", Type = TransactionType.TRANSFER, Color = "#32CD32", Icon = "arrow-down", UserId = null }
            };

            foreach (var category in defaultCategories)
            {
                category.CreateDateTime = DateTime.UtcNow;
                category.ModifyDateTime = DateTime.UtcNow;
                category.IsActive = true;
            }

            context.Categories.AddRange(defaultCategories);
            context.SaveChanges();
        }
    }
}