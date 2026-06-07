# Umo Network (com.umo.network)

## 概述

生产级网络系统，UnityWebRequest 封装、请求队列、并发控制、指数退避重试和 JSON 自动序列化。

## 核心类

| 类 | 说明 |
|---|---|
| `NetworkManager` | 网络管理器 — PersistentMonoSingleton + IManager |
| `HttpRequest` | 请求数据结构 |
| `RequestBuilder` | 构建器 — 流式 API 构建请求 |
| `RequestQueue` | 请求队列 — 并发控制 + 重试 |
| `RetryPolicy` | 重试策略 — 指数退避 |
| `NetworkMonitor` | 网络监控 — 定期检测连接状态 |

## 使用方式

```csharp
// GET
var req = RequestBuilder.Get("https://api.example.com/data")
    .WithTimeout(10)
    .Build();
NetworkManager.Instance.Get(req, onSuccess: json => Debug.Log(json));

// GET JSON 自动反序列化
NetworkManager.Instance.GetJson<PlayerData>(req, onSuccess: data => { });

// POST JSON
NetworkManager.Instance.PostJson<LoginReq, LoginRes>(req, loginData, onSuccess: res => { });

// Ping
NetworkManager.Instance.Ping("https://google.com", onResult: ok => { });
```

## 事件

- `NetworkStatusChangedEvent` — 网络状态变更
- `RequestCompleteEvent` — 请求完成
- `RequestFailedEvent` — 请求失败
- `RequestProgressEvent` — 请求进度
