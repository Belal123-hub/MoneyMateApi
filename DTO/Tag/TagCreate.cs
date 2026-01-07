using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Tag
{
    public class TagCreate
    {
        [Required]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}