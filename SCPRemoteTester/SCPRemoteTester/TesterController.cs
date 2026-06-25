using System;
using System.Collections.Concurrent;
using LabLogger = LabApi.Features.Console.Logger;
using UnityEngine;

namespace SCPRemoteTester
{
    public sealed class TesterController : MonoBehaviour
    {
        private readonly ConcurrentQueue<Action> _mainThreadActions = new();

        internal void Enqueue(Action action)
        {
            if (action == null) return;
            _mainThreadActions.Enqueue(action);
        }

        private void Update()
        {
            while (_mainThreadActions.TryDequeue(out var action))
            {
                try { action(); }
                catch (Exception ex)
                {
                    LabLogger.Error($"[SCPRemoteTester] 主线程执行异常: {ex.Message}");
                }
            }
        }
    }
}
