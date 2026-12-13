global using BMIT2023_As._Job_Recruitment_System.Models;

using BMIT2023_As._Job_Recruitment_System;
using BMIT2023_As._Job_Recruitment_System.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Validate anti-forgery tokens on unsafe MVC requests.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddSqlServer<DB>($@"
    Data Source=(LocalDB)\MSSQLLocalDB;
    AttachDbFilename={builder.Environment.ContentRootPath}\DB.mdf;
    Integrated Security=True;
    TrustServerCertificate=True;
");

builder.Services.AddScoped<Helper>();
builder.Services.AddScoped<EmailService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnValidatePrincipal = Extensions.ValidateUser;
});
builder.Services.AddAuthorization();

// Module 1 authentication, email and session-based CAPTCHA.
// builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
// Use the shared Smtp settings in Helper.
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ICaptchaService, TextCaptchaService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add payment verification and optional email reminders.
builder.Services.AddScoped<PaymentService>();
if (builder.Configuration.GetValue("Payments:AutoVerify", true))
    builder.Services.AddHostedService<PaymentVerificationService>();
if (builder.Configuration.GetValue<bool>("Payments:SendReminders"))
    builder.Services.AddHostedService<SubscriptionReminderService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultControllerRoute();

app.Run();
