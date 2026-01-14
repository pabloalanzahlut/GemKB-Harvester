using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace FinanzasPersonal.Models
{
    public class EvaluatedBusinessModel
    {
        [JsonPropertyName("categoria")]
        public string Category { get; set; } = string.Empty;
        [JsonPropertyName("tipo")]
        public string Type { get; set; } = string.Empty;
        [JsonPropertyName("flujo")]
        public string Flow { get; set; } = string.Empty;
        [JsonPropertyName("descripcion")]
        public string Description { get; set; } = string.Empty;
    }

    public class BusinessContext
    {
        [JsonPropertyName("tipos_negocio")]
        public List<EvaluatedBusinessModel> BusinessTypes { get; set; } = new();
        public string Content { get; set; } = string.Empty;
    }
}