using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wayfare.Business.Exceptions;

namespace Wayfare.Api.Middleware
{
    public class ExceptionHandlingMiddleware(RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment env)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                await HandleAsync(context, ex);
            }
        }


        private async Task HandleAsync(HttpContext context, Exception ex)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(ex, "Exception after the response had started.");
                return;
            }

            ProblemDetails problem;
            switch (ex)
            {
                case ValidationException ve:
                    {
                        var errors = ve.Errors
                            .GroupBy(e => e.PropertyName)
                            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                        problem = new ValidationProblemDetails(errors)
                        {
                            Status = StatusCodes.Status400BadRequest,
                            Title = "One or more validation errors occurred."
                        };
                        break;
                    }
                case BusinessRuleException:
                    problem = Create(StatusCodes.Status400BadRequest, "Business rule violated.", ex.Message);
                    break;
                case ForbiddenException:
                    problem = Create(StatusCodes.Status403Forbidden, "Forbidden.", ex.Message);
                    break;
                case NotFoundException:
                    problem = Create(StatusCodes.Status404NotFound, "Not found.", ex.Message);
                    break;
                case DbUpdateConcurrencyException:
                    problem = Create(StatusCodes.Status409Conflict, "Conflict.",
                        "This record was changed by someone else. Reload it and try again.");
                    break;
                default:
                    logger.LogError(ex, "Unhandled exception");
                    problem = Create(StatusCodes.Status500InternalServerError, "An unexpected error occurred.",
                        env.IsDevelopment() ? ex.ToString() : null);
                    break;
            }
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync<object>(problem, options: null, contentType: "application/problem+json");
        }


        private static ProblemDetails Create(int status, string title, string? detail) =>
            new() { Status = status, Title = title, Detail = detail };
    }
}
