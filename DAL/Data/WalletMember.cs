using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Data
{
    [Table("WalletMembers")]
    public class WalletMember
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int WalletId { get; set; }

        [Required]
        public int UserId { get; set; }

        /// <summary>"admin", "editor", or "viewer" (lowercase)</summary>
        [Required]
        [MaxLength(20)]
        public string Role { get; set; } = "viewer";

        [Required]
        public DateTime JoinedAt { get; set; }

        [Required]
        public DateTime ModifyDateTime { get; set; }

        [Required]
        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(WalletId))]
        public virtual Wallet Wallet { get; set; } = null!;

        [ForeignKey(nameof(UserId))]
        public virtual User User { get; set; } = null!;
    }
}
