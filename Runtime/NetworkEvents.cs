// Author: Umo <3356455519@qq.com>

namespace Umo.network
{
    /// <summary> 网络状态变更事件 </summary>
    public struct NetworkStatusChangedEvent
    {
        public bool IsAvailable;
        public int Reachability;  // 0=NotReachable, 1=Carrier, 2=LAN
    }

    /// <summary> 请求完成事件 </summary>
    public struct RequestCompleteEvent
    {
        public string Url;
        public string Method;
        public int StatusCode;
        public ulong ResponseSize;
    }

    /// <summary> 请求失败事件 </summary>
    public struct RequestFailedEvent
    {
        public string Url;
        public string Method;
        public string Error;
        public int RetryCount;
    }

    /// <summary> 请求进度事件 </summary>
    public struct RequestProgressEvent
    {
        public string Url;
        public float Progress;  // 0~1
    }
}
