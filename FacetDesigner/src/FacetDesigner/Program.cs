using FacetDesigner.Components;
using FacetDesigner.Features.Versions;
using FacetDesigner.Storage;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    // Lets a long pasted text reach the check that explains the limit. The default of 32 KB would end the session.
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 1024 * 1024);
builder.Services.AddMudServices();

var designOptions = builder.Configuration.GetSection(DesignOptions.Section).Get<DesignOptions>() ?? new DesignOptions();
var designFolder = Path.Combine(builder.Environment.ContentRootPath, designOptions.Folder);
// Scoped: every user works on their own copy.
builder.Services.AddScoped(_ => new DesignStore(designFolder));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<VersionStore>();

var app = builder.Build();

// Read the design once now, so a damaged file stops the app instead of showing up as an error page.
DesignFiles.Load(Directory.CreateDirectory(designFolder).FullName);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
