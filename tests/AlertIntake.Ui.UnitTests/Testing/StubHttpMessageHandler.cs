using System.Net;
using System.Text;

namespace AlertIntake.Ui.UnitTests.Testing;

/// <summary>Returns a fixed response (or throws) and records the last request.</summary>
internal sealed class StubHttpMessageHandler(HttpStatusCode statusCode, string? body = null, Exception? exception = null)
    : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    public string? LastRequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (exception is not null)
        {
            throw exception;
        }

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body ?? string.Empty, Encoding.UTF8, "application/json"),
        };
    }
}
