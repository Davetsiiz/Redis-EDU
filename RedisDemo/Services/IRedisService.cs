using RedisDemo.Models;
using StackExchange.Redis;

namespace RedisDemo.Services;

public interface IRedisService
{
    // String Operations
    Task<bool> SetStringAsync(string key, string value, TimeSpan? expiry = null);
    Task<string?> GetStringAsync(string key);
    Task<long> IncrementAsync(string key);
    
    // Hash Operations (Nesne saklamak için ideal)
    Task SetHashAsync<T>(string key, T value) where T : class;
    Task<T?> GetHashAsync<T>(string key) where T : class;
    
    // List Operations (Sıralı veriler, kuyruklar)
    Task PushToListAsync(string key, string value);
    Task<List<string>> GetListAsync(string key);
    
    // Set Operations (Benzersiz öğeler)
    Task AddToSetAsync(string key, string value);
    Task<List<string>> GetSetAsync(string key);
    
    // Sorted Set Operations (Skor bazlı sıralama)
    Task AddToSortedSetAsync(string key, string value, double score);
    Task<List<string>> GetSortedSetAsync(string key);
    
    // Pub/Sub
    Task PublishAsync(string channel, string message);
    void Subscribe(string channel, Action<string> handler);
    
    // Keys
    Task<List<string>> GetAllKeysAsync(string pattern = "*");
    
    // Low level access
    IDatabase GetDatabase();
}
