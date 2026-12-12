using AlertIntake.Ui.Alerts.Services;
using AlertIntake.Ui.Alerts.Services.Implementations;
using AlertIntake.Ui.Components;
using AlertIntake.Ui.Testing.Services;
using AlertIntake.Ui.Testing.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<ITestAlertSender, TestAlertSender>(ConfigureApiClient);
builder.Services.AddHttpClient<IAlertClient, AlertClient>(ConfigureApiClient);

var app = builder.Build();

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

void ConfigureApiClient(HttpClient client) =>
    client.BaseAddress = new Uri(builder.Configuration["AlertIntakeApi:BaseUrl"]
        ?? throw new InvalidOperationException("AlertIntakeApi:BaseUrl is not configured."));
