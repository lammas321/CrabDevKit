using BepInEx.IL2CPP.Hook.Allocator;
using HarmonyLib;
using System;
using static BepInEx.IL2CPP.Hook.Allocator.WindowsPageAllocator;
using static CrabDevPreloader.CrabDevPreloader;

namespace CrabDevPreloader.Patches;

internal static class PageAllocatorPatches
{
    private const int MaxTrampolineDistance = 1 << 30;


    internal static void Init()
    {
        Logger.LogInfo("Applying Harmony patches for PageAllocator...");

        Harmony harmony = new(MyPluginInfo.PLUGIN_NAME);
        harmony.PatchAll(typeof(PageAllocatorPatches));
    }


    [HarmonyPatch(typeof(WindowsPageAllocator), nameof(WindowsPageAllocator.AllocateChunk))]
    [HarmonyPrefix]
    private static bool AllocateChunkPrefix(nint hint, ref nint __result)
    {
        if (!TryReserveAbove(hint, out __result) && !TryReserveBelow(hint, out __result))
            throw new PageAllocatorException($"No free memory within 1 GB of 0x{(long)hint:X}");

        return false;
    }

    private static bool TryReserveAbove(nint hint, out nint chunk)
    {
        chunk = RoundUp(hint, PageAllocator.ALLOCATION_UNIT);
        while (chunk - hint <= MaxTrampolineDistance && WinApi.VirtualQuery(chunk, out WinApi.MEMORY_BASIC_INFORMATION region) != 0)
        {
            if (region.State != WinApi.PageState.MEM_FREE)
                chunk = RoundUp(region.BaseAddress + region.RegionSize, PageAllocator.ALLOCATION_UNIT);
            else if (TryReserve(chunk))
                return true;
            else
                chunk += PageAllocator.ALLOCATION_UNIT;
        }

        return false;
    }

    private static bool TryReserveBelow(nint hint, out nint chunk)
    {
        chunk = RoundUp(hint, PageAllocator.ALLOCATION_UNIT) - PageAllocator.ALLOCATION_UNIT;
        while (hint - chunk <= MaxTrampolineDistance && WinApi.VirtualQuery(chunk, out WinApi.MEMORY_BASIC_INFORMATION region) != 0)
        {
            if (region.State != WinApi.PageState.MEM_FREE)
                chunk = RoundUp(region.AllocationBase, PageAllocator.ALLOCATION_UNIT) - PageAllocator.ALLOCATION_UNIT;
            else if (TryReserve(chunk))
                return true;
            else
                chunk -= PageAllocator.ALLOCATION_UNIT;
        }

        return false;
    }

    private static bool TryReserve(nint chunk)
        => WinApi.VirtualAlloc(chunk, PageAllocator.ALLOCATION_UNIT, WinApi.AllocationType.MEM_RESERVE, WinApi.ProtectConstant.PAGE_NOACCESS) != 0;


    [HarmonyPatch(typeof(PageAllocator), nameof(PageAllocator.IsInRelJmpRange))]
    [HarmonyPrefix]
    private static bool IsInRelJmpRangePrefix(nint src, nint dst, ref bool __result)
    {
        __result = Math.Abs(dst - src) <= MaxTrampolineDistance;
        return false;
    }
}