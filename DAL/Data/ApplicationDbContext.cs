using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DAL.Data
{
    public class ApplicationDbContext : IdentityDbContext<User, Role, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public override DbSet<User> Users { get; set; }
        public override DbSet<Role> Roles { get; set; }
        public DbSet<UserRefreshToken> UserRefreshTokens { get; set; }
        public DbSet<Wallet> Wallets { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<TransactionTag> TransactionTags { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<FinancialSummary> FinancialSummaries { get; set; }
        public DbSet<CategoryLimit> CategoryLimits { get; set; }
        public DbSet<MonthlySavingsGoal> MonthlySavingsGoals { get; set; }
        public DbSet<Goal> Goals { get; set; }
        public DbSet<WalletMember> WalletMembers { get; set; }



        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure Transaction
            builder.Entity<Transaction>(entity =>
            {
                entity.HasIndex(t => t.UserId);
                entity.HasIndex(t => t.WalletId);
                entity.HasIndex(t => t.CategoryId);

                entity.HasOne(t => t.Wallet)
                    .WithMany(w => w.Transactions)
                    .HasForeignKey(t => t.WalletId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Category)
                    .WithMany(c => c.Transactions)
                    .HasForeignKey(t => t.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.User)
                    .WithMany(u => u.Transactions)
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(t => t.Tags)
                    .WithMany(t => t.Transactions)
                    .UsingEntity<TransactionTag>(
                        j => j.HasOne(tt => tt.Tag)
                            .WithMany()
                            .HasForeignKey(tt => tt.TagId),
                        j => j.HasOne(tt => tt.Transaction)
                            .WithMany()
                            .HasForeignKey(tt => tt.TransactionId),
                        j => j.HasKey(tt => new { tt.TransactionId, tt.TagId }));
            });

            // Configure Tag
            builder.Entity<Tag>(entity =>
            {
                entity.HasIndex(t => t.UserId);
                entity.HasIndex(t => new { t.UserId, t.Name })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");
            });

            // Configure Category
            builder.Entity<Category>(entity =>
            {
                entity.HasIndex(c => c.UserId);
            });

            // Configure Wallet (add if not already configured)
            builder.Entity<Wallet>(entity =>
            {
                entity.HasIndex(w => w.UserId);
                entity.HasIndex(w => new { w.UserId, w.Name })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");
            });
            // Configure Budget
            builder.Entity<Budget>(entity =>
            {
                entity.HasIndex(b => b.UserId);
                entity.HasIndex(b => new { b.UserId, b.Month, b.Year })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");

                entity.HasOne(b => b.User)
                    .WithMany()
                    .HasForeignKey(b => b.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<FinancialSummary>(entity =>
            {
                entity.HasIndex(fs => fs.UserId);
                entity.HasIndex(fs => new { fs.UserId, fs.Month, fs.Year })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");

                entity.HasOne(fs => fs.User)
                    .WithMany()
                    .HasForeignKey(fs => fs.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<CategoryLimit>(entity =>
            {
                entity.HasIndex(cl => cl.UserId);
                entity.HasIndex(cl => new { cl.UserId, cl.CategoryId })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");

                entity.HasOne(cl => cl.User)
                    .WithMany()
                    .HasForeignKey(cl => cl.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cl => cl.Category)
                    .WithMany()
                    .HasForeignKey(cl => cl.CategoryId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure MonthlySavingsGoal
            builder.Entity<MonthlySavingsGoal>(entity =>
            {
                entity.HasIndex(msg => msg.UserId);
                entity.HasIndex(msg => new { msg.UserId, msg.Month, msg.Year })
                    .IsUnique()
                    .HasFilter("\"DeleteDateTime\" IS NULL");

                entity.HasOne(msg => msg.User)
                    .WithMany()
                    .HasForeignKey(msg => msg.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Goal
            builder.Entity<Goal>(entity =>
            {
                entity.HasIndex(g => g.UserId);
                entity.HasOne(g => g.User)
                    .WithMany()
                    .HasForeignKey(g => g.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<WalletMember>(entity =>
            {
                entity.HasIndex(m => m.WalletId);
                entity.HasIndex(m => m.UserId);
                entity.HasIndex(m => new { m.WalletId, m.UserId })
                    .IsUnique()
                    .HasFilter("\"IsActive\" = true");

                entity.HasOne(m => m.Wallet)
                    .WithMany(w => w.Members)
                    .HasForeignKey(m => m.WalletId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.User)
                    .WithMany()
                    .HasForeignKey(m => m.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}