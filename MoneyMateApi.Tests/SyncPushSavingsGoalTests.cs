using BLL.Services;
using DAL.Data;
using DTO.Enums;
using DTO.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text.Json;
using Xunit;

namespace MoneyMateApi.Tests;

public class SyncPushSavingsGoalTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<(ApplicationDbContext ctx, int userId, int walletId, int categoryId)> SeedUserWalletCategoryAsync(
        ApplicationDbContext ctx, int year, int month)
    {
        var user = new User
        {
            Id = 1,
            UserName = "sync@test.com",
            NormalizedUserName = "SYNC@TEST.COM",
            Email = "sync@test.com",
            NormalizedEmail = "SYNC@TEST.COM",
            EmailConfirmed = true,
            PasswordHash = "unused",
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            FullName = "Sync User"
        };
        ctx.Users.Add(user);

        var wallet = new Wallet
        {
            Id = 1,
            Name = "Savings",
            UserId = user.Id,
            WalletTypeString = "savings",
            Balance = 0,
            Currency = "USD"
        };
        ctx.Wallets.Add(wallet);

        var category = new Category
        {
            Id = 1,
            Name = "Income",
            Type = TransactionType.INCOME,
            UserId = null,
            IsActive = true
        };
        ctx.Categories.Add(category);

        ctx.MonthlySavingsGoals.Add(new MonthlySavingsGoal
        {
            UserId = user.Id,
            Year = year,
            Month = month,
            TargetAmount = 1000,
            CurrentSaved = 500,
            IsActive = true,
            CreateDateTime = DateTime.UtcNow,
            ModifyDateTime = DateTime.UtcNow
        });

        await ctx.SaveChangesAsync();
        return (ctx, user.Id, wallet.Id, category.Id);
    }

    [Fact]
    public async Task RecalculateSavingsGoalForUserMonth_SetsCurrentSaved_FromSavingsWalletIncomeExpense()
    {
        await using var ctx = CreateContext();
        var y = DateTime.UtcNow.Year;
        var m = DateTime.UtcNow.Month;
        var (db, userId, walletId, categoryId) = await SeedUserWalletCategoryAsync(ctx, y, m);

        var midMonth = new DateTime(y, m, 15, 12, 0, 0, DateTimeKind.Utc);
        db.Transactions.Add(new Transaction
        {
            Name = "In",
            Amount = 100,
            Type = TransactionType.INCOME,
            TransactionDate = midMonth,
            WalletId = walletId,
            CategoryId = categoryId,
            UserId = userId,
            IsActive = true,
            CreateDateTime = DateTime.UtcNow,
            ModifyDateTime = DateTime.UtcNow
        });
        db.Transactions.Add(new Transaction
        {
            Name = "Out",
            Amount = 40,
            Type = TransactionType.EXPENSE,
            TransactionDate = midMonth,
            WalletId = walletId,
            CategoryId = categoryId,
            UserId = userId,
            IsActive = true,
            CreateDateTime = DateTime.UtcNow,
            ModifyDateTime = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new SavingsGoalService(db, NullLogger<SavingsGoalService>.Instance);
        await service.RecalculateSavingsGoalForUserMonthAsync(userId, y, m);
        await db.SaveChangesAsync();

        var goal = await db.MonthlySavingsGoals.SingleAsync(g => g.UserId == userId && g.Year == y && g.Month == m);
        Assert.Equal(60, goal.CurrentSaved);
        Assert.Equal(1000, goal.TargetAmount);
    }

    [Fact]
    public async Task SyncPush_IncomeToSavingsWallet_RecalculatesGoal_AndReturnsCurrentSavingsGoal()
    {
        await using var ctx = CreateContext();
        var y = DateTime.UtcNow.Year;
        var m = DateTime.UtcNow.Month;
        var (_, userId, walletId, categoryId) = await SeedUserWalletCategoryAsync(ctx, y, m);

        var midMonth = new DateTime(y, m, 12, 8, 0, 0, DateTimeKind.Utc);
        var resourceJson = JsonSerializer.Serialize(new
        {
            name = "Offline save",
            amount = 100m,
            type = "INCOME",
            transactionDate = midMonth,
            walletId,
            categoryId
        });

        var request = new SyncPushRequest
        {
            Operations =
            [
                new SyncOperationRequest
                {
                    ResourceType = "transaction",
                    OperationType = "create",
                    ResourceId = 0,
                    Resource = JsonDocument.Parse(resourceJson).RootElement
                }
            ]
        };

        var savings = new SavingsGoalService(ctx, NullLogger<SavingsGoalService>.Instance);
        var walletSvcMock = new Mock<IWalletService>();
        walletSvcMock.Setup(w => w.GetAccessibleWalletIdsAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<int> { walletId });
        var perm = new WalletPermissionService(ctx);
        var sync = new SyncService(ctx, NullLogger<SyncService>.Instance, savings, walletSvcMock.Object, perm);

        var response = await sync.PushChangesAsync(userId, request);

        Assert.Single(response.Results);
        Assert.Equal("success", response.Results[0].Status);
        Assert.NotNull(response.CurrentSavingsGoal);
        Assert.Equal(100, response.CurrentSavingsGoal.CurrentSaved);
        Assert.Equal(1000, response.CurrentSavingsGoal.TargetAmount);
        Assert.Equal(m, response.CurrentSavingsGoal.Month);
        Assert.Equal(y, response.CurrentSavingsGoal.Year);
    }

    [Fact]
    public async Task SyncPush_SecondIncomeCreate_IncreasesRecalculatedCurrentSaved()
    {
        await using var ctx = CreateContext();
        var y = DateTime.UtcNow.Year;
        var m = DateTime.UtcNow.Month;
        var (_, userId, walletId, categoryId) = await SeedUserWalletCategoryAsync(ctx, y, m);

        var midMonth = new DateTime(y, m, 5, 10, 0, 0, DateTimeKind.Utc);
        var resourceJson = JsonSerializer.Serialize(new
        {
            name = "One",
            amount = 50m,
            type = "INCOME",
            transactionDate = midMonth,
            walletId,
            categoryId
        });

        var op = new SyncOperationRequest
        {
            ResourceType = "transaction",
            OperationType = "create",
            ResourceId = 0,
            Resource = JsonDocument.Parse(resourceJson).RootElement
        };

        var savings = new SavingsGoalService(ctx, NullLogger<SavingsGoalService>.Instance);
        var walletSvcMock = new Mock<IWalletService>();
        walletSvcMock.Setup(w => w.GetAccessibleWalletIdsAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<int> { walletId });
        var perm = new WalletPermissionService(ctx);
        var sync = new SyncService(ctx, NullLogger<SyncService>.Instance, savings, walletSvcMock.Object, perm);

        var r1 = await sync.PushChangesAsync(userId, new SyncPushRequest { Operations = [op] });
        var r2 = await sync.PushChangesAsync(userId, new SyncPushRequest { Operations = [op] });

        Assert.Equal(50, r1.CurrentSavingsGoal!.CurrentSaved);
        Assert.Equal(100, r2.CurrentSavingsGoal!.CurrentSaved);
    }
}
