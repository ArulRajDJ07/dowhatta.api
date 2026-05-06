using System.ComponentModel.DataAnnotations;
namespace DoWhatta.Platform.DTO.Features.ProductNavigations.Models
{
    public class BulkAddProductNavigationRequest
    {
        public ICollection<AddProductNavigationRequest> productNavigationList { get; set; }
    }
}