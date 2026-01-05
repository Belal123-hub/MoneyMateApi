using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Data
{
    [Table("TransactionTags")]
    public class TransactionTag
    {
        public int TransactionId { get; set; }

        public int TagId { get; set; }

        [ForeignKey(nameof(TransactionId))]
        public virtual Transaction Transaction { get; set; } = null!;

        [ForeignKey(nameof(TagId))]
        public virtual Tag Tag { get; set; } = null!;
    }
}