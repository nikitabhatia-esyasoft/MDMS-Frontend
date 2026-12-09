using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace MDMS.Web.Services.ApiClients;

internal static class HubRelay
{
    public static async Task ForwardAsync(HttpContext context, IHttpClientFactory clients)
    {
        // A browser form cannot send this header. Cross-origin scripts require a CORS preflight.
        if (context.Request.Headers["X-MDMS-Hub"] != "1")
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var query = QueryString.Create(context.Request.Query
            .Where(entry => entry.Key is "id" or "negotiateVersion" or "_"));
        using var message = new HttpRequestMessage(new HttpMethod(context.Request.Method),
            context.Request.Path.Value!.TrimStart('/') + query);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (HttpMethods.IsPost(context.Request.Method) && context.Request.ContentLength != 0)
        {
            message.Content = new StreamContent(context.Request.Body);
            if (MediaTypeHeaderValue.TryParse(context.Request.ContentType, out var contentType))
                message.Content.Headers.ContentType = contentType;
        }

        using var client = clients.CreateClient("BackendHub");
        using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead,
            context.RequestAborted);
        context.Response.StatusCode = (int)response.StatusCode;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = response.Content.Headers.ContentType?.ToString();
        await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
    }
}
