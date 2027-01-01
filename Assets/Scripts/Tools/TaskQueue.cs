using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InnerMediaPlayer.Models;
using UnityEngine;

namespace InnerMediaPlayer.Tools
{
    internal class CancellationTokenSource
    {
        private System.Threading.CancellationTokenSource _token;

        internal bool IsCancellationRequested
        {
            get
            {
                bool isCancellationRequested = _token.IsCancellationRequested;
                if (isCancellationRequested)
                {
                    _token.Dispose();
                    _token = new System.Threading.CancellationTokenSource();
                }

                return isCancellationRequested;
            }
        }

        internal CancellationTokenSource()
        {
            _token = new System.Threading.CancellationTokenSource();
        }

        internal void Cancel() => _token.Cancel();

        internal void Reset()
        {
            _token.Dispose();
            _token = new System.Threading.CancellationTokenSource();
        }
    }

    /// <summary>
    /// 同时只有一个任务在运行的队列，再次加入任务会取消前面正在运行的任务
    /// </summary>
    internal class TaskQueue
    {
        private readonly Queue<Func<CancellationTokenSource, IProgress<TaskStatus>, Task>> _taskQueue;
        private readonly Queue<string> _taskNames;
        protected TaskProgress process;
        protected CancellationTokenSource cancelTokenSource;
        private bool _isRunning;

        protected internal TaskStatus Status => process.Status;

        internal TaskQueue()
        {
            _taskQueue = new Queue<Func<CancellationTokenSource, IProgress<TaskStatus>, Task>>(3);
            _taskNames = new Queue<string>(3);
            cancelTokenSource = new CancellationTokenSource();
            process = new TaskProgress();
        }

        internal void AddTask(Func<CancellationTokenSource, IProgress<TaskStatus>, Task> taskFunc)
        {
            EnqueueTask(taskFunc.Method.Name, taskFunc);
        }

        protected void EnqueueTask(string methodName, Func<CancellationTokenSource, IProgress<TaskStatus>, Task> taskFunc)
        {
            _taskQueue.Enqueue(taskFunc);
            _taskNames.Enqueue(methodName);
            //已经有运行循环时新的任务会由该循环接着执行；若此时有任务正在运行则先将其取消
            if (_isRunning)
            {
                if (process.Status == TaskStatus.Running)
                    cancelTokenSource.Cancel();
                return;
            }

            Run();
        }

        private async void Run()
        {
            _isRunning = true;
            try
            {
                while (_taskQueue.Count > 0)
                {
                    //每次开始新任务前重置取消令牌，避免上一次停止任务时遗留的取消状态立即取消新任务
                    cancelTokenSource.Reset();
                    string methodName = _taskNames.Dequeue();
                    Func<CancellationTokenSource, IProgress<TaskStatus>, Task> runningFunc = _taskQueue.Dequeue();
                    try
                    {
                        await runningFunc(cancelTokenSource, process);
                    }
                    catch (MissingReferenceException)
                    {
                        return;
                    }
                    catch (Exception e)
                    {
                        //任务中未处理的异常不能使任务状态一直停留在运行中，否则后续任务将一直等待
                        Debug.LogException(e);
                        ((IProgress<TaskStatus>)process).Report(TaskStatus.Faulted);
                    }
#if UNITY_DEBUG
                    Debug.Log($"{methodName}任务运行完成，状态:{process.Status}");
#endif
                }
            }
            finally
            {
                _isRunning = false;
            }
        }

        internal virtual void Stop()
        {
            Stop(GetType().Name);
        }

        protected void Stop(string methodName)
        {
            if (cancelTokenSource == null)
                throw new NullReferenceException("取消令牌为空");
            //没有正在运行的任务时停止队列不能取消令牌，否则取消状态会被遗留下来并立即取消下一个任务
            if (process.Status != TaskStatus.Running)
                return;
#if UNITY_DEBUG
            Debug.Log($"停止{methodName}任务运行");
#endif
            cancelTokenSource.Cancel();
        }

        internal void Binder<T>(T t) where T : ITaskQueueBinding
        {
            t.CallBack?.Invoke();
            AddTask(t.Func);
        }
    }

    /// <summary>
    /// 同时只有一个任务在运行的队列，再次加入任务会取消前面正在运行的任务
    /// </summary>
    internal class TaskQueue<TParam1> : TaskQueue
    {
        internal void AddTask(TParam1 param1, Func<TParam1, CancellationTokenSource, IProgress<TaskStatus>, Task> taskFunc)
        {
            EnqueueTask(taskFunc.Method.Name, (token, progress) => taskFunc(param1, token, progress));
        }

        internal new void Binder<T>(T t) where T : ITaskQueueBinding<TParam1>
        {
            t.CallBack?.Invoke();
            AddTask(t.Param1, t.Func);
        }
    }

    /// <summary>
    /// 同时只有一个任务在运行的队列，再次加入任务会取消前面正在运行的任务
    /// </summary>
    internal class TaskQueue<TParam1, TParam2> : TaskQueue<TParam1>
    {
        internal void AddTask(TParam1 param1, TParam2 param2, Func<TParam1, TParam2, CancellationTokenSource, IProgress<TaskStatus>, Task> taskFunc)
        {
            EnqueueTask(taskFunc.Method.Name, (token, progress) => taskFunc(param1, param2, token, progress));
        }

        internal new void Binder<T>(T t) where T : ITaskQueueBinding<TParam1, TParam2>
        {
            t.CallBack?.Invoke();
            AddTask(t.Param1, t.Param2, t.Func);
        }
    }

    /// <summary>
    /// 同时只有一个任务在运行的队列，再次加入任务会取消前面正在运行的任务
    /// </summary>
    internal class TaskQueue<TParam1, TParam2, TParam3> : TaskQueue<TParam1, TParam2>
    {
        internal void AddTask(TParam1 param1, TParam2 param2, TParam3 param3, Func<TParam1, TParam2, TParam3, CancellationTokenSource, IProgress<TaskStatus>, Task> taskFunc)
        {
            EnqueueTask(taskFunc.Method.Name, (token, progress) => taskFunc(param1, param2, param3, token, progress));
        }

        internal new void Binder<T>(T t) where T : ITaskQueueBinding<TParam1, TParam2, TParam3>
        {
            t.CallBack?.Invoke();
            AddTask(t.Param1, t.Param2, t.Param3, t.Func);
        }
    }
}
