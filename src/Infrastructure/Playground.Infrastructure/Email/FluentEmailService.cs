namespace Playground.Infrastructure.Email;

using Application.Common.Metrics;
using Application.Interfaces;
using FluentEmail.Core;

internal sealed class FluentEmailService(IFluentEmailFactory emailFactory) : IEmailService
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Exception error = null;

        try
        {
            var response = await emailFactory
                .Create()
                .To(message.To)
                .Subject(message.Subject)
                .Body(message.HtmlBody, isHtml: true)
                .SendAsync(cancellationToken);

            if (!response.Successful)
                throw new InvalidOperationException($"Sending the email '{message.Subject}' failed: {string.Join("; ", response.ErrorMessages)}");
        }
        catch (Exception ex)
        {
            error = ex;
            throw;
        }
        finally
        {
            PlaygroundMetrics.EmailsSent.Add(1, PlaygroundMetrics.Outcome(error));
        }
    }
}
