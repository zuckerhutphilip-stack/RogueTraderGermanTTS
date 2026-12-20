using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace RogueTraderGermanTTS
{
    internal enum SynthesisPriority { High = 0, Medium = 1, Low = 2 }

    internal sealed class NativeSynthesisQueue : IDisposable
    {
        private readonly object gate = new object();
        private readonly Queue<Job>[] queues = { new Queue<Job>(), new Queue<Job>(), new Queue<Job>() };
        private readonly Thread worker;
        private readonly int capacity;
        private bool stopped;
        private int pending;
        internal int Pending { get { lock(gate) return pending; } }
        private Job? active;

        private abstract class Job
        {
            internal abstract bool Cancelled { get; }
            internal abstract void Run();
            internal abstract void Cancel();
        }
        private sealed class Job<T> : Job
        {
            private readonly Func<T> work;
            private readonly CancellationToken token;
            internal readonly TaskCompletionSource<T> Completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal Job(Func<T> work, CancellationToken token) { this.work = work; this.token = token; }
            internal override bool Cancelled => token.IsCancellationRequested || Completion.Task.IsCanceled;
            internal override void Cancel() => Completion.TrySetCanceled();
            internal override void Run()
            {
                if (Cancelled) { Cancel(); return; }
                try
                {
                    T result = work();
                    if (Cancelled) Cancel(); else Completion.TrySetResult(result);
                }
                catch (Exception ex) { if (Cancelled) Cancel(); else Completion.TrySetException(ex); }
            }
        }
        internal NativeSynthesisQueue(int capacity = 64)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
            worker = new Thread(Loop, 8 * 1024 * 1024) { IsBackground = true, Name = "GermanTTS-Synthesis" };
            worker.Start();
        }
        internal Task<T> Enqueue<T>(Func<T> work, SynthesisPriority priority, CancellationToken token = default)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            int index = (int)priority;
            if (index < 0 || index >= queues.Length) throw new ArgumentOutOfRangeException(nameof(priority));
            var job = new Job<T>(work, token);
            lock (gate)
            {
                if (stopped) throw new ObjectDisposedException(nameof(NativeSynthesisQueue));
                if (job.Cancelled) { job.Cancel(); return job.Completion.Task; }
                foreach (var queue in queues)
                {
                    int count = queue.Count;
                    for (int i = 0; i < count; i++)
                    {
                        var old = queue.Dequeue();
                        if (old.Cancelled) { pending--; old.Cancel(); } else queue.Enqueue(old);
                    }
                }
                if (pending >= capacity)
                {
                    int victim = queues.Length - 1;
                    while (victim > index && queues[victim].Count == 0) victim--;
                    if (victim <= index) { job.Cancel(); return job.Completion.Task; }
                    queues[victim].Dequeue().Cancel(); pending--;
                }
                queues[index].Enqueue(job); pending++;
                Monitor.Pulse(gate);
            }
            return job.Completion.Task;
        }
        private void Loop()
        {
            while (true)
            {
                Job? job = null;
                lock (gate)
                {
                    while (!stopped && pending == 0) Monitor.Wait(gate);
                    if (stopped) return;
                    foreach (var queue in queues)
                    {
                        if (queue.Count == 0) continue;
                        job = queue.Dequeue(); pending--; break;
                    }
                    active = job;
                }
                try { job?.Run(); }
                finally { lock (gate) active = null; }
            }
        }
        public void Dispose()
        {
            lock (gate)
            {
                stopped = true;
                foreach (var queue in queues) while (queue.Count != 0) queue.Dequeue().Cancel();
                pending = 0;
                active?.Cancel();
                Monitor.PulseAll(gate);
            }
            // Never interrupt a native synthesis. Wait for it to return before releasing models.
            if (Thread.CurrentThread != worker) worker.Join();
        }
    }
}
