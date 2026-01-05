using DAL.Data;
using DTO.Enums;
using Microsoft.AspNetCore.Identity;

public class User : IdentityUser<int>, IBaseEntity
{
    public User()
    {
        // Initialize with UTC
        CreateDateTime = DateTime.UtcNow;
        ModifyDateTime = DateTime.UtcNow;
        IsActive = true;

        // Initialize navigation properties
        Wallets = new HashSet<Wallet>();
        Categories = new HashSet<Category>();
        Transactions = new HashSet<Transaction>();
        Tags = new HashSet<Tag>();
    }

    public string FullName { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public DateTime CreateDateTime { get; set; }
    public DateTime ModifyDateTime { get; set; }
    public DateTime? DeleteDateTime { get; set; }
    public string? Address { get; set; }
    public Gender Gender { get; set; }
    public string? AvatarUrl { get; set; }
    public string DefaultCurrency { get; set; } = "USD";
    public bool IsActive { get; set; }

    // Navigation properties matching Python relationships
    public virtual ICollection<Wallet> Wallets { get; set; }
    public virtual ICollection<Category> Categories { get; set; }
    public virtual ICollection<Transaction> Transactions { get; set; }
    public virtual ICollection<Tag> Tags { get; set; }
}