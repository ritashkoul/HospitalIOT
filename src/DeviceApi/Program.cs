using DeviceApi.Data;
using DeviceApi.Pki;
using DeviceApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DeviceDb")
    ?? throw new InvalidOperationException(
        "Connection string 'DeviceDb' is missing. Run: dotnet run --project tools/DevSetup -- database");

builder.Services.AddDbContext<DeviceDbContext>(options => options
    .UseNpgsql(connectionString)
    .UseSnakeCaseNamingConvention()
    // Duplicates are expected 409s, so EF must not log them as errors.
    .ConfigureWarnings(warnings => warnings.Log(
        (CoreEventId.SaveChangesFailed, LogLevel.Debug),
        (RelationalEventId.CommandError, LogLevel.Debug))));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IDeviceRegistrationService, DeviceRegistrationService>();
builder.Services.AddScoped<IDeviceQueryService, DeviceQueryService>();
builder.Services.AddScoped<IDeviceProvisioningService, DeviceProvisioningService>();

builder.Services.AddOptions<ManufacturerCaOptions>()
    .BindConfiguration(ManufacturerCaOptions.SectionName)
    .PostConfigure<IHostEnvironment>((options, environment) =>
        options.CertificatePath = Path.GetFullPath(options.CertificatePath, environment.ContentRootPath));

builder.Services.AddOptions<HospitalCaOptions>()
    .BindConfiguration(HospitalCaOptions.SectionName)
    .PostConfigure<IHostEnvironment>((options, environment) =>
    {
        options.CertificatePath = Path.GetFullPath(options.CertificatePath, environment.ContentRootPath);
        options.KeyPath = Path.GetFullPath(options.KeyPath, environment.ContentRootPath);
    });

builder.Services.AddSingleton<IManufacturerCertificateValidator, ManufacturerCertificateValidator>();
builder.Services.AddSingleton<ICertificateAuthority, OpenSslCertificateAuthority>();

// The device port requires a client certificate (see Kestrel in appsettings); it is checked during the TLS handshake.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureHttpsDefaults(https =>
    https.ClientCertificateValidation = (certificate, _, _) => kestrel.ApplicationServices
        .GetRequiredService<IManufacturerCertificateValidator>()
        .Validate(certificate)
        .IsValid));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Device API v1"));
}

app.MapControllers();

app.Run();
