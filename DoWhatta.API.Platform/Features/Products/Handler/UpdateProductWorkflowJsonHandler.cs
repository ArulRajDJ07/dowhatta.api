using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Products.Handler
{
    public class UpdateProductWorkflowJsonHandler(IMapper mapper, IProductRepository productRepository)
        : BaseUpdateHandler<UpdateProductWorkflowJsonCommand, UpdateWorkflowJsonRequest, Product, IProductRepository, ProductResponse>(mapper, productRepository);
}
