// Author: Umo <3356455519@qq.com>

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Umo.Core.Log;
using UnityEngine.Networking;
using Umo.Core.Managers;
using Umo.Core.Events;

namespace Umo.network
{
    /// <summary>
    /// 请求队列 — 并发控制 + 重试逻辑。
    /// </summary>
    public class RequestQueue
    {
        private readonly MonoBehaviour _owner;
        private readonly Queue<PendingRequest> _pendingQueue = new();
        private int _activeCount;
        private readonly int _maxConcurrent;

        /// <summary> 当前活跃请求数 </summary>
        public int ActiveCount => _activeCount;

        /// <summary> 等待中请求数 </summary>
        public int PendingCount => _pendingQueue.Count;

        private struct PendingRequest
        {
            public HttpRequest Request;
            public Action<string> OnSuccess;
            public Action<string> OnError;
        }

        public RequestQueue(MonoBehaviour owner, int maxConcurrent = 4)
        {
            _owner = owner;
            _maxConcurrent = maxConcurrent;
        }

        /// <summary>
        /// 发送请求（GET 字符串返回）。
        /// </summary>
        public void Send(HttpRequest request, Action<string> onSuccess, Action<string> onError = null)
        {
            if (_activeCount < _maxConcurrent)
            {
                _activeCount++;
                _owner.StartCoroutine(ExecuteRequest(request, 0, onSuccess, onError));
            }
            else
            {
                _pendingQueue.Enqueue(new PendingRequest { Request = request, OnSuccess = onSuccess, OnError = onError });
                LogUtil.Warning($"[RequestQueue] 请求排队 — 当前活跃:{_activeCount}/{_maxConcurrent}, 等待:{_pendingQueue.Count}");
            }
        }

        /// <summary>
        /// 发送请求并自动解析 JSON。
        /// </summary>
        public void SendJson<T>(HttpRequest request, Action<T> onSuccess, Action<string> onError = null) where T : class
        {
            Send(request, json =>
            {
                try
                {
                    var obj = JsonUtility.FromJson<T>(json);
                    onSuccess?.Invoke(obj);
                }
                catch (Exception e)
                {
                    onError?.Invoke($"JSON 解析失败: {e.Message}");
                }
            }, onError);
        }

        private IEnumerator ExecuteRequest(HttpRequest request, int retryCount, Action<string> onSuccess, Action<string> onError)
        {
            var uwr = BuildUWR(request);

            var eb = ManagerHub.Instance.Get<ManagerEventBus>();

            // 下载（带进度）
            uwr.SendWebRequest();
            while (!uwr.isDone)
            {
                eb?.Publish(new RequestProgressEvent { Url = request.Url, Progress = uwr.downloadProgress });
                yield return null;
            }

            _activeCount--;

            // 处理等待队列中的请求
            ProcessPendingQueue();

            if (uwr.result == UnityWebRequest.Result.Success)
            {
                var response = uwr.downloadHandler.text;
                eb?.Publish(new RequestCompleteEvent
                {
                    Url = request.Url,
                    Method = request.Method,
                    StatusCode = (int)uwr.responseCode,
                    ResponseSize = uwr.downloadedBytes
                });

                onSuccess?.Invoke(response);
            }
            else
            {
                // 重试逻辑
                if (retryCount < request.Retry.MaxRetries)
                {
                    var delay = request.Retry.GetDelay(retryCount);
                    var shouldRetry = request.Retry.ShouldRetry?.Invoke((int)uwr.responseCode) ?? true;

                    if (shouldRetry)
                    {
                        LogUtil.Warning($"[RequestQueue] 请求失败，{delay}s 后重试 ({retryCount + 1}/{request.Retry.MaxRetries}): {request.Url}");
                        yield return new WaitForSecondsRealtime(delay);
                        _activeCount++;
                        _owner.StartCoroutine(ExecuteRequest(request, retryCount + 1, onSuccess, onError));
                        yield break;
                    }
                }

                eb?.Publish(new RequestFailedEvent
                {
                    Url = request.Url,
                    Method = request.Method,
                    Error = uwr.error,
                    RetryCount = retryCount
                });

                onError?.Invoke(uwr.error);
            }

            uwr.Dispose();
        }

        private void ProcessPendingQueue()
        {
            while (_pendingQueue.Count > 0 && _activeCount < _maxConcurrent)
            {
                var pending = _pendingQueue.Dequeue();
                _activeCount++;
                _owner.StartCoroutine(ExecuteRequest(pending.Request, 0, pending.OnSuccess, pending.OnError));
            }
        }

        private static UnityWebRequest BuildUWR(HttpRequest request)
        {
            var uwr = new UnityWebRequest(request.Url, request.Method);
            if (!string.IsNullOrEmpty(request.Body))
            {
                var bodyRaw = System.Text.Encoding.UTF8.GetBytes(request.Body);
                uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
            }
            uwr.downloadHandler = new DownloadHandlerBuffer();
            uwr.timeout = request.Timeout;
            uwr.SetRequestHeader("Content-Type", request.ContentType);

            if (request.Headers != null)
            {
                foreach (var kv in request.Headers)
                    uwr.SetRequestHeader(kv.Key, kv.Value);
            }

            return uwr;
        }
    }
}
