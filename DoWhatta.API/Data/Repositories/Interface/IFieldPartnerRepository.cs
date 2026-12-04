    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Core.DependencyInjection;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Repositories.Interface;

    public interface IFieldPartnerRepository : IBaseRepository<FieldPartner>, IscopedService
    {
        // Add custom methods here if needed
    }