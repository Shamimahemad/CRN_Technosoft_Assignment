using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Domain.Exceptions;

namespace API.Filters;

public class ApiExceptionFilterAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        var exception = context.Exception;
        var statusCode = HttpStatusCode.InternalServerError;
        var title = "An error occurred while processing your request.";

        if (exception is NotFoundException)
        {
            statusCode = HttpStatusCode.NotFound;
            title = "The specified resource was not found.";
        }
        else if (exception is ValidationException)
        {
            statusCode = HttpStatusCode.BadRequest;
            title = "A validation error occurred.";
        }
        else if (exception is UnauthorizedException)
        {
            statusCode = HttpStatusCode.Unauthorized;
            title = "Unauthorized access.";
        }
        else
        {
            return;
        }

        var problemDetails = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = context.HttpContext.Request.Path
        };

        context.Result = new ObjectResult(problemDetails)
        {
            StatusCode = (int)statusCode
        };

        context.ExceptionHandled = true;
    }
}
