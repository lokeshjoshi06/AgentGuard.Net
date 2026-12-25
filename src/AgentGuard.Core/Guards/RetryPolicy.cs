using System.Net;

namespace AgentGuard.Core.Guards;

/// <summary>
/// Deterministic retry classification and exponential backoff with full jitter
/// to avoid thundering-herd retry storms during transient outages.
/// </summary>
public sealed class RetryPolicy
{
    private readonly int _maxRetries;
    private readonly TimeSpan _baseDelay;
    private readonly TimeSpan _maxDelay;
    private readonly Func<double> _randomDouble;

    public RetryPolicy(
        int maxRetries = 3,
        TimeSpan? baseDelay = null,
        TimeSpan? maxDelay = null,
        Func<double>? randomDouble = null)
    {
        if (maxRetries < 0) throw new ArgumentOutOfRangeException(nameof(maxRetries));

        _maxRetries = maxRetries;
        _baseDelay = baseDelay ?? TimeSpan.FromMilliseconds(500);
        _maxDelay = maxDelay ?? TimeSpan.FromSeconds(8);
        _randomDouble = randomDouble ?? (() => Random.Shared.NextDouble());
    }

    public int MaxRetries => _maxRetries;

    /// <summary>
    /// Classifies HTTP status codes for safe retry decisions.
    /// Permanent errors (400, 401, 403, 422) are never blindly retried.
    /// </summary>
    public static bool ShouldRetry(HttpStatusCode statusCode, bool hasIdempotencyKey = false)
    {
        return statusCode switch
        {
            HttpStatusCode.TooManyRequests => true,      // 429
            HttpStatusCode.BadGateway => true,           // 502
            HttpStatusCode.ServiceUnavailable => true,   // 503
            HttpStatusCode.GatewayTimeout => hasIdempotencyKey, // 504: safe only when idempotent
            HttpStatusCode.RequestTimeout => hasIdempotencyKey, // 408: safe only when idempotent
            _ => false
        };
    }

    /// <summary>
    /// Computes Full Jitter backoff: random(0, min(maxDelay, baseDelay * 2^attempt)).
    /// </summary>
    public TimeSpan ComputeDelay(int attempt)
    {
        if (attempt < 0) throw new ArgumentOutOfRangeException(nameof(attempt));

        var exponentialMs = _baseDelay.TotalMilliseconds * Math.Pow(2, attempt);
        var cappedMs = Math.Min(_maxDelay.TotalMilliseconds, exponentialMs);
        var jitterFactor = Math.Clamp(_randomDouble(), 0.0, 1.0);
        return TimeSpan.FromMilliseconds(cappedMs * jitterFactor);
    }
}
