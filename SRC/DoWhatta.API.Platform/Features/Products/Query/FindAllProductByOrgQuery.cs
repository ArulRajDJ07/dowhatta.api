using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.Products.Query
{
    
    public record FindAllProductByOrgQuery(int OrganizationID) : IRequest<List<ProductResponse>>;

    public record FindProductByIDQuery(int OrganizationID, int? ProductID) : IRequest<ProductResponse>;


}
