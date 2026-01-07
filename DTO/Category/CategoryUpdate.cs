using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Category
{
    public class CategoryUpdate
    {
        [StringLength(100)]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [StringLength(7)]
        [JsonPropertyName("color")]
        public string? Color { get; set; }

        [StringLength(50)]
        [JsonPropertyName("icon")]
        public string? Icon { get; set; }
    }
}