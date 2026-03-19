using ITEQ.Server.Service;

builder.Services.AddHostedService<Worker>();

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<EtimsWorker>();

var host = builder.Build();
host.Run();
