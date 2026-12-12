using System.Security;
using System.Security.Cryptography;
using System.Text;

namespace BMIT2023_As._Job_Recruitment_System.Services;

public interface ICaptchaService
{
    string CreateImage();
    bool Validate(string? input);
}

/// <summary>Self-made CAPTCHA: a short word followed by 2 digits and 1 symbol.</summary>
public class TextCaptchaService : ICaptchaService
{
    private const string CodeKey = "Captcha.Code";
    private const string ExpiryKey = "Captcha.Expiry";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static readonly string[] Words =
        { "APPLE", "RIVER", "TIGER", "CLOUD", "HOUSE", "GREEN", "CHAIR", "PLANT", "BREAD", "TRAIN" };

    // 0 and 1 are left out because they look like the letters O and I
    private const string Digits = "23456789";
    private const string Symbols = "#@$%*?";

    private readonly IHttpContextAccessor _accessor;
    public TextCaptchaService(IHttpContextAccessor accessor) => _accessor = accessor;

    private ISession Session => _accessor.HttpContext!.Session;

    public string CreateImage()
    {
        var code = Words[RandomNumberGenerator.GetInt32(Words.Length)]
                   + Pick(Digits) + Pick(Digits) + Pick(Symbols);

        Session.SetString(CodeKey, code);
        Session.SetString(ExpiryKey, DateTime.UtcNow.Add(Lifetime).Ticks.ToString());

        return Draw(code);
    }

    public bool Validate(string? input)
    {
        var code = Session.GetString(CodeKey);
        var expiry = Session.GetString(ExpiryKey);

        // remove it first, so each code can only be tried once
        Session.Remove(CodeKey);
        Session.Remove(ExpiryKey);

        if (code == null || string.IsNullOrWhiteSpace(input)) return false;
        if (!long.TryParse(expiry, out var ticks) || DateTime.UtcNow.Ticks > ticks) return false;

        return string.Equals(code, input.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static char Pick(string source) => source[RandomNumberGenerator.GetInt32(source.Length)];

    private static string Draw(string code)
    {
        const int width = 260, height = 70;
        var svg = new StringBuilder();
        svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\">");
        svg.Append("<rect width=\"100%\" height=\"100%\" fill=\"#f1f3f5\"/>");

        // random lines behind the text
        for (var i = 0; i < 6; i++)
        {
            svg.Append($"<line x1=\"{Next(0, width)}\" y1=\"{Next(0, height)}\" " +
                       $"x2=\"{Next(0, width)}\" y2=\"{Next(0, height)}\" stroke=\"#adb5bd\" stroke-width=\"1.5\"/>");
        }

        // each character gets its own height and tilt
        var x = 18;
        foreach (var c in code)
        {
            var y = Next(40, 52);
            svg.Append($"<text x=\"{x}\" y=\"{y}\" transform=\"rotate({Next(-18, 19)} {x} {y})\" " +
                       "font-family=\"Consolas, monospace\" font-size=\"32\" font-weight=\"bold\" fill=\"#212529\">" +
                       $"{SecurityElement.Escape(c.ToString())}</text>");
            x += 29;
        }

        svg.Append("</svg>");
        return svg.ToString();
    }

    private static int Next(int min, int max) => RandomNumberGenerator.GetInt32(min, max);
}