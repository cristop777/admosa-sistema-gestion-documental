using System.Net;
using Admosa.Api.Services;
using Microsoft.AspNetCore.Http;

namespace Admosa.IntegrationTests;

public class ClientIpAddressResolverTests
{
    [Fact]
    public void GetAuditClientIp_WithValidForwardedFor_ShouldReturnClientIp()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress =
            IPAddress.Parse("10.0.0.1");

        context.Request.Headers["X-Forwarded-For"] =
            "181.114.20.50";

        var result = ClientIpAddressResolver.GetAuditClientIp(context);

        Assert.Equal("181.114.20.50", result);
    }

    [Fact]
    public void GetAuditClientIp_WithMultipleForwardedIps_ShouldReturnFirstIp()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers["X-Forwarded-For"] =
            "181.114.20.50, 10.0.0.2, 10.0.0.3";

        var result = ClientIpAddressResolver.GetAuditClientIp(context);

        Assert.Equal("181.114.20.50", result);
    }

    [Fact]
    public void GetAuditClientIp_WithInvalidForwardedFor_ShouldReturnRemoteIp()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress =
            IPAddress.Parse("10.0.0.1");

        context.Request.Headers["X-Forwarded-For"] =
            "direccion-invalida";

        var result = ClientIpAddressResolver.GetAuditClientIp(context);

        Assert.Equal("10.0.0.1", result);
    }

    [Fact]
    public void GetAuditClientIp_WithoutForwardedFor_ShouldReturnRemoteIp()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress =
            IPAddress.Parse("10.0.0.1");

        var result = ClientIpAddressResolver.GetAuditClientIp(context);

        Assert.Equal("10.0.0.1", result);
    }

    [Fact]
    public void GetAuditClientIp_WithoutAnyIp_ShouldReturnNull()
    {
        var context = new DefaultHttpContext();

        var result = ClientIpAddressResolver.GetAuditClientIp(context);

        Assert.Null(result);
    }

    [Fact]
    public void GetRemoteIp_ShouldIgnoreForwardedForHeader()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress =
            IPAddress.Parse("10.0.0.1");

        context.Request.Headers["X-Forwarded-For"] =
            "181.114.20.50";

        var result = ClientIpAddressResolver.GetRemoteIp(context);

        Assert.Equal("10.0.0.1", result);
    }
}
