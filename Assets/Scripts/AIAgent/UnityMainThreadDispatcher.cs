using System;
using System.Collections.Concurrent;
using UnityEngine;

public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static UnityMainThreadDispatcher _instance;
    private static readonly ConcurrentQueue<Action> _executionQueue = new ConcurrentQueue<Action>();

    public static UnityMainThreadDispatcher Instance
    {
        get
        {
            if (_instance == null)
            {
                Debug.LogError("[Nexus-Prime] 致命错误: 场景中缺失 UnityMainThreadDispatcher 实例！");
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject); // 确保切场景时不被销毁
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // 每一帧的主线程中，安全地执行网络线程塞进来的所有 UI 和 3D 渲染任务
        while (_executionQueue.TryDequeue(out var action))
        {
            action?.Invoke();
        }
    }

    /// <summary>
    /// 供 WebSocket/MQTT 子线程调用，将任务排入主线程队列
    /// </summary>
    public void Enqueue(Action action)
    {
        if (action == null) return;
        _executionQueue.Enqueue(action);
    }
}