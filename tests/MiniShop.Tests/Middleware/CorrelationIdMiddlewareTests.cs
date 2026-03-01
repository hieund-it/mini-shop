using Microsoft.AspNetCore.Http;
using MiniShop.Infrastructure.Middleware;
using Xunit;

namespace MiniShop.Tests.Middleware;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_NoCorrelationIdInRequest_GeneratesNewId()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var header = context.Response.Headers["X-Correlation-Id"].ToString();
        Assert.False(string.IsNullOrEmpty(header));
    }

    [Fact]
    public async Task InvokeAsync_WithExistingCorrelationId_UsesExistingId()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-Id"] = "test-correlation-123";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal("test-correlation-123", context.Response.Headers["X-Correlation-Id"].ToString());
    }

    [Fact]
    public async Task InvokeAsync_SetsCorrelationIdInContextItems()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-Id"] = "my-trace-id";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal("my-trace-id", context.Items["CorrelationId"]?.ToString());
    }

    [Fact]
    public async Task InvokeAsync_GeneratedIdSetInBothResponseAndContextItems()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var responseHeader = context.Response.Headers["X-Correlation-Id"].ToString();
        var contextItem = context.Items["CorrelationId"]?.ToString();
        Assert.Equal(responseHeader, contextItem);
    }

    [Fact]
    public async Task InvokeAsync_UnsafeCorrelationId_GeneratesNewId()
    {
        var context = new DefaultHttpContext();
        var unsafeValue = "bad\r\nX-Inject: evil";
        context.Request.Headers["X-Correlation-Id"] = unsafeValue;
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var responseHeader = context.Response.Headers["X-Correlation-Id"].ToString();
        Assert.NotEqual(unsafeValue, responseHeader);
        Assert.False(string.IsNullOrEmpty(responseHeader));
        // Verify it's a valid GUID (format: 32 hex chars, no hyphens when using "N" format)
        Assert.True(Guid.TryParse(responseHeader, out _));
    }

    [Fact]
    public async Task InvokeAsync_ValidGuidFormatId_UsesExistingId()
    {
        var context = new DefaultHttpContext();
        var validId = "abc123-def456";
        context.Request.Headers["X-Correlation-Id"] = validId;
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(validId, context.Response.Headers["X-Correlation-Id"].ToString());
    }
}
