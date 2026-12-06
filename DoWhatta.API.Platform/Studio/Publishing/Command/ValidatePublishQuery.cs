using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using MediatR;

namespace DoWhatta.API.Studio.Publishing.Command
{
    /// <summary>Runs publish validation without storing anything.</summary>
    public record ValidatePublishQuery(int ProductId) : IRequest<PublishValidationResult>;

    public class ValidatePublishHandler(IApplicationContextSnapshotBuilder snapshotBuilder, IPublishValidator validator)
        : IRequestHandler<ValidatePublishQuery, PublishValidationResult>
    {
        public async Task<PublishValidationResult> Handle(ValidatePublishQuery request, CancellationToken cancellationToken) =>
            validator.Validate(request.ProductId, await snapshotBuilder.Build(request.ProductId, cancellationToken));
    }
}
