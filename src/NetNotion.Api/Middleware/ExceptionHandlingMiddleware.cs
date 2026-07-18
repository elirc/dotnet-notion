using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Common;
using NetNotion.Domain.Common;

namespace NetNotion.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Request failed");
            var problem = ToProblemDetails(context, exception);
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }

    private static ProblemDetails ToProblemDetails(HttpContext context, Exception exception)
    {
        var status = exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            NotFoundException => StatusCodes.Status404NotFound,
            ForbiddenException => StatusCodes.Status403Forbidden,
            DomainException => StatusCodes.Status422UnprocessableEntity,
            InvalidOperationException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = exception switch
            {
                ValidationException => "Validation failed",
                NotFoundException => "Resource not found",
                ForbiddenException => "Forbidden",
                DomainException => "Domain rule violated",
                InvalidOperationException => "Conflict",
                _ => "Unexpected error"
            },
            Detail = exception.Message,
            Instance = context.Request.Path
        };

        if (exception is ValidationException validationException)
        {
            problem.Extensions["errors"] = validationException.Errors
                .GroupBy(x => x.PropertyName)
                .ToDictionary(x => x.Key, x => x.Select(y => y.ErrorMessage).ToArray());
        }

        problem.Extensions["correlationId"] = context.Response.Headers["X-Correlation-Id"].ToString();
        return problem;
    }
}
