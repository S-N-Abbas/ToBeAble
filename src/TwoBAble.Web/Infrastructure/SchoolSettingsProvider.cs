using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TwoBAble.Core.Organization;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Infrastructure;

public sealed class SchoolSettingsProvider(SchoolDbContext db, IMemoryCache cache)
{
    private const string CacheKey = "school-settings";

    public async Task<SchoolSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out SchoolSettings? cached) && cached is not null)
            return cached;

        var settings = await db.SchoolSettings.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == SchoolSettings.SingletonId, cancellationToken)
            ?? new SchoolSettings();

        cache.Set(CacheKey, settings, TimeSpan.FromMinutes(10));
        return settings;
    }

    public void Invalidate() => cache.Remove(CacheKey);
}
