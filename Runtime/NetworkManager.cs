// Author: Umo <3356455519@qq.com>
// 生产级网络管理器 — UnityWebRequest 封装、请求队列、并发控制、重试、进度

using System;
using System.Collections.Generic;
using Umo.Core.Singlenton;
using Umo.Core.Managers;
using Umo.Core.Events;
using UnityEngine;
using Umo.Core.Log;

namespace Umo.network
{
    /// <summary>
    /// 生产级网络管理器。
    /// PersistentMonoSingleton + IManager，通过 [Manager] 自动注册。
    ///
    /// 使用方式：
    /// <code>
    ///   var req = RequestBuilder.Get("https://api.example.com/data").Build();
    ///   NetworkManager.Instance.Get(req, onSuccess: json => { });
    ///   NetworkManager.Instance.PostJson(req, myData, onSuccess: result => { });
    /// </code>
    /// </summary>
    [Manager(Priority = 40, Tag = "Network")]
    public class NetworkManager : PersistentMonoSingleton<NetworkManager>, IManager
    {
        // ===== IManager 实现 =====
        public ManagerState State { get; private set; } = ManagerState.Uninitialized;
        public int Priority => 40;
        public IReadOnlyList<Type> Dependencies => new[] { typeof(ManagerEventBus) };

        public void Initialize()
        {
            State = ManagerState.Initializing;

            _requestQueue = new RequestQueue(this, MaxConcurrentRequests);
            _networkMonitor = new NetworkMonitor(this);
            _eventBus = ManagerHub.Instance.Get<ManagerEventBus>();

            LogUtil.Info($"[NetworkManager] 网络系统初始化 — 并发上限:{MaxConcurrentRequests}");
            State = ManagerState.Initialized;
        }

        public void PostInitialize()
        {
            State = ManagerState.PostInitializing;
            _networkMonitor.Start();
            LogUtil.Info("[NetworkManager] 后初始化完成 — 网络监控已启动");
            State = ManagerState.Ready;
        }

        public void OnReady()
        {
            LogUtil.Info($"[NetworkManager] 网络系统就绪 ✓ — 网络状态: {(_networkMonitor.IsAvailable ? "在线" : "离线")}");
        }

        public void Shutdown()
        {
            State = ManagerState.Disposing;
            _networkMonitor.Stop();
            LogUtil.Info("[NetworkManager] 网络系统关闭");
            State = ManagerState.Disposed;
        }

        // ===== 私有字段 =====
        private RequestQueue _requestQueue;
        private NetworkMonitor _networkMonitor;
        private ManagerEventBus _eventBus;

        [Header("网络配置"), SerializeField]
        private int MaxConcurrentRequests = 4;

        /// <summary> 网络是否可用 </summary>
        public bool IsAvailable => _networkMonitor?.IsAvailable ?? false;

        // ===== HTTP API =====

        /// <summary> GET 请求 </summary>
        public void Get(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            request.Method = "GET";
            request.Body = null;
            _requestQueue.Send(request, onSuccess, onError);
        }

        /// <summary> GET JSON（自动反序列化） </summary>
        public void GetJson<T>(HttpRequest request, Action<T> onSuccess, Action<string> onError = null) where T : class
        {
            request.Method = "GET";
            request.Body = null;
            _requestQueue.SendJson(request, onSuccess, onError);
        }

        /// <summary> POST 请求 </summary>
        public void Post(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            request.Method = "POST";
            _requestQueue.Send(request, onSuccess, onError);
        }

        /// <summary> POST JSON 对象（自动序列化 + 反序列化） </summary>
        public void PostJson<TReq, TRes>(HttpRequest request, TReq body, Action<TRes> onSuccess, Action<string> onError = null)
            where TRes : class
        {
            request.Method = "POST";
            request.Body = JsonUtility.ToJson(body);
            _requestQueue.SendJson(request, onSuccess, onError);
        }

        /// <summary> PUT 请求 </summary>
        public void Put(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            request.Method = "PUT";
            _requestQueue.Send(request, onSuccess, onError);
        }

        /// <summary> DELETE 请求 </summary>
        public void Delete(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            request.Method = "DELETE";
            request.Body = null;
            _requestQueue.Send(request, onSuccess, onError);
        }

        /// <summary> 发送任意请求 </summary>
        public void Send(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            _requestQueue.Send(request, onSuccess, onError);
        }

        /// <summary> 发起 Ping 测试 </summary>
        public void Ping(string url, Action<bool> onResult)
        {
            var req = RequestBuilder.Get(url)
                .WithTimeout(5)
                .WithRetryPolicy(RetryPolicy.NoRetry)
                .Build();
            Get(req, _ => onResult?.Invoke(true), _ => onResult?.Invoke(false));
        }
    }
}
