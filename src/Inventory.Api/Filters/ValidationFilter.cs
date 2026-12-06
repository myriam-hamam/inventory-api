using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Inventory.Api.Filters;

/// <summary>
/// Runs the FluentValidation validator (if one exists) for every action argument and answers
/// with the same ValidationProblemDetails shape MVC uses for model-binding errors.
/// </summary>
public class ValidationFilter(IServiceProvider services, ProblemDetailsFactory problemDetailsFactory)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (services.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

            foreach (var failure in result.Errors)
                context.ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
        }

        if (!context.ModelState.IsValid)
        {
            var problem = problemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest);

            // JsonResult (not ObjectResult) so a controller-level [Produces("application/json")]
            // cannot overwrite the RFC 7807 media type.
            context.Result = new JsonResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentType = "application/problem+json"
            };
            return;
        }

        await next();
    }
}
