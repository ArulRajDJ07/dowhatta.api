using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;

namespace DoWhatta.API.Features.Products.Query
{
      public record FindAllProductQuery : BaseFindAllQuery<ProductResponse>;
}
