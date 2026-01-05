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
        }
    }
}