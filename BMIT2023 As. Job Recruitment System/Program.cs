using BMIT2023_As._Job_Recruitment_System;
using BMIT2023_As._Job_Recruitment_System.Models;
using BMIT2023_As._Job_Recruitment_System.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddSqlServer<DB>($@"
    Data Source=(LocalDB)\MSSQLLocalDB;
    Database=JobPlsDB;
    AttachDbFilename={builder.Environment.ContentRootPath}\DB.mdf;
    Integrated Security=True;
    TrustServerCertificate=True;
");

builder.Services.AddScoped<Helper>();

builder.Services.AddAuthentication().AddCookie(options =>
{
    // Temporary local testing until Module 1 provides Account/Login.
    if (builder.Environment.IsDevelopment())
        options.LoginPath = "/TestLogin";

    options.AccessDeniedPath = "/Home/AccessDenied";
    options.Events.OnValidatePrincipal = Extensions.ValidateUser;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddHostedService<SubscriptionReminderService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultControllerRoute();
app.Run();