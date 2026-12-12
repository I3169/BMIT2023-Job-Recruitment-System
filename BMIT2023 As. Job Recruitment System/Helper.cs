using System.Net;
using System.Net.Mail;

namespace BMIT2023_As._Job_Recruitment_System;

public class Helper(IConfiguration cf)
{
    public async Task SendEmailAsync(MailMessage mail,
        CancellationToken cancellationToken = default)
    {
        string user = cf["Smtp:User"] ?? "";
        string pass = cf["Smtp:Pass"] ?? "";
        string name = cf["Smtp:Name"] ?? "JobPls";
        string host = cf["Smtp:Host"] ?? "";
        int port = cf.GetValue<int>("Smtp:Port");

        if (string.IsNullOrWhiteSpace(user) ||
            string.IsNullOrWhiteSpace(pass) ||
            string.IsNullOrWhiteSpace(host) ||
            port < 1 || port > 65535)
        {
            throw new InvalidOperationException("SMTP settings are missing. Check Smtp configuration.");
        }

        mail.From = new MailAddress(user, name);

        using var smtp = new SmtpClient
        {
            Host = host,
            Port = port,
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(user, pass),
        };

        await smtp.SendMailAsync(mail, cancellationToken);
    }
}
