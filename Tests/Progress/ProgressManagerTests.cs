using System;
using System.Collections.Generic;
using System.Threading;
using Cave.Progress;
using NUnit.Framework;

namespace Test.Progress;

/// <summary>Tests for the <see cref="ProgressManager"/> class.</summary>
[TestFixture]
public class ProgressManagerTests
{
    #region Static Methods

    static bool ContainsItem(IProgress progress)
    {
        foreach (var item in ProgressManager.Items)
        {
            if (ReferenceEquals(item, progress)) return true;
        }
        return false;
    }

    static int CountItemsWithSourcePrefix(string prefix)
    {
        var count = 0;
        foreach (var item in ProgressManager.Items)
        {
            if ($"{item.Source}".StartsWith(prefix)) count++;
        }
        return count;
    }

    #endregion Static Methods

    #region Public Methods

    /// <summary>Tests creation of a progress item without firing the Updated event.</summary>
    [Test]
    public void CreateProgressDoesNotFireUpdated()
    {
        var fired = false;
        void Handler(object? sender, ProgressEventArgs e) => fired = true;
        ProgressManager.Updated += Handler;
        try
        {
            var progress = ProgressManager.CreateProgress(this);
            Assert.That(fired, Is.False);
            Assert.That(ContainsItem(progress), Is.True);
            progress.Complete();
        }
        finally
        {
            ProgressManager.Updated -= Handler;
        }
    }

    /// <summary>Tests update and completion events of a single progress.</summary>
    [Test]
    public void SingleProgressUpdateAndComplete()
    {
        var events = new List<ProgressEventArgs>();
        void Handler(object? sender, ProgressEventArgs e) { lock (events) events.Add(e); }
        ProgressManager.Updated += Handler;
        try
        {
            var progress = ProgressManager.CreateProgress(this);
            progress.Update(0.5f, "half");
            Assert.That(progress.Value, Is.EqualTo(0.5f));
            Assert.That(progress.Text, Is.EqualTo("half"));
            progress.Complete();
            Assert.That(progress.Completed, Is.True);
            Assert.That(progress.Value, Is.EqualTo(1f));
            Assert.That(events.Count, Is.EqualTo(2));
            Assert.That(ContainsItem(progress), Is.False);
        }
        finally
        {
            ProgressManager.Updated -= Handler;
        }
    }

    /// <summary>Tests monitoring of multiple concurrent processes until completion including progress and estimated remaining time.</summary>
    [Test]
    public void MultipleConcurrentProcessesWithEstimation()
    {
        const int ProcessCount = 8;
        const int Steps = 20;

        var syncRoot = new object();
        var lastValues = new Dictionary<int, float>();
        var completed = new Dictionary<int, bool>();
        var monotonicViolations = 0;
        var estimationErrors = 0;

        void Handler(object? sender, ProgressEventArgs e)
        {
            var p = e.Progress;
            lock (syncRoot)
            {
                float last;
                if (!lastValues.TryGetValue(p.Identifier, out last)) last = 0f;
                if (p.Value < last) monotonicViolations++;
                lastValues[p.Identifier] = p.Value;
                if (p.Completed) completed[p.Identifier] = true;
            }

            // estimated remaining time based on elapsed time and progress value
            if (p.Value > 0f && p.Value < 1f)
            {
                var elapsed = DateTime.UtcNow - p.Created.ToUniversalTime();
                var estimatedTotal = TimeSpan.FromTicks((long)(elapsed.Ticks / p.Value));
                var remaining = estimatedTotal - elapsed;
                if (remaining < TimeSpan.Zero) Interlocked.Increment(ref estimationErrors);
            }
        }

        ProgressManager.Updated += Handler;
        try
        {
            var identifiers = new int[ProcessCount];
            var threads = new Thread[ProcessCount];
            for (var n = 0; n < ProcessCount; n++)
            {
                var number = n;
                threads[n] = new Thread(() =>
                {
                    var progress = ProgressManager.CreateProgress($"process-{number}");
                    identifiers[number] = progress.Identifier;
                    for (var step = 1; step <= Steps; step++)
                    {
                        Thread.Sleep(5);
                        progress.Update(step / (float)Steps, $"process-{number} step {step}/{Steps}");
                    }
                    progress.Complete();
                });
                threads[n].Start();
            }
            foreach (var thread in threads) thread.Join();

            Assert.That(monotonicViolations, Is.EqualTo(0), "Progress values have to be monotonically increasing!");
            Assert.That(estimationErrors, Is.EqualTo(0), "Estimated remaining time has to be >= 0!");
            lock (syncRoot)
            {
                foreach (var id in identifiers)
                {
                    Assert.That(completed.ContainsKey(id), Is.True, $"Progress {id} has to complete!");
                    Assert.That(lastValues[id], Is.EqualTo(1f), $"Progress {id} has to end at 100%!");
                }
            }

            // completed items are removed from the manager
            Assert.That(CountItemsWithSourcePrefix("process-"), Is.EqualTo(0));
        }
        finally
        {
            ProgressManager.Updated -= Handler;
        }
    }

    /// <summary>Tests that items of concurrent processes are visible while running and removed after completion.</summary>
    [Test]
    public void ItemsReflectRunningProcesses()
    {
        const int ProcessCount = 4;
        var startedCount = 0;
        using var release = new ManualResetEvent(false);

        var threads = new Thread[ProcessCount];
        for (var n = 0; n < ProcessCount; n++)
        {
            var number = n;
            threads[n] = new Thread(() =>
            {
                var progress = ProgressManager.CreateProgress($"item-{number}");
                progress.Update(0.1f, "running");
                Interlocked.Increment(ref startedCount);
                release.WaitOne();
                progress.Complete();
            });
            threads[n].Start();
        }

        var watch = DateTime.UtcNow;
        while (Interlocked.CompareExchange(ref startedCount, 0, 0) < ProcessCount)
        {
            Assert.That(DateTime.UtcNow - watch, Is.LessThan(TimeSpan.FromSeconds(10)), "Timeout waiting for processes!");
            Thread.Sleep(1);
        }
        Assert.That(CountItemsWithSourcePrefix("item-"), Is.EqualTo(ProcessCount));

        release.Set();
        foreach (var thread in threads) thread.Join();
        Assert.That(CountItemsWithSourcePrefix("item-"), Is.EqualTo(0));
    }

    #endregion Public Methods
}

