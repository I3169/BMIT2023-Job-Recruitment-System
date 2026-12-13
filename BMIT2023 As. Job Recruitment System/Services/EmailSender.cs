namespace BMIT2023_As._Job_Recruitment_System.Services;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody);
}

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailService email;
    public SmtpEmailSender(EmailService email) => this.email = email;

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        // var msg = new MimeMessage();
        // msg.From.Add(new MailboxAddress(_s.FromName, _s.FromAddress));
        // msg.To.Add(MailboxAddress.Parse(to));
        // msg.Subject = subject;
        // msg.Body = new TextPart("html") { Text = htmlBody };
        //
        // using var client = new SmtpClient();
        // // port 465 is encrypted from the start, port 587 upgrades with STARTTLS
        // var security = _s.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        // await client.ConnectAsync(_s.Host, _s.Port, security);
        // await client.AuthenticateAsync(_s.User, _s.Password);
        // await client.SendAsync(msg);
        // await client.DisconnectAsync(true);
        // Redundant SMTP code; refer to EmailService.
        await email.SendAsync(to, subject, htmlBody);
    }
}
