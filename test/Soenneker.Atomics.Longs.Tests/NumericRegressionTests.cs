using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Atomics.Longs.Tests;

public sealed class NumericRegressionTests
{
    [Test]
    public async ValueTask Repeated_collisions_recompute_from_the_latest_value(CancellationToken cancellationToken)
    {
        var holder = new Holder();
        int calls = 0;

        long result = holder.Value.Accumulate(5, (current, delta) =>
        {
            if (++calls <= 4)
                holder.Value.Increment();

            return current + delta;
        });

        await Assert.That(calls).IsEqualTo(5);
        await Assert.That(result).IsEqualTo((long)9);
        await Assert.That(holder.Value.Read()).IsEqualTo(result);
    }

    [Test]
    public async ValueTask Updates_and_accumulations_preserve_concurrent_writes(CancellationToken cancellationToken)
    {
        var holder = new Holder();
        Parallel.For(0, 8, _ =>
        {
            for (int i = 0; i < 10000; i++)
            {
                holder.Value.Update(static x => x + 1);
                holder.Value.Accumulate(2, static (x, y) => x + y);
                holder.Value.Update(3, static (x, state) => x + state);
            }
        });
        await Assert.That(holder.Value.Read()).IsEqualTo((long)480000);
    }

    [Test]
    public async ValueTask A_failed_exchange_retries_with_the_observed_value(CancellationToken cancellationToken)
    {
        var holder = new Holder();
        int calls = 0;
        long result = holder.Value.Update(2, (original, state) =>
        {
            if (Interlocked.Increment(ref calls) == 1)
                holder.Value.Write(10);
            return original + state;
        });
        await Assert.That(result).IsEqualTo((long)12);
        await Assert.That(calls).IsEqualTo(2);
    }

    [Test]
    public async ValueTask Concurrent_conditional_updates_converge_on_extremes(CancellationToken cancellationToken)
    {
        var holder = new Holder();
        Parallel.For(0, 10000, i => holder.Value.SetIfGreater(i));
        await Assert.That(holder.Value.Read()).IsEqualTo((long)9999);
        Parallel.For(0, 10000, i => holder.Value.SetIfLess(-i));
        await Assert.That(holder.Value.Read()).IsEqualTo((long)(-9999));
        await Assert.That(() => holder.Value.Update(1, (Func<long, int, long>)null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task TryUpdate_uses_state_once_and_reports_a_lost_race()
    {
        var holder = new Holder();
        bool won = holder.Value.TryUpdate(3, static (x, delta) => x + delta, out long original, out long updated);
        await Assert.That(won).IsTrue();
        await Assert.That(original).IsEqualTo(0L);
        await Assert.That(updated).IsEqualTo(3L);

        won = holder.Value.TryUpdate(holder, static (x, state) =>
        {
            state.Value.Increment();
            return x + 10;
        }, out original, out updated);
        await Assert.That(won).IsFalse();
        await Assert.That(original).IsEqualTo(3L);
        await Assert.That(updated).IsEqualTo(13L);
        await Assert.That(holder.Value.Read()).IsEqualTo(4L);
    }

    [Test]
    public async Task Aliased_outputs_do_not_change_the_compare_exchange_operand()
    {
        var value = new AtomicLong(5);
        bool won = value.TryUpdate(static x => x + 1, out long result, out result);
        await Assert.That(won).IsTrue();
        await Assert.That(result).IsEqualTo(6L);
        await Assert.That(value.Read()).IsEqualTo(6L);
    }

    private sealed class Holder
    {
        public AtomicLong Value = new();
    }
}
