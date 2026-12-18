using AdminWebApp.Services;

var builder = WebApplication.CreateBuilder(args);

var deviceApiBaseUrl = builder.Configuration["DeviceApi:BaseUrl"]
    ?? throw new InvalidOperationException("Configuration value 'DeviceApi:BaseUrl' is missing.");

builder.Services.AddHttpClient<IDeviceApiClient, DeviceApiClient>(client =>
{
    client.BaseAddress = new Uri(deviceApiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddRazorPages();

var app = builder.Build();

app.UseExceptionHandler("/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRouting();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
