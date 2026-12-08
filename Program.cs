using System.Security.Claims;
using HelpdeskApp.Data;
using HelpdeskApp.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Opsional: password MySQL masing-masing anggota, tidak ikut ke GitHub.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<TicketRepository>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddSingleton<PhotoStorage>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Cookie.SameSite = SameSiteMode.Lax;

        // REST API membalas 401/403, bukan redirect ke halaman login.
        options.Events.OnRedirectToLogin = context => ApiAwareRedirect(context, 401);
        options.Events.OnRedirectToAccessDenied = context => ApiAwareRedirect(context, 403);

        // Akun yang dinonaktifkan atau diubah admin langsung keluar.
        options.Events.OnValidatePrincipal = async context =>
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserRepository>();
            int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id);
            var user = await users.FindAsync(id);

            if (user is null || !user.IsActive || user.SecurityStamp != context.Principal?.FindFirstValue("stamp"))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync();
            }
        };
    });

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services, app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    web => web.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}"));

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers(); // Daftarkan endpoint API dengan [Route] seperti /api/tickets.
app.MapControllerRoute(name: "default", pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();

static Task ApiAwareRedirect(RedirectContext<CookieAuthenticationOptions> context, int apiStatusCode)
{
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.StatusCode = apiStatusCode;
    else
        context.Response.Redirect(context.RedirectUri);

    return Task.CompletedTask;
}
