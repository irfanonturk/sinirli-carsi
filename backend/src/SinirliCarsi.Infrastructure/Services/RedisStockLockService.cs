using SinirliCarsi.Application.Interfaces;
using StackExchange.Redis;

namespace SinirliCarsi.Infrastructure.Services;

public class RedisStockLockService : IStockLockService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisStockLockService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<IAsyncDisposable?> AcquireLockAsync(string resourceKey, TimeSpan expiry, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var lockKey = $"lock:{resourceKey}";
        var lockToken = Guid.NewGuid().ToString("N");

        for (int attempt = 0; attempt < 15; attempt++)
        {
            if (await db.StringSetAsync(lockKey, lockToken, expiry, When.NotExists))
            {
                return new RedisLockHandle(db, lockKey, lockToken);
            }
            await Task.Delay(20, ct);
        }

        return null;
    }

    private sealed class RedisLockHandle : IAsyncDisposable
    {
        private const string ReleaseScript =
            "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string _token;

        public RedisLockHandle(IDatabase db, string key, string token)
        {
            _db = db;
            _key = key;
            _token = token;
        }

        public async ValueTask DisposeAsync()
        {
            await _db.ScriptEvaluateAsync(ReleaseScript, new RedisKey[] { _key }, new RedisValue[] { _token });
        }
    }
}

