// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Yuta.FfxMods.FpsUnlock.Tests;

/// <summary>The arrays the written bone and cloth histories let go of at a tick, reused by the next drawn frame.</summary>
public class SpareArraysTests {
    [Fact]
    public void A_parked_array_of_the_right_length_comes_back() {
        var spare = new SpareArrays<Matrix4x4>();
        var array = new Matrix4x4[40];
        spare.Park(0x1000, array);
        Assert.Same(array, spare.Take(0x1000, 40));
        Assert.Equal(0, spare.Count);
    }

    [Fact]
    public void Another_length_or_another_instance_gets_a_new_array() {
        var spare = new SpareArrays<Vector4>();
        var array = new Vector4[100];
        spare.Park(0x2000, array);
        Assert.NotSame(array, spare.Take(0x3000, 100));
        Vector4[] other = spare.Take(0x2000, 120);
        Assert.NotSame(array, other);
        Assert.Equal(120, other.Length);
        Assert.Equal(0, spare.Count);
    }

    [Fact]
    public void Instances_no_character_holds_are_dropped() {
        var spare = new SpareArrays<Matrix4x4>();
        spare.Park(1, new Matrix4x4[4]);
        spare.Park(2, new Matrix4x4[4]);
        spare.Park(3, new Matrix4x4[4]);
        spare.KeepOnly([2]);
        Assert.Equal(1, spare.Count);
        Assert.Equal(4, spare.Take(2, 4).Length);
    }

    /// <summary>
    ///     The written history's cycle: the tick drops the entry and parks its array, the drawn frame takes it back. After
    ///     the first frame that cycle allocates nothing (it allocated one array per instance per tick before).
    /// </summary>
    [Fact]
    public void The_tick_and_draw_cycle_allocates_nothing_once_warm() {
        var written = new Dictionary<nint, Matrix4x4[]>();
        var spare = new SpareArrays<Matrix4x4>();
        var seen = new HashSet<nint>();
        nint[] instances = [0x10, 0x20, 0x30, 0x40, 0x50, 0x60];
        void Cycle() {
            // The tick (PushBones): each instance's entry leaves the written history.
            foreach (nint inst in instances) {
                if (written.Remove(inst, out Matrix4x4[]? old)) spare.Park(inst, old);
            }
            // The drawn frame (WriteInstanceBones): each instance is written again.
            seen.Clear();
            foreach (nint inst in instances) {
                seen.Add(inst);
                if (!written.TryGetValue(inst, out Matrix4x4[]? array) || array.Length != 64) written[inst] = spare.Take(inst, 64);
            }
            if (spare.Count > seen.Count) spare.KeepOnly(seen);
        }
        for (int i = 0; i < 3; i++) Cycle();
        long allocated = long.MaxValue;
        // The runtime now and then puts a few KB on a thread by itself: the first clean window counts.
        for (int window = 0; window < 5 && allocated != 0; window++) {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Cycle();
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Assert.Equal(0, allocated);
    }
}
