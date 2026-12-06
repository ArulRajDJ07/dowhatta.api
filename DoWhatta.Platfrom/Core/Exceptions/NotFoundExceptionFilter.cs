using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoWhatta.Platform.Core.Exceptions
{
    /// <summary>
    /// Returns 404 (problem details) when an action throws <see cref="KeyNotFoundException"/>, e.g. the update and
    /// delete handlers for a missing or deleted id. Other exceptions are left alone.
    /// </summary>
    public sealed class NotFoundExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not KeyNotFoundException ex) return;

            context.Result = new NotFoundObjectResult(new ProblemDetails
            {
                Title = "Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = ex.Message
            });
            context.ExceptionHandled = true;
        }
    }
}
