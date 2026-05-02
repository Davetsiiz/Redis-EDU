using System.Text.Json;
using RedisDemo.Models;
using StackExchange.Redis;

namespace RedisDemo.Services;

/// <summary>
/// Bu sınıf Redis üzerindeki düşük seviyeli tüm işlemleri (Strings, Lists, Hashes vb.) yönetir.
/// Her metodun üzerinde hangi Redis komutunu çalıştırdığı ve ne işe yaradığı açıklanmıştır.
/// </summary>
public class RedisService : IRedisService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisService(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    public IDatabase GetDatabase() => _db;

    #region String Operations
    
    // Redis Komutu: SET key value [EX seconds]
    // Açıklama: En temel veri tipidir. Bir anahtara karşılık bir değer atar.
    public async Task<bool> SetStringAsync(string key, string value, TimeSpan? expiry = null)
    {
        if (expiry.HasValue)
        {
            return await _db.StringSetAsync(key, value, expiry.Value);
        }
        return await _db.StringSetAsync(key, value);
    }

    // Redis Komutu: GET key
    // Açıklama: Bir anahtara karşılık gelen değeri okur.
    public async Task<string?> GetStringAsync(string key)
    {
        return await _db.StringGetAsync(key);
    }

    // Redis Komutu: INCR key
    // Açıklama: Sayısal bir değeri atomik olarak 1 artırır. Sayaçlar için mükemmeldir.
    public async Task<long> IncrementAsync(string key)
    {
        return await _db.StringIncrementAsync(key);
    }
    
    #endregion

    #region Hash Operations
    
    // Redis Komutu: HSET key field value
    // Açıklama: Bir anahtar altında birden fazla alan-değer çifti tutar. C# nesnelerini saklamak için idealdir.
    public async Task SetHashAsync<T>(string key, T value) where T : class
    {
        var properties = typeof(T).GetProperties();
        var hashEntries = properties.Select(p => 
            new HashEntry(p.Name, p.GetValue(value)?.ToString() ?? string.Empty)).ToArray();
            
        await _db.HashSetAsync(key, hashEntries);
    }

    // Redis Komutu: HGETALL key
    // Açıklama: Bir Hash içerisindeki tüm alanları ve değerleri getirir.
    public async Task<T?> GetHashAsync<T>(string key) where T : class
    {
        var hashEntries = await _db.HashGetAllAsync(key);
        if (hashEntries.Length == 0) return null;

        var obj = Activator.CreateInstance<T>();
        var properties = typeof(T).GetProperties();

        foreach (var entry in hashEntries)
        {
            var property = properties.FirstOrDefault(p => p.Name == entry.Name);
            if (property != null)
            {
                var val = Convert.ChangeType(entry.Value.ToString(), property.PropertyType);
                property.SetValue(obj, val);
            }
        }
        return obj;
    }
    
    #endregion

    #region List Operations
    
    // Redis Komutu: RPUSH key value
    // Açıklama: Listenin sonuna eleman ekler. Kuyruk (Queue) yapısı için kullanılır.
    public async Task PushToListAsync(string key, string value)
    {
        await _db.ListRightPushAsync(key, value);
    }

    // Redis Komutu: LRANGE key start stop
    // Açıklama: Listeden belirli aralıktaki elemanları getirir. (0 -1 tüm listeyi getirir)
    public async Task<List<string>> GetListAsync(string key)
    {
        var values = await _db.ListRangeAsync(key);
        return values.Select(v => v.ToString()).ToList();
    }
    
    #endregion

    #region Set Operations
    
    // Redis Komutu: SADD key member
    // Açıklama: Benzersiz elemanlardan oluşan bir küme oluşturur. Tekrarlanan veriyi otomatik reddeder.
    public async Task AddToSetAsync(string key, string value)
    {
        await _db.SetAddAsync(key, value);
    }

    // Redis Komutu: SMEMBERS key
    // Açıklama: Kümedeki tüm benzersiz elemanları getirir.
    public async Task<List<string>> GetSetAsync(string key)
    {
        var values = await _db.SetMembersAsync(key);
        return values.Select(v => v.ToString()).ToList();
    }
    
    #endregion

    #region Sorted Set Operations
    
    // Redis Komutu: ZADD key score member
    // Açıklama: Elemanları "score" değerine göre sıralı tutar. Liderlik tabloları için idealdir.
    public async Task AddToSortedSetAsync(string key, string value, double score)
    {
        await _db.SortedSetAddAsync(key, value, score);
    }

    // Redis Komutu: ZRANGE key start stop
    // Açıklama: Skor sırasına göre elemanları getirir.
    public async Task<List<string>> GetSortedSetAsync(string key)
    {
        var values = await _db.SortedSetRangeByRankAsync(key);
        return values.Select(v => v.ToString()).ToList();
    }
    
    #endregion

    #region Pub/Sub
    
    // Redis Komutu: PUBLISH channel message
    // Açıklama: Bir kanala mesaj yayınlar. Dinleyen tüm aboneler bu mesajı alır.
    public async Task PublishAsync(string channel, string message)
    {
        var pub = _redis.GetSubscriber();
        await pub.PublishAsync(RedisChannel.Literal(channel), message);
    }

    // Redis Komutu: SUBSCRIBE channel
    // Açıklama: Belirli bir kanalı dinlemeye başlar.
    public void Subscribe(string channel, Action<string> handler)
    {
        var sub = _redis.GetSubscriber();
        sub.Subscribe(RedisChannel.Literal(channel), (c, m) => handler(m.ToString()));
    }
    
    #endregion

    public async Task<List<string>> GetAllKeysAsync(string pattern = "*")
    {
        var endpoints = _redis.GetEndPoints();
        var server = _redis.GetServer(endpoints[0]);
        var keys = server.Keys(pattern: pattern);
        return await Task.FromResult(keys.Select(k => k.ToString()).ToList());
    }
}
