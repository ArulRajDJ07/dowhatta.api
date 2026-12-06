using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Common
{
    // Product data delete endpoints. All of these entities are ISoftDeletable: a delete sets IsDeleted = 1 and keeps the row.

    public class DeleteApartmentsHandler(IApartmentsRepository repository)
        : BaseDeleteHandler<DeleteApartmentsCommand, Apartments, IApartmentsRepository>(repository);

    public class DeleteFieldPartnerHandler(IFieldPartnerRepository repository)
        : BaseDeleteHandler<DeleteFieldPartnerCommand, FieldPartner, IFieldPartnerRepository>(repository);

    public class DeleteEventHandler(IEventRepository repository)
        : BaseDeleteHandler<DeleteEventCommand, Event, IEventRepository>(repository);

    public class DeleteAmenitiesHandler(IAmenitiesRepository repository)
        : BaseDeleteHandler<DeleteAmenitiesCommand, Amenities, IAmenitiesRepository>(repository);

    public class DeleteMaintenanceHandler(IMaintenanceRepository repository)
        : BaseDeleteHandler<DeleteMaintenanceCommand, Maintenance, IMaintenanceRepository>(repository);

    public class DeleteEntityMasterHandler(IEntityMasterRepository repository)
        : BaseDeleteHandler<DeleteEntityMasterCommand, EntityMaster, IEntityMasterRepository>(repository);
}
