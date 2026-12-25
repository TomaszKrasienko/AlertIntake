using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.Application.SourceCode.Services;

/// <summary>Provides a temporary copy of the code of a service.</summary>
public interface ISourceCodeFetcher
{
    Task<OneOf<SourceCheckout, ErrorDto>> FetchAsync(string service, CancellationToken cancellationToken);
}
