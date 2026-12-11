namespace Playground.Infrastructure.Email;

internal sealed record EmailSettings
{
    public string FromAddress { get; init; }

    public string FromName { get; init; }

    public string SmtpHost { get; init; }

    public int SmtpPort { get; init; } = 25;

    public bool EnableSsl { get; init; }

    public string UserName { get; init; }

    public string Password { get; init; }
}
