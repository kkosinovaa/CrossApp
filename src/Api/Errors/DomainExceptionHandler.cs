using Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Errors;

public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext,
        Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;

        await TypedResults.Problem(
            title: "Порушення бізнес-правила",
            detail: domainException.Message,
            statusCode: StatusCodes.Status409Conflict).ExecuteAsync(httpContext);
        return true;
    }
}
