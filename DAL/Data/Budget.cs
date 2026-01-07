using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Data
{
    [Table("Budgets")]
    public class Budget : IBaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        // Limits - Store as STRING to match Python API
        [Required]
        [Column(TypeName = "varchar(50)")] // Store as string
        public string MonthlyLimit { get; set; } = "0.00";

        [Required]
        [Column(TypeName = "varchar(50)")]
        public string DailyLimit { get; set; } = "0.00";

        // Tracking - Store as STRING to match Python API
        [Required]
        [Column(TypeName = "varchar(50)")]
        public string MonthlySpent { get; set; } = "0.00";

        [Required]
        [Column(TypeName = "varchar(50)")]
        public string DailySpent { get; set; } = "0.00";

        // Period
        [Required]
        public int Month { get; set; }  // 1-12

        [Required]
        public int Year { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime LastUpdatedDate { get; set; } = DateTime.UtcNow.Date; // Store as DateTime but only date part

        // Relationships
        [ForeignKey(nameof(UserId))]
        public virtual User User { get; set; } = null!;

        // IBaseEntity implementation
        public DateTime CreateDateTime { get; set; }
        public DateTime ModifyDateTime { get; set; }
        public DateTime? DeleteDateTime { get; set; }
        public bool IsActive { get; set; } = true;

        // Helper methods to convert between string and decimal
        public decimal GetMonthlyLimitDecimal() => decimal.Parse(MonthlyLimit);
        public decimal GetDailyLimitDecimal() => decimal.Parse(DailyLimit);
        public decimal GetMonthlySpentDecimal() => decimal.Parse(MonthlySpent);
        public decimal GetDailySpentDecimal() => decimal.Parse(DailySpent);

        public void SetMonthlyLimitDecimal(decimal value) => MonthlyLimit = value.ToString("F2");
        public void SetDailyLimitDecimal(decimal value) => DailyLimit = value.ToString("F2");
        public void SetMonthlySpentDecimal(decimal value) => MonthlySpent = value.ToString("F2");
        public void SetDailySpentDecimal(decimal value) => DailySpent = value.ToString("F2");
    }
}