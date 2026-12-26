using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusControl.Core.Entities;
using NexusControl.Infrastructure.Data;
using Npgsql;

namespace NexusControl.Web.Controllers
{
    public class ConfigController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ConfigController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Config
        public async Task<IActionResult> Index()
        {
            var flags = await _context.FeatureFlags.ToListAsync();
            return View(flags);
        }

        // GET: Config/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Config/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Key,IsEnabled,RulesJson")] FeatureFlag featureFlag)
        {
            ValidateRules(featureFlag);
            if (!ModelState.IsValid) return View(featureFlag);

            _context.Add(featureFlag);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Rely on the unique index rather than a prior lookup, which could race.
                ModelState.AddModelError(nameof(FeatureFlag.Key), "A flag with this key already exists.");
                return View(featureFlag);
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Config/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();

            var featureFlag = await _context.FeatureFlags.FindAsync(id);
            if (featureFlag == null) return NotFound();
            return View(featureFlag);
        }

        // POST: Config/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,IsEnabled,RulesJson")] FeatureFlag featureFlag)
        {
            if (id != featureFlag.Id) return NotFound();

            var existing = await _context.FeatureFlags.FindAsync(id);
            if (existing == null) return NotFound();

            // Key is immutable after creation, so it always comes from the stored row, never the form.
            featureFlag.Key = existing.Key;
            ModelState.Remove(nameof(FeatureFlag.Key));

            ValidateRules(featureFlag);
            if (!ModelState.IsValid) return View(featureFlag);

            existing.IsEnabled = featureFlag.IsEnabled;
            existing.RulesJson = featureFlag.RulesJson;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NotFound(); // Deleted by someone else since it was loaded.
            }
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Config/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var featureFlag = await _context.FeatureFlags.FindAsync(id);
            if (featureFlag != null)
            {
                _context.FeatureFlags.Remove(featureFlag);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Rules are optional, but when present must be a JSON object.</summary>
        private void ValidateRules(FeatureFlag featureFlag)
        {
            if (string.IsNullOrWhiteSpace(featureFlag.RulesJson))
            {
                featureFlag.RulesJson = null;
                return;
            }

            try
            {
                using var document = JsonDocument.Parse(featureFlag.RulesJson);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    ModelState.AddModelError(nameof(FeatureFlag.RulesJson), "Rules must be a JSON object, e.g. { \"minVersion\": \"1.0.5\" }.");
            }
            catch (JsonException)
            {
                ModelState.AddModelError(nameof(FeatureFlag.RulesJson), "Rules must be valid JSON.");
            }
        }
    }
}
