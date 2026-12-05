using Filin;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Playground.Web;

static class DomainRuleErrorExtensions
{
    extension(DomainRuleError err)
    {
        public ProblemHttpResult Problem(string area) =>
            TypedResults.Problem(
                type: $"urn:{area}:error:{err.Code.ToLowerInvariant()}",
                detail: err.Message,
                title: "Business rule violation",
                statusCode: StatusCodes.Status422UnprocessableEntity);
    }
}
