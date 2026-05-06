using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Data
{
    [Table("MonthlySavingsGoals")]
    public class MonthlySavingsGoal : IBaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int Month { get; set; }  // 1-12

        [Required]
        public int Year { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal TargetAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal CurrentSaved { get; set; }

        // Relationships
        [ForeignKey(nameof(UserId))]
        public virtual User User { get; set; } = null!;

        // IBaseEntity implementation
        public DateTime CreateDateTime { get; set; }
        public DateTime ModifyDateTime { get; set; }
        public DateTime? DeleteDateTime { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
