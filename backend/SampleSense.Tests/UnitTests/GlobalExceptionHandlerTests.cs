using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SampleSense.API.Middleware;

namespace SampleSense.Tests.UnitTests;

public class GlobalExceptionHandlerTests
{
    private static (GlobalExceptionHandler Handler, DefaultHttpContext Context) Create(bool clientAborted)
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();
        if (clientAborted)
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();
            context.Features.Set<IHttpRequestLifetimeFeature>(new HttpRequestLifetimeFeature { RequestAborted = cts.Token });
        }

        var handler = new GlobalExceptionHandler(services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<GlobalExceptionHandler>.Instance);
        return (handler, context);
    }

    [Fact]
    public async Task A_request_cancelled_by_the_browser_is_not_reported_as_a_server_error()
    {
        var (handler, context) = Create(clientAborted: true);

        var handled = await handler.TryHandleAsync(context, new TaskCanceledException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(GlobalExceptionHandler.ClientClosedRequest, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task A_cancellation_the_browser_did_not_ask_for_is_still_a_500()
    {
        // e.g. a database command timeout surfacing as a cancellation while the client is still waiting
        var (handler, context) = Create(clientAborted: false);

        await handler.TryHandleAsync(context, new TaskCanceledException(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
    }
}
