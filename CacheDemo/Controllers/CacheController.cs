using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace CacheDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CacheController : ControllerBase
{
    private readonly IMemoryCache _cache;
    private readonly IDistributedCache _redisCache;

    public CacheController(IMemoryCache memoryCache, IDistributedCache redisCache)
    {
        _cache = memoryCache;
        _redisCache = redisCache;
    }

    [HttpGet("set")]
    public IActionResult Set()
    {
        var data = new[] { "Russell", "Verstappen", "Albon" };
        _cache.Set("pilots", data, TimeSpan.FromSeconds(30));
        return Ok(new { message = "Сохранено на 30 сек", data });
    }

    [HttpGet("get")]
    public IActionResult Get()
    {
        if (_cache.TryGetValue("pilots", out string[] data))
        {
            return Ok(new { source = "из кэша", data });
        }
        return Ok(new { source = "не в кэше", data = Array.Empty<string>() });
    }

    [HttpGet("cached")]
    [ResponseCache(Duration = 20)]
    public IActionResult Cached()
    {
        return Ok(new { timestamp = DateTime.Now.ToString("HH:mm:ss"), message = "Кэшируется 20 сек" });
    }
    
    // Redis: сохранить
    [HttpGet("redis/set")]
    public async Task<IActionResult> RedisSet()
    {
        var data = new { Name = "Hamilton", Team = "Ferrari" };
        var json = JsonSerializer.Serialize(data);
        await _redisCache.SetStringAsync("pilot", json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        });
        return Ok(new { message = "Сохранено в Redis на 1 минуту", data });
    }

    // Redis: получить
    [HttpGet("redis/get")]
    public async Task<IActionResult> RedisGet()
    {
        var json = await _redisCache.GetStringAsync("pilot");
        if (json != null)
        {
            var data = JsonSerializer.Deserialize<object>(json);
            return Ok(new { source = "Redis", data });
        }
        return Ok(new { source = "не в Redis" });
    }

    // Redis: обновить (пункт 3)
    [HttpPost("redis/update")]
    public async Task<IActionResult> RedisUpdate([FromBody] object newData)
    {
        var json = JsonSerializer.Serialize(newData);
        await _redisCache.SetStringAsync("pilot", json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        });
        return Ok(new { message = "Данные в Redis обновлены", data = newData });
    }

    // Redis: удалить (пункт 3)
    [HttpDelete("redis/clear")]
    public async Task<IActionResult> RedisClear()
    {
        await _redisCache.RemoveAsync("pilot");
        return Ok(new { message = "Redis кэш очищен" });
    }
    [HttpGet("benchmark")]
    public async Task<IActionResult> Benchmark()
    {
        // Без кэша (симуляция)
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await Task.Delay(100); // имитация медленной операции
        sw.Stop();
        var withoutCache = sw.ElapsedMilliseconds;

        // С кэшем
        sw.Restart();
        if (!_cache.TryGetValue("benchmark", out _))
        {
            _cache.Set("benchmark", "data", TimeSpan.FromSeconds(30));
            await Task.Delay(100);
        }
        sw.Stop();
        var withCache = sw.ElapsedMilliseconds;

        return Ok(new { без_кэша_ms = withoutCache, с_кэшем_ms = withCache, ускорение = $"{withoutCache / withCache}x" });
    }
}