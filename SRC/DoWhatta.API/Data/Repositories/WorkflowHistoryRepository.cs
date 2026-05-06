    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;

    namespace DoWhatta.API.Data.Repositories;

    public class WorkflowHistoryRepository(DoWhattaDBContext context)
        : BaseRepository<WorkflowHistory>(context), IWorkflowHistoryRepository
    {
    }