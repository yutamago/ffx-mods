// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace Yuta.FfxMods.FpsUnlock;

/// <summary>
///     The arrays a "written" history (the bones or the cloth the mod wrote into an instance between ticks) let go of at a
///     tick, kept per instance so that the next drawn frame writes into the same array instead of a new one.
/// </summary>
/// <remarks>
///     The written histories drop an instance's entry at every tick (the entry means "written since the last tick") and
///     add it again on the next drawn frame. Without this, that is one new array per character instance and per cloth
///     mesh at every tick, sized by its bone or vertex count: several MB/s with a few characters on screen.
/// </remarks>
internal sealed class SpareArrays<T> {
    private readonly Dictionary<nint, T[]> _spare = [];

    public int Count => _spare.Count;

    /// <summary>Keeps <paramref name="array"/>, which the history no longer holds, for the instance's next write.</summary>
    public void Park(nint key, T[] array) => _spare[key] = array;

    /// <summary>An array of exactly <paramref name="count"/>: the instance's kept one when its length matches, else a new one.</summary>
    public T[] Take(nint key, int count) =>
        _spare.Remove(key, out T[]? array) && array.Length == count ? array : new T[count];

    /// <summary>Drops the arrays of instances not in <paramref name="seen"/> (no character holds them any more).</summary>
    public void KeepOnly(HashSet<nint> seen) {
        // Removing during the enumeration is allowed for Dictionary (.NET Core 3.0+) and allocates nothing.
        foreach (nint key in _spare.Keys) {
            if (!seen.Contains(key)) _spare.Remove(key);
        }
    }

    public void Clear() => _spare.Clear();
}
