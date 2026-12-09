using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedLibrary.logs;
using System.Net;
using System.Text.Json;

namespace SharedLibrary.Middleware
{
    public class GlobalException(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            // Declare Variable
            string message = "Sorry, Internal Server Error occurred";
            int statusCode = (int)HttpStatusCode.InternalServerError;
            string title = "Error";
            bool shouldModifyResponse = false;

            try
            {
                await next(context);

                switch (context.Response.StatusCode)
                {
                    case StatusCodes.Status429TooManyRequests:
                        statusCode = (int)StatusCodes.Status429TooManyRequests;
                        message = "Too Many Requests";
                        title = "Warning";
                        shouldModifyResponse = true;
                        break;
                    case StatusCodes.Status401Unauthorized:
                        statusCode = (int)StatusCodes.Status401Unauthorized;
                        message = "You are not authorized to access";
                        title = "Alert";
                        shouldModifyResponse = true;
                        break;
                    case StatusCodes.Status403Forbidden:
                        statusCode = (int)StatusCodes.Status403Forbidden;
                        message = "You are not allowed to access";
                        title = "Out Of Access";
                        shouldModifyResponse = true;
                        break;
                }
            }
            catch (Exception ex)
            {
                // in Production we should log the exception to the database, file or any other logging service
                // Log orginal execption / File, Dubugger, Console
                LogExcepion.LogExceptions(ex);
                shouldModifyResponse = true;

                // Check if the exception is timeout exception
                if (ex is TaskCanceledException || ex is TimeoutException)
                {
                    statusCode = (int)StatusCodes.Status408RequestTimeout;
                    message = "Request Timeout";
                    title = "Timeout";
                }
            }

            if (shouldModifyResponse && !context.Response.HasStarted)
            {
                await ModifyHeader(context, statusCode, message, title);
            }
        }

        private static async Task ModifyHeader(HttpContext context, int statusCode, string message, string title)
        {
            // display scary-free message to client 
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new ProblemDetails()
            {
                Title = title,
                Status = statusCode,
                Detail = message
            }), CancellationToken.None);
        }
    }
}
