using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using RedisDemo.Models;

namespace RedisDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CacheController : ControllerBase
{
    private readonly IDistributedCache _cache;

    public CacheController(IDistributedCache cache)
    {
        _cache = cache;
    }

    /// <summary>
    /// Cache-Aside (Lazy Loading) Deseni Örneği
    /// 1. Veri cache'te var mı bak?
    /// 2. Varsa cache'ten dön.
    /// 3. Yoksa DB'den (burada simüle ediyoruz) oku.
    /// 4. DB'den okunan veriyi cache'e yaz ve dön.
    /// </summary>
    [HttpGet("student/{id}")]
    public async Task<IActionResult> GetStudentWithCache(int id)
    {
        string cacheKey = $"student_cache_{id}";
        
        // 1. Cache kontrolü
        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            var studentFromCache = JsonSerializer.Deserialize<Student>(cachedData);
            return Ok(new { Source = "Redis Cache", Data = studentFromCache });
        }

        // 2. DB Simülasyonu (Veri cache'te yoksa)
        await Task.Delay(1000); // Gecikme simülasyonu
        var studentFromDb = new Student 
        { 
            Id = id, 
            Name = "John", 
            Surname = "Doe", 
            Age = 20 + id 
        };

        // 3. Veriyi Cache'e Yaz (10 dakika ömürlü)
        var options = new DistributedCacheEntryOptions()
            .SetSlidingExpiration(TimeSpan.FromMinutes(2)) // 2 dk boyunca erişilmezse silinsin
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(10)); // Toplam 10 dk sonra mutlaka silinsin

        var serializedData = JsonSerializer.Serialize(studentFromDb);
        await _cache.SetStringAsync(cacheKey, serializedData, options);

        return Ok(new { Source = "Database (Simulated)", Data = studentFromDb });
    }

    [HttpDelete("invalidate/{id}")]
    public async Task<IActionResult> InvalidateCache(int id)
    {
        string cacheKey = $"student_cache_{id}";
        await _cache.RemoveAsync(cacheKey);
        return Ok($"Cache invalidated for student {id}");
    }
}
