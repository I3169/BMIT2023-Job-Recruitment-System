using System.Net;
using System.Net.Mail;

namespace BMIT2023_As._Job_Recruitment_System;

public class Helper(IConfiguration cf)
{
    // Shared resume checks from ApplicationController.
    public string ValidateResume(IFormFile? resume)
    {
        var extension = Path.GetExtension(resume?.FileName ?? "").ToLowerInvariant();
        if (resume == null || resume.Length == 0 || resume.Length > 10 * 1024 * 1024 ||
            extension is not (".pdf" or ".doc" or ".docx"))
            return "Upload a PDF or Word document up to 10 MB.";

        try
        {
            using var input = resume.OpenReadStream();
            var header = new byte[8];
            int count = input.ReadAtLeast(header.AsSpan(), header.Length, false);
            bool matches = extension switch
            {
                ".pdf" => count >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
                ".doc" => count >= 8 && header.AsSpan().SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }),
                ".docx" => count >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
                _ => false
            };
            return matches ? "" : "The document format does not match its extension.";
        }
        catch (IOException) { return "The document could not be read."; }
        catch (UnauthorizedAccessException) { return "The document could not be read."; }
    }

    public string? ProfileResumePath(IWebHostEnvironment en, string? file)
    {
        if (string.IsNullOrWhiteSpace(file) || Path.GetFileName(file) != file ||
            !Guid.TryParse(Path.GetFileNameWithoutExtension(file), out _) ||
            Path.GetExtension(file).ToLowerInvariant() is not (".pdf" or ".doc" or ".docx")) return null;
        var path = Path.Combine(en.ContentRootPath, "App_Data", "profile-resumes", file);
        return File.Exists(path) ? path : null;
    }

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
