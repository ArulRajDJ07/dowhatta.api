    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Core.DependencyInjection;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Repositories.Interface;

    public interface IWebhooksRepository : IBaseRepository<Webhooks>, IscopedService
    {
        // Add custom methods here if needed
    }