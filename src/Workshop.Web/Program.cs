using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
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

// The keys that sign the login cookie live only in memory, so they are new every time the app starts.
// Old login cookies stop working after a restart and everybody must log in again.
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// The CSS and JS files keep the same address after every change (e.g. Workshop.Web.styles.css), so the browser must
// ask the server each time whether its copy is still current; an old copy would show new modals without their styles.
// An unchanged file only gets a short "not modified" answer.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache",
});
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
