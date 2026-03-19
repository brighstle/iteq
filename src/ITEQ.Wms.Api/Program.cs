using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace ITEQ.Wms.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    var port = System.Environment.GetEnvironmentVariable("PORT") ?? "5401";
                    webBuilder.UseUrls($"http://localhost:{port}");
                });
    }
}
