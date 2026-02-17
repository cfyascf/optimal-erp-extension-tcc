using SyncWorker;
using SyncWorker.Interfaces;
using SyncWorker.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ISyncJobService, SyncJobsService>();
builder.Services.AddSingleton<IWatermarkService, WatermarkService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();