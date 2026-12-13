using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BMIT2023_As._Job_Recruitment_System.Controllers;

[AllowAnonymous]
public class CaptchaController : Controller
{
    private readonly ICaptchaService _captcha;
    public CaptchaController(ICaptchaService captcha) => _captcha = captcha;

    // GET /Captcha/Image
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Image() => Content(_captcha.CreateImage(), "image/svg+xml");
}