using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.FeaturePages.Command;
using DoWhatta.API.Features.FieldControls.Command;
using DoWhatta.API.Features.Organizations.Command;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.API.Features.ProductFeatures.Command;
using DoWhatta.API.Features.ProductNavigations.Command;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Webhookss.Command;
using DoWhatta.API.Features.WorkflowHistorys.Command;
using DoWhatta.API.Features.Workflows.Command;
using DoWhatta.API.Features.WorkflowSteps.Command;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Common
{
    // Platform API delete endpoints. All of these entities are ISoftDeletable: a delete sets IsDeleted = 1 and keeps the row.

    public class DeleteProductHandler(IProductRepository repository)
        : BaseDeleteHandler<DeleteProductCommand, Product, IProductRepository>(repository);

    public class DeleteProductFeatureHandler(IProductFeatureRepository repository)
        : BaseDeleteHandler<DeleteProductFeatureCommand, ProductFeature, IProductFeatureRepository>(repository);

    public class DeleteFeaturePageHandler(IFeaturePageRepository repository)
        : BaseDeleteHandler<DeleteFeaturePageCommand, FeaturePage, IFeaturePageRepository>(repository);

    public class DeletePageSectionHandler(IPageSectionRepository repository)
        : BaseDeleteHandler<DeletePageSectionCommand, PageSection, IPageSectionRepository>(repository);

    public class DeletePageFieldHandler(IPageFieldRepository repository)
        : BaseDeleteHandler<DeletePageFieldCommand, PageField, IPageFieldRepository>(repository);

    public class DeleteProductNavigationHandler(IProductNavigationRepository repository)
        : BaseDeleteHandler<DeleteProductNavigationCommand, ProductNavigation, IProductNavigationRepository>(repository);

    public class DeleteOrganizationHandler(IOrganizationRepository repository)
        : BaseDeleteHandler<DeleteOrganizationCommand, Organization, IOrganizationRepository>(repository);

    public class DeleteFieldControlHandler(IFieldControlRepository repository)
        : BaseDeleteHandler<DeleteFieldControlCommand, FieldControl, IFieldControlRepository>(repository);

    public class DeleteWebhooksHandler(IWebhooksRepository repository)
        : BaseDeleteHandler<DeleteWebhooksCommand, Webhooks, IWebhooksRepository>(repository);

    public class DeleteWorkflowHandler(IWorkflowRepository repository)
        : BaseDeleteHandler<DeleteWorkflowCommand, Workflow, IWorkflowRepository>(repository);

    public class DeleteWorkflowStepHandler(IWorkflowStepRepository repository)
        : BaseDeleteHandler<DeleteWorkflowStepCommand, WorkflowStep, IWorkflowStepRepository>(repository);

    public class DeleteWorkflowHistoryHandler(IWorkflowHistoryRepository repository)
        : BaseDeleteHandler<DeleteWorkflowHistoryCommand, WorkflowHistory, IWorkflowHistoryRepository>(repository);
}
