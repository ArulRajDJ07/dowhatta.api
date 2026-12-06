using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoWhatta.Platform.Core.Exceptions
{
    /// <summary>
    /// Maps a few exceptions thrown by actions to problem-details responses: <see cref="KeyNotFoundException"/> to 404
    /// (missing or deleted id), <see cref="UnauthorizedAccessException"/> to 401 (failed login), RuntimeAccessDeniedException
    /// to 403 (the user's roles open nothing there) and
    /// <see cref="System.ComponentModel.DataAnnotations.ValidationException"/> to 400 (invalid input). Other exceptions are left alone.
    /// </summary>
    public sealed class NotFoundExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            var (status, title) = context.Exception switch
            {
                KeyNotFoundException => (StatusCodes.Status404NotFound, "Not Found"),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                DoWhatta.Platform.Core.Runtime.Exceptions.RuntimeAccessDeniedException => (StatusCodes.Status403Forbidden, "Forbidden"),
                System.ComponentModel.DataAnnotations.ValidationException => (StatusCodes.Status400BadRequest, "Bad Request"),
                _ => (0, null)
            };
            if (status == 0) return;

            context.Result = new ObjectResult(new ProblemDetails
            {
                Title = title,
                Status = status,
                Detail = context.Exception.Message
            })
            { StatusCode = status };
            context.ExceptionHandled = true;
        }
    }
}
