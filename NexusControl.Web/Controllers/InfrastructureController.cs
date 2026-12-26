using Microsoft.AspNetCore.Mvc;

namespace NexusControl.Web.Controllers
{
    public class InfrastructureController : Controller
    {
        private readonly IConfiguration _configuration;

        public InfrastructureController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            // Mock data for initial visualization
            var model = new ServerStatusViewModel
            {
                Region = "EU-West (Amsterdam)",
                Status = "Online",
                Ping = 24,
                ActiveInstances = 12,
                WebSocketUrl = "https://nexus-hub.azurewebsites.net/dashboardHub",
                ApiKey = _configuration["Unity:ApiKey"]
            };
            return View(model);
        }
    }

    public class ServerStatusViewModel
    {
        public required string Region { get; set; }
        public required string Status { get; set; }
        public int Ping { get; set; }
        public int ActiveInstances { get; set; }
        public required string WebSocketUrl { get; set; }
        public string? ApiKey { get; set; }
    }
}
