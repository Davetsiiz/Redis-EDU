using Microsoft.AspNetCore.Mvc;
using RedisDemo.Models;
using RedisDemo.Services;
using StackExchange.Redis;

namespace RedisDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RedisController : ControllerBase
{
    private readonly IRedisService _redisService;

    public RedisController(IRedisService redisService)
    {
        _redisService = redisService;
    }

    [HttpPost("string")]
    public async Task<IActionResult> SetString(string key, string value, [FromQuery] int? ttl = null)
    {
        TimeSpan? expiry = ttl.HasValue ? TimeSpan.FromSeconds(ttl.Value) : null;
        await _redisService.SetStringAsync(key, value, expiry);
        return Ok($"String set: {key} = {value} (TTL: {ttl}s)");
    }

    [HttpGet("string/{key}")]
    public async Task<IActionResult> GetString(string key)
    {
        var value = await _redisService.GetStringAsync(key);
        return Ok(new { Key = key, Value = value });
    }

    [HttpPost("increment/{key}")]
    public async Task<IActionResult> Increment(string key)
    {
        var newValue = await _redisService.IncrementAsync(key);
        return Ok(new { Key = key, NewValue = newValue });
    }

    [HttpPost("hash-student")]
    public async Task<IActionResult> SetStudentHash([FromBody] Student student)
    {
        var key = $"student:{student.Id}";
        await _redisService.SetHashAsync(key, student);
        return Ok($"Student hash saved with key: {key}");
    }

    [HttpGet("hash-student/{id}")]
    public async Task<IActionResult> GetStudentHash(int id)
    {
        var key = $"student:{id}";
        var student = await _redisService.GetHashAsync<Student>(key);
        return student == null ? NotFound() : Ok(student);
    }

    [HttpPost("list-push")]
    public async Task<IActionResult> PushToList(string key, string value)
    {
        await _redisService.PushToListAsync(key, value);
        return Ok($"Value pushed to list: {key}");
    }

    [HttpGet("list-all/{key}")]
    public async Task<IActionResult> GetList(string key)
    {
        var list = await _redisService.GetListAsync(key);
        return Ok(list);
    }

    [HttpPost("set-add")]
    public async Task<IActionResult> AddToSet(string key, string value)
    {
        await _redisService.AddToSetAsync(key, value);
        return Ok($"Value added to set: {key}");
    }

    [HttpGet("set-all/{key}")]
    public async Task<IActionResult> GetSet(string key)
    {
        var set = await _redisService.GetSetAsync(key);
        return Ok(set);
    }

    [HttpPost("sorted-set-add")]
    public async Task<IActionResult> AddToSortedSet(string key, string value, double score)
    {
        await _redisService.AddToSortedSetAsync(key, value, score);
        return Ok($"Value added to sorted set with score {score}: {key}");
    }

    [HttpGet("sorted-set-all/{key}")]
    public async Task<IActionResult> GetSortedSet(string key)
    {
        var sortedSet = await _redisService.GetSortedSetAsync(key);
        return Ok(sortedSet);
    }

    [HttpPost("publish")]
    public async Task<IActionResult> Publish(string channel, string message)
    {
        await _redisService.PublishAsync(channel, message);
        return Ok($"Message published to channel {channel}");
    }

    [HttpGet("keys")]
    public async Task<IActionResult> GetKeys(string pattern = "*")
    {
        var keys = await _redisService.GetAllKeysAsync(pattern);
        return Ok(keys);
    }

    [HttpGet("keys-detailed")]
    public async Task<IActionResult> GetKeysDetailed(string pattern = "*")
    {
        var keys = await _redisService.GetAllKeysAsync(pattern);
        var db = _redisService.GetDatabase();
        var result = new List<object>();

        foreach(var key in keys)
        {
            var type = await db.KeyTypeAsync(key);
            var ttl = await db.KeyTimeToLiveAsync(key);
            result.Add(new {
                Key = key,
                Type = type.ToString(),
                TTL = ttl?.TotalSeconds
            });
        }

        return Ok(result);
    }

    [HttpDelete("key/{key}")]
    public async Task<IActionResult> DeleteKey(string key)
    {
        var result = await _redisService.GetDatabase().KeyDeleteAsync(key);
        return Ok(new { Success = result, Message = result ? "Key deleted" : "Key not found" });
    }

    [HttpGet("inspect/{key}")]
    public async Task<IActionResult> InspectKey(string key)
    {
        var db = _redisService.GetDatabase();
        if (!await db.KeyExistsAsync(key)) return NotFound(new { Message = "Key not found" });

        var type = await db.KeyTypeAsync(key);
        
        switch (type)
        {
            case StackExchange.Redis.RedisType.String:
                var strVal = await db.StringGetAsync(key);
                return Ok(new { Type = "STRING", Data = strVal.ToString() });
            
            case StackExchange.Redis.RedisType.Hash:
                var hashEntries = await db.HashGetAllAsync(key);
                var dict = new Dictionary<string, string>();
                foreach(var e in hashEntries) dict[e.Name] = e.Value;
                return Ok(new { Type = "HASH", Data = dict });
                
            case StackExchange.Redis.RedisType.List:
                var listVals = await db.ListRangeAsync(key);
                return Ok(new { Type = "LIST", Data = listVals.Select(v => v.ToString()) });
                
            case StackExchange.Redis.RedisType.Set:
                var setVals = await db.SetMembersAsync(key);
                return Ok(new { Type = "SET", Data = setVals.Select(v => v.ToString()) });
                
            case StackExchange.Redis.RedisType.SortedSet:
                var zVals = await db.SortedSetRangeByRankWithScoresAsync(key);
                var zDict = new Dictionary<string, double>();
                foreach(var z in zVals) zDict[z.Element.ToString()] = z.Score;
                return Ok(new { Type = "ZSET", Data = zDict });
                
            default:
                try 
                {
                    // Eğer veri tipi Unknown ise, RedisJSON nesnesi (örn: sample_bicycle) olma ihtimali yüksektir.
                    var jsonResult = await db.ExecuteAsync("JSON.GET", key);
                    return Ok(new { Type = "JSON", Data = jsonResult.ToString() });
                } 
                catch 
                {
                    return Ok(new { Type = type.ToString(), Data = "Bu veri tipi (Module/JSON) okuma komutları tarafından desteklenmiyor." });
                }
        }
    }

    // --- NEW ADVANCED TYPES ---
    
    [HttpPost("hyperloglog-add")]
    public async Task<IActionResult> AddToHLL(string key, string value)
    {
        await _redisService.GetDatabase().HyperLogLogAddAsync(key, value);
        var count = await _redisService.GetDatabase().HyperLogLogLengthAsync(key);
        return Ok(new { Key = key, CurrentCount = count });
    }

    [HttpPost("geo-add")]
    public async Task<IActionResult> AddGeo(string key, double lon, double lat, string member)
    {
        await _redisService.GetDatabase().GeoAddAsync(key, lon, lat, member);
        return Ok($"Location added for {member}");
    }

    [HttpGet("geo-dist")]
    public async Task<IActionResult> GetGeoDist(string key, string m1, string m2)
    {
        var dist = await _redisService.GetDatabase().GeoDistanceAsync(key, m1, m2, GeoUnit.Kilometers);
        return Ok(new { Distance = dist });
    }
}
