    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;

    namespace DoWhatta.API.Data.Repositories;

    public class WebhooksRepository(DoWhattaDBContext context)
        : BaseRepository<Webhooks>(context), IWebhooksRepository
    {
    }