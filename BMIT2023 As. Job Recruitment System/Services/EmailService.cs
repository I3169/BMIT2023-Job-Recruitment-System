using System.Net.Mail;

namespace BMIT2023_As._Job_Recruitment_System.Services
{
    public class EmailService
    {
        // private readonly IConfiguration config;
        //
        // public EmailService(IConfiguration config)
        // {
        //     this.config = config;
        // }
        // Reuse Helper instead of separate SMTP configuration.
        private readonly Helper helper;

        public EmailService(Helper helper)
        {
            this.helper = helper;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            // string user = config["Smtp:User"] ?? "";
            // string pass = config["Smtp:Pass"] ?? "";
            // string name = config["Smtp:Name"] ?? "";
            // string host = config["Smtp:Host"] ?? "";
            // int port = config.GetValue<int>("Smtp:Port");
            //
            // var mail = new MailMessage
            // {
            //     From = new MailAddress(user, name),
            //     Subject = subject,
            //     Body = body,
            //     IsBodyHtml = true
            // };
            // mail.To.Add(to);
            //
            // using var smtp = new SmtpClient
            // {
            //     Host = host,
            //     Port = port,
            //     EnableSsl = true,
            //     Credentials = new NetworkCredential(user, pass)
            // };
            //
            // await smtp.SendMailAsync(mail);
            // Redundant SMTP code; refer to Helper.SendEmailAsync.
            using var mail = new MailMessage
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mail.To.Add(to);

            await helper.SendEmailAsync(mail);
        }
    }
}