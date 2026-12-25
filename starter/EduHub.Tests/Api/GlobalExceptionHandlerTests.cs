using System.Text.Json;
using EduHub.API.Middleware;
using EduHub.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduHub.Tests.Api;

public class GlobalExceptionHandlerTests
{
    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EduHub.API";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static async Task<(int StatusCode, string? ContentType, JsonDocument Body)> InvokeAsync(
        Exception ex, string envName = "Production")
    {
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeHostEnvironment(envName));
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/events/123";
        ctx.TraceIdentifier = "trace-test-1";
        ctx.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(ctx, ex, CancellationToken.None);
        Assert.True(handled);

        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await JsonDocument.ParseAsync(ctx.Response.Body);
        return (ctx.Response.StatusCode, ctx.Response.ContentType, json);
    }

    [Fact]
    public async Task NotFoundException_Returns404ProblemDetails()
    {
        var (status, contentType, json) = await InvokeAsync(new NotFoundException("Sự kiện không tồn tại."));
        Assert.Equal(404, status);
        Assert.StartsWith("application/problem+json", contentType);
        Assert.Equal("Sự kiện không tồn tại.", json.RootElement.GetProperty("detail").GetString());
        Assert.Equal("trace-test-1", json.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task ConflictException_Returns409ProblemDetails()
    {
        var (status, _, json) = await InvokeAsync(new ConflictException("Trùng đăng ký."));
        Assert.Equal(409, status);
        Assert.Equal("Trùng đăng ký.", json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task BusinessRuleException_Returns400ProblemDetails()
    {
        var (status, _, json) = await InvokeAsync(new BusinessRuleException("Sự kiện đã đạt giới hạn."));
        Assert.Equal(400, status);
        Assert.Equal("Sự kiện đã đạt giới hạn.", json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnexpectedException_InProduction_Returns500AndHidesDetails()
    {
        var (status, _, json) = await InvokeAsync(new InvalidOperationException("secret db password"), "Production");
        Assert.Equal(500, status);
        Assert.Equal("Đã xảy ra lỗi. Vui lòng thử lại sau.", json.RootElement.GetProperty("detail").GetString());
    }
}
