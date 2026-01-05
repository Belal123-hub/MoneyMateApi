using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Transaction
{
    public class TransactionCreate : TransactionBase
    {
        [JsonPropertyName("tags")]
        public List<int> Tags { get; set; } = new List<int>();
    }
}