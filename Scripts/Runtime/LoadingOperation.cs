using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Bipolar.SceneManagement
{
    public enum LoadingResult
    {
        Pending,
        Loaded,
        AlreadyLoaded,
        Busy,
        InvalidContext,
    }

    public sealed class LoadingOperation : CustomYieldInstruction
    {
        public event Action<LoadingOperation> OnCompleted;

        public SceneContext Context { get; }
        public bool IsDone { get; private set; }
        public float Progress { get; private set; }
        public LoadingResult Result { get; private set; }

        public override bool keepWaiting => IsDone == false;

        internal LoadingOperation(SceneContext context)
        {
            Context = context;
            Result = LoadingResult.Pending;
        }

        public LoadingOperationAwaiter GetAwaiter()
        {
            return new LoadingOperationAwaiter(this);
        }

        internal static LoadingOperation Completed(SceneContext context, LoadingResult result)
        {
            var operation = new LoadingOperation(context)
            {
                IsDone = true,
                Progress = result == LoadingResult.AlreadyLoaded || result == LoadingResult.Loaded ? 1f : 0f,
                Result = result,
            };
            return operation;
        }

        internal void SetProgress(float progress)
        {
            if (IsDone)
                return;

            Progress = Mathf.Clamp01(progress);
        }

        internal void Complete(LoadingResult result)
        {
            if (IsDone)
                return;

            IsDone = true;
            Progress = result == LoadingResult.Loaded || result == LoadingResult.AlreadyLoaded ? 1f : Progress;
            Result = result;
            OnCompleted?.Invoke(this);
        }

        public readonly struct LoadingOperationAwaiter : INotifyCompletion
        {
            private readonly LoadingOperation operation;

            public bool IsCompleted => operation.IsDone;

            internal LoadingOperationAwaiter(LoadingOperation operation)
            {
                this.operation = operation;
            }

            public void OnCompleted(Action continuation)
            {
                if (operation.IsDone)
                {
                    continuation?.Invoke();
                    return;
                }

                operation.OnCompleted += _ => continuation?.Invoke();
            }

            public LoadingResult GetResult()
            {
                return operation.Result;
            }
        }
    }
}
