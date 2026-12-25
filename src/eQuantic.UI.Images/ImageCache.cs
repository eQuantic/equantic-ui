using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace eQuantic.UI.Images;

/// <summary>
/// Filesystem-based cache for optimized images with TTL support.
/// Thread-safe: uses per-key semaphores to prevent duplicate optimization.
/// Limits concurrent optimizations to prevent resource exhaustion.
/// Periodically evicts expired entries, and keeps the copies on disk under
/// <see cref="ImageOptimizationOptions.MaxCacheSize"/>, the oldest removed first (#1289).
/// </summary>
public class ImageCache : IDisposable
{
    private readonly ImageOptimizationOptions _options;

    /// <summary>The folder the copies are kept in, or null when the machine let the app make none: each image is then
    /// optimized for the request that asks for it.</summary>
    private readonly string? _directory;

    /// <summary>1 once the log said a copy could not be kept: the folder answers the next one the same.</summary>
    private int _saidNotKept;
    private readonly ILogger<ImageCache>? _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private readonly SemaphoreSlim _concurrencyLimiter = new(10, 10);
    private readonly Timer _evictionTimer;
    private readonly object _trimGate = new();
    /// <summary>The bytes the copies take, measured at start and after each trim, and added to by each copy.</summary>
    private long _size;
    private bool _disposed;

    public ImageCache(ImageOptimizationOptions options, ILogger<ImageCache>? logger = null)
    {
        _options = options;
        _directory = options.CacheDirectory is { Length: > 0 } named ? named : OwnFolder.Of("app");
        _logger = logger;
        if (_directory is null)
            _logger?.LogWarning("Optimized images are not cached: the app can make no folder under {Temporary}. Name one it may "
                + "write to in {Setting}", Path.GetTempPath(), $"{ImageOptimizationOptions.SectionName}:{nameof(options.CacheDirectory)}");
        else
            _logger?.LogInformation("Optimized images are cached in {Directory}", _directory);

        // Run eviction every CacheTtlSeconds (minimum 60s to avoid excessive I/O)
        var evictionInterval = TimeSpan.FromSeconds(Math.Max(options.CacheTtlSeconds, 60));
        _evictionTimer = new Timer(_ => EvictExpiredEntries(), null, evictionInterval, evictionInterval);
        _size = Measure();
    }

    /// <summary>
    /// Tries to get a cached optimized image. Returns null if not found or expired.
    /// </summary>
    public async Task<byte[]?> GetAsync(string source, int width, int quality, string format)
    {
        if (_directory is null) return null;
        var path = GetCachePath(_directory, source, width, quality, format);

        if (!File.Exists(path))
            return null;

        // Check TTL
        var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(path);
        if (age.TotalSeconds > _options.CacheTtlSeconds)
        {
            try
            {
                var length = new FileInfo(path).Length;
                File.Delete(path);
                Interlocked.Add(ref _size, -length);
            }
            catch { /* ignore cleanup errors */ }
            return null;
        }

        return await File.ReadAllBytesAsync(path);
    }

    /// <summary>
    /// Stores an optimized image in the cache.
    /// </summary>
    public async Task SetAsync(string source, int width, int quality, string format, byte[] data)
    {
        if (_directory is null) return;
        var path = GetCachePath(_directory, source, width, quality, format);

        Directory.CreateDirectory(_directory);
        await File.WriteAllBytesAsync(path, data);
        if (Interlocked.Add(ref _size, data.Length) > _options.MaxCacheSize) Trim();
    }

