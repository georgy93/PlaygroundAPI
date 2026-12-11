namespace Playground.Infrastructure.Email;

internal sealed record EmailSettings
{
    public string FromAddress { get; init; }

    public string FromName { get; init; }

    public string SmtpHost { get; init; }

    public int SmtpPort { get; init; } = 25;

    public bool EnableSsl { get; init; }

    /// <summary>Optional: leave empty for SMTP servers without authentication (e.g. Mailpit).</summary>
    public string UserName { get; init; }

    public string Password { get; init; }
}
