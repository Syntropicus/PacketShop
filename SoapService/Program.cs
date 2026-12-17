using CoreWCF;
using CoreWCF.Configuration;
using SoapService;
using SoapService.Data;

var builder = WebApplication.CreateBuilder(args);

string connectionString =
    Environment.GetEnvironmentVariable("PACKETSHOP_SQL_CONN")
    ?? throw new InvalidOperationException("Missing environment variable PACKETSHOP_SQL_CONN");

builder.Services.AddSingleton(new UserRepository(connectionString));
builder.Services.AddSingleton<FruitRepository>(_ => new FruitRepository(connectionString));
builder.Services.AddSingleton<TransactionRepository>(sp =>
    new TransactionRepository(connectionString, sp.GetRequiredService<FruitRepository>()));

builder.Services.AddTransient<QueryService>();
builder.Services.AddServiceModelServices();

var app = builder.Build();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<QueryService>();
    serviceBuilder.AddServiceEndpoint<QueryService, IQueryService>(
        new BasicHttpBinding(),
        "/QueryService.svc");
});

app.Run();