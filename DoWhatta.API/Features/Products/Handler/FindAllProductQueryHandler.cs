using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Features.User.Query;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;
namespace DoWhatta.API.Features.Products.Handler
{
   
    public class
    FindAllProductQueryHandler(IMapper mapper, IProductRepository repository)
    : FindAllHandler<FindAllProductQuery,ProductResponse,Product ,IProductRepository>(mapper, repository);

}
