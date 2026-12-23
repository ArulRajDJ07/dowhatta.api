using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>
    /// Gives every error of the Product API one shape (application/problem+json): plain titles the app can show,
    /// a traceId that matches the X-Correlation-Id the app sends, and no exception text.
    /// </summary>
    public sealed class ProblemShapingFilter : IAlwaysRunResultFilter
    {
        public const string Forbidden = "You don't have access to do that.";

        public void OnResultExecuting(ResultExecutingContext context)
        {
            if (context.Result is not ObjectResult { Value: ProblemDetails pd } result) return;

            var status = pd.Status ?? result.StatusCode ?? 0;
            switch (status)
            {
                case 403: pd.Title = Forbidden; break;
                case 404: pd.Title = "Not found"; pd.Detail = null; break;   // exception text may name internal ids
            }
            pd.Extensions["traceId"] = TraceId(context.HttpContext);
            if (!result.ContentTypes.Contains("application/problem+json")) result.ContentTypes.Add("application/problem+json");
        }

        public void OnResultExecuted(ResultExecutedContext context) { }

        public static string TraceId(HttpContext http) =>
            http.Request.Headers["X-Correlation-Id"].FirstOrDefault() is { Length: > 0 and <= 100 } id ? id : http.TraceIdentifier;
    }

    public static class ProblemDetailsShaping
    {
        /// <summary>Unhandled exceptions become a 500 ProblemDetails with a traceId and no exception text; the exception is logged with that id.</summary>
        public static void UseProductExceptionHandler(this WebApplication app) =>
            app.UseExceptionHandler(errors => errors.Run(async http =>
            {
                var traceId = ProblemShapingFilter.TraceId(http);
                if (http.Features.Get<IExceptionHandlerFeature>()?.Error is { } ex)
                    http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ProductApi")
                        .LogError(ex, "Unhandled error on {Method} {Path} (trace {TraceId})", http.Request.Method, http.Request.Path, traceId);

                http.Response.StatusCode = StatusCodes.Status500InternalServerError;
                http.Response.ContentType = "application/problem+json";
                await http.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = 500,
                    Title = "Something went wrong.",
                    Extensions = { ["traceId"] = traceId }
                }, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
            }));
    }
}
