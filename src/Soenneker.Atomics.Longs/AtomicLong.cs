using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Soenneker.Atomics.Longs;

/// <summary>
/// A lightweight, allocation-free atomic <see cref="long"/> backed by <see cref="Volatile"/> and
/// <see cref="Interlocked"/> operations.
/// <para/>
/// Intended for use as a private field / inline synchronization primitive. Because this is a mutable
/// <see langword="struct"/>, avoid copying it (e.g., returning it from properties or storing it in collections
/// where it may be copied by value).
/// </summary>
[DebuggerDisplay("{Value}")]
public struct AtomicLong
{
    private long _value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AtomicLong(long initialValue = 0) => _value = initialValue;

    /// <summary>
    /// Gets or sets the current value.
    /// </summary>
    public long Value
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly get => Volatile.Read(in _value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => Interlocked.Exchange(ref _value, value);
    }

    /// <summary>
    /// Reads the current value using acquire semantics.
    /// </summary>
    /// <returns>The current value observed with acquire memory-ordering semantics.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly long Read() => Volatile.Read(in _value);

    /// <summary>
    /// Writes the value atomically.
    /// </summary>
    /// <param name="value">Replacement value to store atomically.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(long value) => Interlocked.Exchange(ref _value, value);

    /// <summary>
    /// Atomically replaces the current value with <paramref name="value"/> and returns the previous value.
    /// </summary>
    /// <param name="value">Replacement value to store atomically.</param>
    /// <returns>The value that was stored before the atomic update.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Exchange(long value) => Interlocked.Exchange(ref _value, value);

    /// <summary>
    /// Atomically sets the value to <paramref name="value"/> if the current value equals <paramref name="comparand"/>.
    /// Returns the original value.
    /// </summary>
    /// <param name="value">Replacement value stored only when the expected value matches.</param>
    /// <param name="comparand">Expected current value required for the atomic replacement.</param>
    /// <returns>The value observed before the compare-and-exchange attempt.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long CompareExchange(long value, long comparand) =>
        Interlocked.CompareExchange(ref _value, value, comparand);

    /// <summary>
    /// Attempts to set the value to <paramref name="value"/> if the current value equals <paramref name="comparand"/>.
    /// </summary>
    /// <param name="value">Replacement value stored only when the expected value matches.</param>
    /// <param name="comparand">Expected current value required for the atomic replacement.</param>
    /// <returns>true if the requested update was applied; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryCompareExchange(long value, long comparand) =>
        Interlocked.CompareExchange(ref _value, value, comparand) == comparand;

    /// <summary>
    /// Atomically increments the value and returns the incremented value.
    /// </summary>
    /// <returns>The incremented value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Increment() => Interlocked.Increment(ref _value);

    /// <summary>
    /// Atomically decrements the value and returns the decremented value.
    /// </summary>
    /// <returns>The decremented value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Decrement() => Interlocked.Decrement(ref _value);

    /// <summary>
    /// Atomically adds <paramref name="delta"/> and returns the resulting value.
    /// </summary>
    /// <param name="delta">Amount to add atomically.</param>
    /// <returns>The resulting value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Add(long delta) => Interlocked.Add(ref _value, delta);

    // ---- Get-and (returns previous) ----

    /// <summary>
    /// Atomically increments the value and returns the previous value.
    /// </summary>
    /// <returns>The value that was stored before the atomic update.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long GetAndIncrement() => Interlocked.Increment(ref _value) - 1;

    /// <summary>
    /// Atomically decrements the value and returns the previous value.
    /// </summary>
    /// <returns>The value that was stored before the atomic update.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long GetAndDecrement() => Interlocked.Decrement(ref _value) + 1;

    /// <summary>
    /// Atomically adds <paramref name="delta"/> and returns the previous value.
    /// </summary>
    /// <param name="delta">Amount to add atomically.</param>
    /// <returns>The value that was stored before the atomic update.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long GetAndAdd(long delta) => Interlocked.Add(ref _value, delta) - delta;

    // ---- And-get (returns current) ----

    /// <summary>
    /// Atomically adds <paramref name="delta"/> and returns the resulting value.
    /// </summary>
    /// <param name="delta">Amount to add atomically.</param>
    /// <returns>The resulting value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long AddAndGet(long delta) => Interlocked.Add(ref _value, delta);

    /// <summary>
    /// Atomically increments the value and returns the resulting value.
    /// </summary>
    /// <returns>The resulting value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long IncrementAndGet() => Interlocked.Increment(ref _value);

    /// <summary>
    /// Atomically decrements the value and returns the resulting value.
    /// </summary>
    /// <returns>The resulting value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long DecrementAndGet() => Interlocked.Decrement(ref _value);

    // ---- Conditional set helpers ----

    /// <summary>
    /// Attempts to set the value to <paramref name="value"/> if it is greater than the current value.
    /// </summary>
    /// <param name="value">Candidate value stored only when it is greater than the current value.</param>
    /// <returns>true if the requested update was applied; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TrySetIfGreater(long value)
    {
        long current = Volatile.Read(ref _value);
        if (value <= current)
            return false;

        return Interlocked.CompareExchange(ref _value, value, current) == current;
    }

    /// <summary>
    /// Attempts to set the value to <paramref name="value"/> if it is less than the current value.
    /// </summary>
    /// <param name="value">Candidate value stored only when it is less than the current value.</param>
    /// <returns>true if the requested update was applied; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TrySetIfLess(long value)
    {
        long current = Volatile.Read(ref _value);
        if (value >= current)
            return false;

        return Interlocked.CompareExchange(ref _value, value, current) == current;
    }

