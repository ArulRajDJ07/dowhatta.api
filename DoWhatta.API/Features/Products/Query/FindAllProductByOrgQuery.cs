using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.Products.Query
{
    
    public record FindAllProductByOrgQuery(int OrganizationID) : IRequest<List<ProductResponse>>;
   

}
