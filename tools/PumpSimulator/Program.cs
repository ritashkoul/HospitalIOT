using PumpSimulator;

var options = SimulatorOptions.Parse(args);
if (options is null)
{
    Console.WriteLine(SimulatorOptions.Usage);
    return 1;
}

var pump = PumpFiles.For(options);
Console.WriteLine($"Pump {options.SerialNumber}, files in {pump.Folder}");

Console.WriteLine("1. Loading the manufacturer certificate (IDevID)");
using var manufacturerIdentity = pump.LoadManufacturerIdentity();
Console.WriteLine($"   {manufacturerIdentity.Subject}, issued by {manufacturerIdentity.Issuer}");

if (File.Exists(pump.OperationalKey))
{
    Console.WriteLine("2. Reusing the operational private key (a retry sends the same key)");
}
else
{
    Console.WriteLine("2. Creating the operational private key (EC P-256). It never leaves the pump.");
    await OpenSsl.RunAsync("genpkey", "-algorithm", "EC", "-pkeyopt", "ec_paramgen_curve:P-256", "-out", pump.OperationalKey);
}

Console.WriteLine($"3. Creating the CSR for {options.Subject}");
await OpenSsl.RunAsync("req", "-new", "-key", pump.OperationalKey, "-subj", options.Subject, "-out", pump.OperationalCsr);

Console.WriteLine($"4. Sending the CSR to {options.ApiAddress} over mTLS");
using var client = new ProvisioningClient(options.ApiAddress, manufacturerIdentity);

ProvisioningReply reply;
try
{
    reply = await client.RequestCertificateAsync(await File.ReadAllTextAsync(pump.OperationalCsr));
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"   Connection failed: {ex.InnerException?.Message ?? ex.Message}");
    Console.WriteLine("   (A rejected client certificate ends the TLS handshake, so there is no HTTP status.)");
    return 2;
}

if (reply.Response is null)
{
    Console.WriteLine($"   HTTP {(int)reply.StatusCode} {reply.StatusCode}: {reply.Problem?.Title}");
    Console.WriteLine($"   {reply.Problem?.Detail}");
    return 3;
}

var certificate = reply.Response.OperationalCertificate;
Console.WriteLine($"   HTTP {(int)reply.StatusCode}: {reply.Response.DeviceId} is {reply.Response.Status}");
Console.WriteLine($"   Subject {certificate.Subject}, issuer {certificate.Issuer}");
Console.WriteLine($"   Serial {certificate.SerialNumber}, valid {certificate.ValidFrom:yyyy-MM-dd} to {certificate.ValidTo:yyyy-MM-dd}");
Console.WriteLine($"   Thumbprint {certificate.Thumbprint}");

Console.WriteLine("5. Saving operational.crt and hospital-ca.crt");
await File.WriteAllTextAsync(pump.OperationalCertificate, certificate.CertificatePem);
await File.WriteAllTextAsync(pump.HospitalCaCertificate, reply.Response.HospitalCaCertificatePem);

Console.WriteLine("6. Verifying the new certificate against the hospital CA");
await OpenSsl.RunAsync("verify", "-CAfile", pump.HospitalCaCertificate, pump.OperationalCertificate);
Console.WriteLine("   OK: the pump is provisioned.");
return 0;
