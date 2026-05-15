using DTO.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Data
{
    /// <summary>
    /// Wallet entity matching Python Wallet model
    /// </summary>
    public class Wallet : IBaseEntity
    {
        public Wallet()
        {
            // Initialize with UTC and defaults
            CreateDateTime = DateTime.UtcNow;
            ModifyDateTime = DateTime.UtcNow;
            Balance = 0.00m;
            Currency = "USD";
            WalletTypeString = "cash"; // Store as string, default to "cash"
            Color = "#3B82F6";
            Transactions = new HashSet<Transaction>();
        }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(3)]
        public string Currency { get; set; } = "USD";

        [Column(TypeName = "decimal(10,2)")]
        public decimal Balance { get; set; } = 0.00m;

        // Store as string in database (matches Python implementation)
        [Required]
        [MaxLength(20)]
        [Column("WalletType")] // Maps to WalletType column in database
        public string WalletTypeString { get; set; }

        // NotMapped property for convenient enum access in code
        [NotMapped]
        public WalletType WalletType
        {
            get
            {
                if (Enum.TryParse<WalletType>(WalletTypeString, true, out var result))
                    return result;
                return WalletType.CASH; // Default fallback
            }
            set => WalletTypeString = value.ToString().ToLower();
        }

        [MaxLength(50)]
        public string? CardNumber { get; set; }

        [MaxLength(7)]
        public string Color { get; set; } = "#3B82F6";

        [Required]
        public int UserId { get; set; }

        // Navigation properties
        [ForeignKey(nameof(UserId))]
        public virtual User Owner { get; set; } = null!;

        public virtual ICollection<Transaction> Transactions { get; set; }

        public virtual ICollection<WalletMember> Members { get; set; } = new List<WalletMember>();

        // IBaseEntity implementation
        public DateTime CreateDateTime { get; set; }
        public DateTime ModifyDateTime { get; set; }
        public DateTime? DeleteDateTime { get; set; }
    }
}