    /// <summary>
    /// Sets the value to <paramref name="value"/> if it is greater than the current value, returning the effective value.
    /// </summary>
    /// <param name="value">Candidate value stored only when it is greater than the current value.</param>
    /// <returns>The effective value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long SetIfGreater(long value)
    {
        long current = Volatile.Read(ref _value);
        if (value <= current)
            return current;

        long observed = Interlocked.CompareExchange(ref _value, value, current);
        return observed == current ? value : RetryBound(value, observed, greater: true);
    }

    /// <summary>
    /// Sets the value to <paramref name="value"/> if it is less than the current value, returning the effective value.
    /// </summary>
    /// <param name="value">Candidate value stored only when it is less than the current value.</param>
    /// <returns>The effective value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long SetIfLess(long value)
    {
        long current = Volatile.Read(ref _value);
        if (value >= current)
            return current;

        long observed = Interlocked.CompareExchange(ref _value, value, current);
        return observed == current ? value : RetryBound(value, observed, greater: false);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private long RetryBound(long value, long observed, bool greater)
    {
        var spin = new SpinWait();
        while (greater ? value > observed : value < observed)
        {
            spin.SpinOnce();
            long current = Volatile.Read(ref _value);
            if (greater ? value <= current : value >= current)
                return current;

            observed = Interlocked.CompareExchange(ref _value, value, current);
            if (observed == current)
                return value;
        }

        return observed;
    }

    // ---- CAS-loop transforms ----

    /// <summary>
    /// Atomically applies <paramref name="update"/> in a CAS loop and returns the updated value.
    /// </summary>
    /// <param name="update">Function that computes a replacement value from the current value.</param>
    /// <returns>The updated value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Update(Func<long, long> update)
    {
        ArgumentNullException.ThrowIfNull(update);

        var spin = new SpinWait();
        bool retried = false;

        while (true)
        {
            long original = Volatile.Read(ref _value);
            long next = update(original);

            long prior = Interlocked.CompareExchange(ref _value, next, original);
            if (prior == original)
                return next;

            Backoff(ref spin, prior, retried);
            retried = true;
        }
    }

    /// <summary>
    /// Attempts to apply <paramref name="update"/> once. Returns <see langword="true"/> on success.
    /// </summary>
    /// <param name="update">Function that computes a replacement value from the current value.</param>
    /// <param name="original">Value observed before the attempted update.</param>
    /// <param name="updated">Value produced by the attempted update.</param>
    /// <returns>true if the requested update was applied; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryUpdate(Func<long, long> update, out long original, out long updated)
    {
        ArgumentNullException.ThrowIfNull(update);

        long current = Volatile.Read(ref _value);
        long next = update(current);
        original = current;
        updated = next;
        return Interlocked.CompareExchange(ref _value, next, current) == current;
    }

    /// <summary>
    /// Attempts one atomic update with caller-supplied state so the callback can be static.
    /// </summary>
    /// <typeparam name="TState">The state passed to the callback.</typeparam>
    /// <param name="state">State supplied to the callback.</param>
    /// <param name="update">Computes the proposed replacement exactly once.</param>
    /// <param name="original">The value read before invoking the callback.</param>
    /// <param name="updated">The proposed replacement, even if the exchange fails.</param>
    /// <returns>True if the replacement was published.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryUpdate<TState>(TState state, Func<long, TState, long> update, out long original, out long updated)
    {
        ArgumentNullException.ThrowIfNull(update);

        long current = Volatile.Read(ref _value);
        long next = update(current, state);
        original = current;
        updated = next;
        return Interlocked.CompareExchange(ref _value, next, current) == current;
    }

    /// <summary>
    /// Atomically combines the current value with <paramref name="x"/> using <paramref name="accumulator"/>
    /// in a CAS loop and returns the resulting value.
    /// </summary>
    /// <param name="x">Operand passed to the accumulator function.</param>
    /// <param name="accumulator">Function that combines the current value with the supplied operand.</param>
    /// <returns>The resulting value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Accumulate(long x, Func<long, long, long> accumulator)
    {
        ArgumentNullException.ThrowIfNull(accumulator);

        var spin = new SpinWait();
        bool retried = false;

        while (true)
        {
            long original = Volatile.Read(ref _value);
            long next = accumulator(original, x);

            long prior = Interlocked.CompareExchange(ref _value, next, original);
            if (prior == original)
                return next;

            Backoff(ref spin, prior, retried);
            retried = true;
        }
    }

    /// <summary>
    /// Atomically transforms the value using caller-supplied state, allowing a static callback without a closure allocation.
    /// </summary>
    /// <typeparam name="TState">The type of state supplied to the callback.</typeparam>
    /// <param name="state">State passed to each invocation.</param>
    /// <param name="update">A callback that may run multiple times when another writer wins a race.</param>
    /// <returns>The successfully published value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Update<TState>(TState state, Func<long, TState, long> update)
    {
        ArgumentNullException.ThrowIfNull(update);
        var spin = new SpinWait();
        bool retried = false;
        while (true)
        {
            long original = Volatile.Read(ref _value);
            long next = update(original, state);
            long prior = Interlocked.CompareExchange(ref _value, next, original);
            if (prior == original)
                return next;

            Backoff(ref spin, prior, retried);
            retried = true;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Backoff(ref SpinWait spin, long observed, bool retried)
    {
        // Skip the delay for an isolated collision. Space out retries if the
        // value is still changing, then let SpinWait yield under sustained load.
        if (!retried && Volatile.Read(ref _value) == observed)
            return;

        if (!spin.NextSpinWillYield)
            Thread.SpinWait(128);

        spin.SpinOnce();
    }

    /// <summary>
    /// Returns a string representation of the current value.
    /// </summary>
    public override readonly string ToString() => Volatile.Read(in _value)
                                                 .ToString();
}
