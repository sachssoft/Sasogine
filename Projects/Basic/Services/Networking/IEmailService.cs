using System.Threading;
using System.Threading.Tasks;

namespace Sachssoft.Engine.Services.Networking;

/// <summary>
/// Sends plain-text email through an application-configured delivery provider.
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Submits an email to the delivery provider.
    /// </summary>
    /// <param name="recipient">The destination email address.</param>
    /// <param name="subject">The subject line of the message.</param>
    /// <param name="body">The plain-text body of the message.</param>
    /// <param name="cancellationToken">Cancels the pending submission.</param>
    /// <returns>A task that completes when the provider accepts the message.</returns>
    Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken = default);
}
