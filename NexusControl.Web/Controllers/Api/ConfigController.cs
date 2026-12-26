using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusControl.Infrastructure.Data;

namespace NexusControl.Web.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous] // Polled by Unity game clients; read-only and returns enabled flags only.
    public class ConfigController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ConfigController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/config
        // Used by Unity Client to poll for active features
        [HttpGet]
        public async Task<IActionResult> GetConfig([FromQuery] string? clientVersion = null)
        {
            var flags = await _context.FeatureFlags
                .AsNoTracking()
                .Where(f => f.IsEnabled)
                .Select(f => new
                {
                    f.Key,
                    f.RulesJson
                })
                .ToListAsync();

            // FUTURE: Implement complex rule evaluation logic here based on clientVersion

            // Return each flag's rules as a real JSON object (not a JSON-encoded string),
            // so Unity clients can deserialize it directly. Flags without rules map to null.
            var features = flags.ToDictionary(
                f => f.Key,
                f => string.IsNullOrWhiteSpace(f.RulesJson)
                    ? (JsonElement?)null
                    : JsonDocument.Parse(f.RulesJson).RootElement.Clone());

            return Ok(new
            {
                generatedAt = DateTime.UtcNow,
                features
            });
        }
    }
}
