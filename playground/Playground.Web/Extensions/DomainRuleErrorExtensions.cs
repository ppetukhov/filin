using Filin;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Playground.Web.Extensions;

static class DomainRuleErrorExtensions
{
    internal static ProblemHttpResult Problem(this DomainRuleError err, string area) =>
        TypedResults.Problem(
            type: $"urn:{area}:error:{err.Code.ToLowerInvariant()}",
            detail: err.Message,
            title: "Business rule violation",
            statusCode: StatusCodes.Status422UnprocessableEntity);
}
