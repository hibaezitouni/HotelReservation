using Hotel.Data;
using Hotel.Data.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

DbInitializer.Seed();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Login";
        o.ExpireTimeSpan = TimeSpan.FromHours(2);
        o.Cookie.HttpOnly = true;
    });
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<ReservationService>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<PdfService>();

var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
AppLogger.Info("Front-office démarré.");
app.Run();
