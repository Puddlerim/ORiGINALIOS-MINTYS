using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using ZaidimuPortalasMVC.Data;

var builder = WebApplication.CreateBuilder(args);

var fileKey = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json")
    .Build()["Rawg:ApiKey"];

if (!string.IsNullOrWhiteSpace(fileKey) &&
    fileKey != "IRASYK_SAVO_RAWG_RAKTA")
{
    builder.Configuration["Rawg:ApiKey"] = fileKey;
}

builder.Services.AddScoped<PortalDb>();

builder.Services.AddScoped<WeeklyGameSelection>();
builder.Services.AddHostedService<WeeklyGameScheduler>();

builder.Services.AddHttpClient("rawg", c =>
{
    c.BaseAddress = new Uri("https://api.rawg.io/api/");
    c.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession();

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Profile/Login";
        o.AccessDeniedPath = "/Profile/Denied";
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

builder.Services.AddAuthorization();

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(
        new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Games/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    "default",
    "{controller=Games}/{action=Home}/{id?}");

app.Run();