    /// <summary>The bytes the copies on disk take.</summary>
    private long Measure()
    {
        try
        {
            if (_directory is null || !Directory.Exists(_directory)) return 0;
            long total = 0;
            foreach (var file in new DirectoryInfo(_directory).EnumerateFiles())
            {
                // One removed while the folder is walked is skipped, not a reason to count nothing.
                try
                {
                    total += file.Length;
                }
                catch (IOException)
                {
                }
            }
            return total;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>
    /// Removes the oldest copies until the cache takes nine tenths of its cap, so a run of new copies does
    /// not trim on every one.
    /// </summary>
    private void Trim()
    {
        lock (_trimGate)
        {
            // Each copy read on its own: one removed while the folder is walked (expired by a read, evicted by
            // the timer) is skipped, never a failure of the request that wrote the last copy.
            var files = new List<(FileInfo File, long Length, DateTime Written)>();
            try
            {
                if (_directory is null || !Directory.Exists(_directory)) return;
                foreach (var file in new DirectoryInfo(_directory).EnumerateFiles())
                {
                    try
                    {
                        files.Add((file, file.Length, file.LastWriteTimeUtc));
                    }
                    catch (IOException)
                    {
                    }
                }
            }
            catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
            {
                return;
            }

            var total = files.Sum(file => file.Length);
            // The tally counts an overwritten copy twice: under the cap, it is only corrected.
            if (total <= _options.MaxCacheSize)
            {
                Interlocked.Exchange(ref _size, total);
                return;
            }

            // Nine tenths of the cap, never truncated to nothing for a small one.
            var target = _options.MaxCacheSize - _options.MaxCacheSize / 10;
            var removed = 0;
            var oldestFirst = files.OrderBy(file => file.Written).ToList();
            for (var at = 0; at < oldestFirst.Count; at++)
            {
                var (file, length, _) = oldestFirst[at];
                // The newest copy, the one just written, stays when what is left fits the cap.
                if (total <= target || (at == oldestFirst.Count - 1 && total <= _options.MaxCacheSize)) break;
                try
                {
                    file.Delete();
                    total -= length;
                    removed++;
                }
                catch (IOException)
                {
                    // A copy being read is left for the next trim.
                }
            }
            Interlocked.Exchange(ref _size, total);
            if (removed > 0) _logger?.LogInformation("Image cache trim: removed {Count} entries to stay under {Max} bytes", removed, _options.MaxCacheSize);
        }
    }

    /// <summary>
    /// Gets or creates an optimized image, preventing duplicate optimization for the same key.
    /// Limits total concurrent optimizations to prevent resource exhaustion.
    /// </summary>
    public async Task<byte[]> GetOrCreateAsync(
        string source, int width, int quality, string format,
        Func<Task<byte[]>> factory)
    {
        var cached = await GetAsync(source, width, quality, format);
        if (cached != null)
            return cached;

        var key = ComputeKey(source, width, quality, format);
        var semaphore = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

        // Limit total concurrent optimizations
        await _concurrencyLimiter.WaitAsync();
        try
        {
            await semaphore.WaitAsync();
            try
            {
                // Double-check after acquiring lock
                cached = await GetAsync(source, width, quality, format);
                if (cached != null)
                    return cached;

                var data = await factory();
                try
                {
                    await SetAsync(source, width, quality, format, data);
                }
                catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
                {
                    // The visitor's picture is ready: a folder the app may not write to, or a full disk, costs the copy alone.
                    if (Interlocked.Exchange(ref _saidNotKept, 1) == 0)
                        _logger?.LogWarning(refused, "An optimized image could not be cached in {Directory}, so it is optimized again "
                            + "for each request", _directory);
                }

                return data;
            }
            finally
            {
                semaphore.Release();

                // Clean up semaphore if no one else is waiting, and dispose it
                if (_locks.TryRemove(key, out var removed) && removed.CurrentCount == 1)
                {
                    removed.Dispose();
                }
            }
        }
        finally
        {
            _concurrencyLimiter.Release();
        }
    }

    private void EvictExpiredEntries()
    {
        try
        {
            if (_directory is null || !Directory.Exists(_directory))
                return;

            var now = DateTime.UtcNow;
            var evicted = 0;

            foreach (var file in Directory.EnumerateFiles(_directory))
            {
                try
                {
                    var age = now - File.GetLastWriteTimeUtc(file);
                    if (age.TotalSeconds > _options.CacheTtlSeconds)
                    {
                        File.Delete(file);
                        evicted++;
                    }
                }
                catch
                {
                    // Ignore per-file errors (locked, permissions, etc.)
                }
            }

            if (evicted > 0)
            {
                _logger?.LogInformation("Image cache eviction: removed {Count} expired entries", evicted);
                Interlocked.Exchange(ref _size, Measure());
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Image cache eviction failed");
        }
    }

    private static string GetCachePath(string directory, string source, int width, int quality, string format)
    {
        var key = ComputeKey(source, width, quality, format);
        var ext = format switch
        {
            "image/webp" => "webp",
            "image/png" => "png",
            _ => "jpg"
        };

        return Path.Combine(directory, $"{key}.{ext}");
    }

    private static string ComputeKey(string source, int width, int quality, string format)
    {
        var input = $"{source}|{width}|{quality}|{format}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _evictionTimer.Dispose();
        _concurrencyLimiter.Dispose();
        foreach (var kvp in _locks)
        {
            kvp.Value.Dispose();
        }
        _locks.Clear();
    }
}
