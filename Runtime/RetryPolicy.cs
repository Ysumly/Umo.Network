// Author: Umo <3356455519@qq.com>

using System;

namespace Umo.network
{
    /// <summary>
    /// 重试策略 — 可配置的指数退避重试。
    /// </summary>
    public class RetryPolicy
    {
        /// <summary> 最大重试次数 </summary>
        public int MaxRetries { get; set; } = 3;

        /// <summary> 初始延迟（秒） </summary>
        public float BaseDelaySeconds { get; set; } = 1f;

        /// <summary> 退避倍数（指数退避 = BaseDelay * Backoff^retryCount） </summary>
        public float BackoffMultiplier { get; set; } = 2f;

        /// <summary> 最大延迟上限（秒） </summary>
        public float MaxDelaySeconds { get; set; } = 30f;

        /// <summary> 可重试的条件（如网络错误、5xx） </summary>
        public Func<int, bool> ShouldRetry { get; set; }

        /// <summary> 计算第 N 次重试的等待时间 </summary>
        public float GetDelay(int retryCount)
        {
            var delay = BaseDelaySeconds * MathF.Pow(BackoffMultiplier, retryCount);
            return MathF.Min(delay, MaxDelaySeconds);
        }

        /// <summary> 默认重试策略（3次，1s→2s→4s） </summary>
        public static RetryPolicy Default => new()
        {
            MaxRetries = 3,
            BaseDelaySeconds = 1f,
            BackoffMultiplier = 2f,
            ShouldRetry = statusCode => statusCode >= 500 || statusCode == 0
        };

        /// <summary> 不重试 </summary>
        public static RetryPolicy NoRetry => new() { MaxRetries = 0 };
    }
}
