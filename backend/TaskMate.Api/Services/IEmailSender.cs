namespace TaskMate.Api.Services;

public interface IEmailSender
{
    Task SendVerificationEmailAsync(string recipientEmail, string recipientName, string verificationCode, CancellationToken cancellationToken);
}
