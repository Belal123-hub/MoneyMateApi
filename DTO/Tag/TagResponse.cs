using System.Text.Json.Serialization;

namespace DTO.Tag
{
    public class TagResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("user_id")]
        public int UserId { get; set; }
    }
}