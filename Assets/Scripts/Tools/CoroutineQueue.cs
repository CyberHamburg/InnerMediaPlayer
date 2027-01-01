using InnerMediaPlayer.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace InnerMediaPlayer.Tools
{
    internal class CoroutineQueue : MonoBehaviour
    {
        private Queue<Func<CancellationTokenSource, IProgress<TaskStatus>, IEnumerator>> _taskQueue;

        protected CancellationTokenSource cancelTokenSource;
        protected TaskProgress progress;
        protected Coroutine currentCoroutine;
        private bool _isRunning;

        private void Awake()
        {
            cancelTokenSource = new CancellationTokenSource();
            progress = new TaskProgress();
            _taskQueue = new Queue<Func<CancellationTokenSource, IProgress<TaskStatus>, IEnumerator>>();
        }

        internal void Run(Func<CancellationTokenSource, IProgress<TaskStatus>, IEnumerator> method)
        {
            _taskQueue.Enqueue(method);
            //已经有运行循环时新的任务会由该循环接着执行；若此时有任务正在运行则先将其取消
            if (_isRunning)
            {
                if (progress.Status == TaskStatus.Running)
                    cancelTokenSource.Cancel();
                return;
            }

            RunLoop();
        }

        private async void RunLoop()
        {
            _isRunning = true;
            try
            {
                while (_taskQueue.Count > 0)
                {
                    //每次开始新任务前重置取消令牌，避免上一次停止任务时遗留的取消状态立即取消新任务
                    cancelTokenSource.Reset();
                    Func<CancellationTokenSource, IProgress<TaskStatus>, IEnumerator> newTaskFunc = _taskQueue.Dequeue();
                    try
                    {
                        currentCoroutine = StartCoroutine(newTaskFunc(cancelTokenSource, progress));
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        ((IProgress<TaskStatus>)progress).Report(TaskStatus.Faulted);
                        continue;
                    }

                    //等待当前协程结束后再处理队列中的下一个任务
                    while (progress.Status == TaskStatus.Running)
                        await Task.Yield();
#if UNITY_DEBUG
                    Debug.Log($"协程任务运行完成，状态:{progress.Status}");
#endif
                }
            }
            finally
            {
                _isRunning = false;
            }
        }

        internal void Stop()
        {
            if (cancelTokenSource == null)
                throw new NullReferenceException("取消令牌为空");
            //没有正在运行的任务时停止队列不能取消令牌，否则取消状态会被遗留下来并立即取消下一个任务
            if (progress.Status != TaskStatus.Running)
                return;
#if UNITY_DEBUG
            Debug.Log("停止协程任务运行");
#endif
            cancelTokenSource.Cancel();
        }
    }
}
