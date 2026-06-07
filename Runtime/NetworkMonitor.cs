// Author: Umo <3356455519@qq.com>

using System.Collections;
using UnityEngine;
using Umo.Core.Log;
using Umo.Core.Managers;
using Umo.Core.Events;

namespace Umo.network
{
    /// <summary>
    /// 网络可用性监控 — 定期检测网络连接状态。
    /// </summary>
    public class NetworkMonitor
    {
        private readonly MonoBehaviour _owner;
        private Coroutine _monitorCoroutine;
        private NetworkReachability _lastState;

        /// <summary> 当前网络是否可用 </summary>
        public bool IsAvailable => Application.internetReachability != NetworkReachability.NotReachable;

        /// <summary> 检测间隔（秒） </summary>
        public float CheckInterval { get; set; } = 5f;

        public NetworkMonitor(MonoBehaviour owner)
        {
            _owner = owner;
            _lastState = Application.internetReachability;
        }

        /// <summary> 启动监控 </summary>
        public void Start()
        {
            if (_monitorCoroutine != null)
                _owner.StopCoroutine(_monitorCoroutine);

            _monitorCoroutine = _owner.StartCoroutine(MonitorLoop());
        }

        /// <summary> 停止监控 </summary>
        public void Stop()
        {
            _isRunning = false;
            if (_monitorCoroutine != null && _owner != null)
            {
                _owner.StopCoroutine(_monitorCoroutine);
                _monitorCoroutine = null;
            }
        }

        private bool _isRunning;

        private IEnumerator MonitorLoop()
        {
            _isRunning = true;
            while (_isRunning)
            {
                yield return new WaitForSecondsRealtime(CheckInterval);

                if (!_isRunning) yield break;

                var current = Application.internetReachability;
                if (current != _lastState)
                {
                    _lastState = current;

                    var eb = ManagerHub.Instance.Get<ManagerEventBus>();
                    eb?.Publish(new NetworkStatusChangedEvent
                    {
                        IsAvailable = current != NetworkReachability.NotReachable,
                        Reachability = (int)current
                    });

                    LogUtil.Info($"[NetworkMonitor] 网络状态变更: {current}");
                }
            }
        }
    }
}
