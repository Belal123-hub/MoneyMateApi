using BLL.Services;
using DAL.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BLL.Configuration
{
    public static class ApplicationConfiguration
    {
        public static void ConfigureBll(this WebApplicationBuilder builder)
        {
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IWalletPermissionService, WalletPermissionService>();
            builder.Services.AddScoped<IWalletService, WalletService>();
            builder.Services.AddScoped<IFileService, FileService>();
            builder.Services.AddScoped<ITransactionService, TransactionService>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IBudgetService, BudgetService>();
            builder.Services.AddScoped<IFinancialSummaryService, FinancialSummaryService>();
            builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
            builder.Services.AddScoped<ICurrencyService, CurrencyService>();
            builder.Services.AddScoped<ITagService, TagService>();
            builder.Services.AddScoped<ICategoryLimitService, CategoryLimitService>();
            builder.Services.AddScoped<ISavingsGoalService, SavingsGoalService>();
            builder.Services.AddScoped<IGoalService, GoalService>();
            builder.Services.AddScoped<ISyncService, SyncService>();
        }
    }
}
