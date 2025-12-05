using Microsoft.AspNetCore.Hosting;

[assembly: HostingStartup(typeof(VirtualEventTicketingSystem.Areas.Identity.IdentityHostingStartup))]
namespace VirtualEventTicketingSystem.Areas.Identity
{
    public class IdentityHostingStartup : IHostingStartup
    {
        public void Configure(IWebHostBuilder builder)
        {
            builder.ConfigureServices((context, services) => {
            });
        }
    }
}

