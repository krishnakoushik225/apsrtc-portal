namespace APSRTC.Api.Middleware;

/// <summary>
/// Adds important security headers to all responses
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Prevent clickjacking attacks
        context.Response.Headers.Add("X-Frame-Options", "DENY");

        // Prevent MIME type sniffing
        context.Response.Headers.Add("X-Content-Type-Options", "nosniff");

        // Enable XSS protection
        context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");

        // Strict-Transport-Security (HSTS) - uncomment for HTTPS
        // context.Response.Headers.Add("Strict-Transport-Security", "max-age=31536000; includeSubDomains");

        // Content Security Policy
        context.Response.Headers.Add("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline';");

        // Referrer Policy
        context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions Policy
        context.Response.Headers.Add("Permissions-Policy", "geolocation=(), microphone=(), camera=()");

        await _next(context);
    }
}
