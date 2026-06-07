// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Networking;

namespace Umo.network
{
    /// <summary>
    /// 请求构建器 — 流式 API 构建 HTTP 请求。
    ///
    /// 使用方式：
    /// <code>
    ///   var req = RequestBuilder.Get("https://api.example.com/data")
    ///       .WithHeader("Authorization", "Bearer xxx")
    ///       .WithTimeout(10)
    ///       .WithRetry(3)
    ///       .Build();
    /// </code>
    /// </summary>
    public class RequestBuilder
    {
        private string _url;
        private string _method = "GET";
        private string _body;
        private readonly Dictionary<string, string> _headers = new();
        private int _timeout = 30;
        private RetryPolicy _retryPolicy = RetryPolicy.Default;
        private string _contentType = "application/json";

        private RequestBuilder(string url)
        {
            _url = url;
        }

        public static RequestBuilder Get(string url) => new(url);
        public static RequestBuilder Post(string url, string body = null) => new(url) { _method = "POST", _body = body };
        public static RequestBuilder Put(string url, string body = null) => new(url) { _method = "PUT", _body = body };
        public static RequestBuilder Delete(string url) => new(url) { _method = "DELETE" };

        public RequestBuilder WithHeader(string key, string value)
        {
            _headers[key] = value;
            return this;
        }

        public RequestBuilder WithAuthorization(string token)
        {
            _headers["Authorization"] = $"Bearer {token}";
            return this;
        }

        public RequestBuilder WithBody(string body)
        {
            _body = body;
            return this;
        }

        public RequestBuilder WithJsonBody<T>(T data)
        {
            _body = UnityEngine.JsonUtility.ToJson(data);
            _contentType = "application/json";
            return this;
        }

        public RequestBuilder WithTimeout(int seconds)
        {
            _timeout = seconds;
            return this;
        }
        /// <summary>
        /// 设置重试次数（默认 3 次，0 表示不重试）。
        /// 注意: 如果需要更复杂的重试策略，请使用 WithRetryPolicy 方法传入自定义的 RetryPolicy 对象。
        /// 如果已有重试策略，WithRetry 将覆盖之前的设置。
        /// </summary>
        public RequestBuilder WithRetry(int maxRetries)
        {
            _retryPolicy = new RetryPolicy { MaxRetries = maxRetries };
            return this;
        }

        public RequestBuilder WithRetryPolicy(RetryPolicy policy)
        {
            _retryPolicy = policy;
            return this;
        }

        public RequestBuilder WithContentType(string contentType)
        {
            _contentType = contentType;
            return this;
        }

        /// <summary> 构建 UnityWebRequest </summary>
        public UnityWebRequest CreateRequest()
        {
            var uwr = new UnityWebRequest(_url, _method);
            if (!string.IsNullOrEmpty(_body))
            {
                var bodyRaw = Encoding.UTF8.GetBytes(_body);
                uwr.uploadHandler = new UploadHandlerRaw(bodyRaw);
            }
            uwr.downloadHandler = new DownloadHandlerBuffer();
            uwr.timeout = _timeout;
            uwr.SetRequestHeader("Content-Type", _contentType);

            foreach (var kv in _headers)
                uwr.SetRequestHeader(kv.Key, kv.Value);

            return uwr;
        }

        /// <summary> 构建 HttpRequest </summary>
        public HttpRequest Build()
        {
            return new HttpRequest
            {
                Url = _url,
                Method = _method,
                Body = _body,
                Headers = new Dictionary<string, string>(_headers),
                Timeout = _timeout,
                Retry = _retryPolicy,
                ContentType = _contentType,
            };
        }
    }

    /// <summary>
    /// HTTP 请求数据结构。
    /// </summary>
    [Serializable]
    public class HttpRequest
    {
        public string Url;
        public string Method = "GET";
        public string Body;
        public Dictionary<string, string> Headers = new();
        public int Timeout = 30;
        public RetryPolicy Retry = RetryPolicy.Default;
        public string ContentType = "application/json";
    }
}
