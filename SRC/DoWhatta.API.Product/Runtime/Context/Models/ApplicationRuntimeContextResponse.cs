using System.Text.Json;

namespace DoWhatta.API.Product.Runtime.Context.Models
{
    public class ApplicationRuntimeContextResponse
    {
        public int ProductId { get; set; }
        public int Version { get; set; }
        public JsonElement Payload { get; set; }
    }
}
