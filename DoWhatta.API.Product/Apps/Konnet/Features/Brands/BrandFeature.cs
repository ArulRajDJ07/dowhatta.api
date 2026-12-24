using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Brands.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Brands
{
    /// <summary>
    /// A brand that is Pending or Rejected cannot post promotions or book. A brand with no status, or any other
    /// (e.g. "Active" on brands added before approval existed), is not blocked, so existing brands keep working.
    /// </summary>
    public static class BrandApproval
    {
        public static bool Blocked(Brand brand) =>
            string.Equals(brand.Status, ApprovalStatuses.Pending, StringComparison.OrdinalIgnoreCase)
            || string.Equals(brand.Status, ApprovalStatuses.Rejected, StringComparison.OrdinalIgnoreCase);

        public static string Message(Brand brand) =>
            string.Equals(brand.Status, ApprovalStatuses.Rejected, StringComparison.OrdinalIgnoreCase)
                ? "Your brand was not approved, so you cannot post promotions or book."
                : "Your brand is waiting for approval, so you cannot post promotions or book yet.";
    }

    public record FindAllBrandQuery : BaseFindAllQuery<BrandResponse>;

    public record AddBrandCommand(AddBrandRequest Request)
        : BaseAddCommand<AddBrandRequest, BrandResponse>(Request);

    public record UpdateBrandCommand(AddBrandRequest Request)
        : BaseUpdateCommand<AddBrandRequest, BrandResponse>(Request);

    public class FindAllBrandHandler(IMapper mapper, IBrandRepository repository)
        : FindAllHandler<FindAllBrandQuery, BrandResponse, Brand, IBrandRepository>(mapper, repository);

    public class AddBrandHandler(IMapper mapper, IBrandRepository repository)
        : BaseAddHandler<AddBrandCommand, AddBrandRequest, Brand, IBrandRepository, BrandResponse>(mapper, repository);

    public class UpdateBrandHandler(IMapper mapper, IBrandRepository repository)
        : BaseUpdateHandler<UpdateBrandCommand, AddBrandRequest, Brand, IBrandRepository, BrandResponse>(mapper, repository);

    public class BrandMapper : Profile
    {
        public BrandMapper()
        {
            // OrganizationId is never taken from the request; the DbContext sets it from the token.
            CreateMap<AddBrandRequest, Brand>().ForMember(d => d.OrganizationId, o => o.Ignore());
            CreateMap<Brand, BrandResponse>();
        }
    }
}
