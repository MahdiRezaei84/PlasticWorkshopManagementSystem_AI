using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using MudBlazor;
using MudBlazor.Services;
using Workshop.Infrastructure.Configuration;
using Workshop.Infrastructure.Identity;
using Workshop.Web.Components;
using Workshop.Web.Components.Pages.Account;
using Workshop.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("WorkshopSystem");
WorkshopBootstrapper.Configure(builder.Services, connectionString);

builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
    config.SnackbarConfiguration.PreventDuplicates = false;
    config.SnackbarConfiguration.NewestOnTop = true;
});
builder.Services.AddTransient<UiNotifier>();

// Which roles each Policy allows (PRD §2). In v1 both roles may do everything.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.CanViewReports, policy => policy.RequireRole(Roles.Manager, Roles.Accountant));
    options.AddPolicy(Policies.CanManageSettings, policy => policy.RequireRole(Roles.Manager, Roles.Accountant));
});

// Not logged in: go to the login page and come back to the requested page afterwards.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = AccountRoutes.Login;
    options.AccessDeniedPath = AccountRoutes.Login;
    options.ReturnUrlParameter = AccountRoutes.ReturnUrlParameter;
});
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Create the Manager and Accountant accounts if they do not exist yet (passwords from User Secrets or environment variables).
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
    var manager = builder.Configuration.GetSection("SeedUsers:Manager").Get<SeedUser>();
    var accountant = builder.Configuration.GetSection("SeedUsers:Accountant").Get<SeedUser>();
    seeder.Seed(manager, accountant);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Logout: a form post with the antiforgery token (LogoutButton), so another site cannot log the user out.
// Checking the token and signing out are async-only framework calls (allowed exception); there is no other logic.
app.MapPost(AccountRoutes.Logout, async (HttpContext context, IAntiforgery antiforgery, SignInManager<ApplicationUser> signInManager) =>
{
    if (!await antiforgery.IsRequestValidAsync(context))
        return Results.BadRequest();

    await signInManager.SignOutAsync();
    return Results.LocalRedirect(AccountRoutes.Login);
});

app.Run();
