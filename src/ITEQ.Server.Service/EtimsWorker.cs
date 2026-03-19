using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ITEQ.Server.Service
{
    public class EtimsWorker : BackgroundService
    {
        private readonly IServiceProvider _provider;
        public EtimsWorker(IServiceProvider provider) => _provider = provider;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using var scope = _provider.CreateScope();
                var outbox = scope.ServiceProvider.GetRequiredService<EtimsOutboxService>();
                var pending = await outbox.GetPendingAsync();
                foreach (var o in pending)
                {
                    // Placeholder: simulate send
                    try
                    {
                        await Task.Delay(100, stoppingToken); // Simulate send
                        await outbox.MarkSentAsync(o.Id, "OK");
                    }
                    catch (Exception ex)
                    {
                        await outbox.MarkFailedAsync(o.Id, ex.Message);
                    }
                }
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}
