using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Features.Products.Command
{
    public record DeleteProductCommand(long Id) : BaseDeleteCommand<long>(Id);

}
