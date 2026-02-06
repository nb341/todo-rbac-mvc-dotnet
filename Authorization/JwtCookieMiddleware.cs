namespace todoRefresher.Authorization;

/// <summary>
/// Middleware to extract JWT from cookie and add to Authorization header
/// This allows MVC views to work with JWT authentication
/// </summary>
public class JwtCookieMiddleware
{
    private readonly RequestDelegate _next;
    private const string JwtCookieName = "jwt_token";

    public JwtCookieMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // If no Authorization header but JWT cookie exists, use the cookie
        if (!context.Request.Headers.ContainsKey("Authorization"))
        {
            var token = context.Request.Cookies[JwtCookieName];
            if (!string.IsNullOrEmpty(token))
            {
                context.Request.Headers.Append("Authorization", $"Bearer {token}");
            }
        }

        await _next(context);
    }
}

public static class JwtCookieMiddlewareExtensions
{
    public static IApplicationBuilder UseJwtCookieMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<JwtCookieMiddleware>();
    }
}
