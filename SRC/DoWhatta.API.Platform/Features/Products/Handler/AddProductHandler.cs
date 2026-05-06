using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Products.Handler
{
    public class AddProductHandler(IMapper mapper, IProductRepository productRepository)
        : BaseAddHandler<AddProductCommand, AddProductRequest, Product,IProductRepository, ProductResponse>(mapper,productRepository);
    
    public class UpdateProductHandler(IMapper mapper, IProductRepository productRepository)
        : BaseUpdateHandler<UpdateProductCommand, AddProductRequest, Product, IProductRepository, ProductResponse>(mapper, productRepository);
}
