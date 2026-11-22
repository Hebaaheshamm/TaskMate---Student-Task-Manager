using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace TaskMate.Api.Services;

public sealed class EmailDeliveryException(string message, Exception? innerException = null) : Exception(message, innerException);

public sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendVerificationEmailAsync(string recipientEmail, string recipientName, string verificationCode, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.FromAddress))
        {
            throw new EmailDeliveryException("Email delivery has not been configured.");
        }

        var subject = "TaskMate verification code";
        var body = $"<p>Hi {WebUtility.HtmlEncode(recipientName)},</p><p>Use this code to create your TaskMate account:</p><p style=\"font-size: 28px; font-weight: bold; letter-spacing: 6px;\">{verificationCode}</p><p>This code expires in 30 minutes. If you did not request this account, you can ignore this email.</p>";

        try
        {
            using var message = new MailMessage(new MailAddress(settings.FromAddress, settings.FromName), new MailAddress(recipientEmail))
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                EnableSsl = settings.EnableSsl,
                UseDefaultCredentials = false,
                Credentials = string.IsNullOrWhiteSpace(settings.Username) ? CredentialCache.DefaultNetworkCredentials : new NetworkCredential(settings.Username, settings.Password)
            };
            await client.SendMailAsync(message).WaitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is SmtpException or InvalidOperationException or FormatException)
        {
            throw new EmailDeliveryException("The verification email could not be sent.", exception);
        }
    }
}
