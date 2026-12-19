using System.Collections;
using ModManagerPlus;
using Steamworks;

// Local stand-ins: advance the actual production IEnumerator by hand. No Steam client or network.
namespace UnityEngine
{
    internal static class Time
    {
        public static float realtimeSinceStartup;
        public static float unscaledTime => realtimeSinceStartup;
    }
}
namespace SeaPower
{
    internal static class SteamManager { public static bool Initialized = true; }
}
namespace Steamworks
{
    internal enum EResult { k_EResultOK, Failed }
    internal record struct UGCQueryHandle_t(int Value) { public static UGCQueryHandle_t Invalid => default; }
    internal record struct SteamAPICall_t(int Value) { public static SteamAPICall_t Invalid => default; }
    internal record struct PublishedFileId_t(ulong m_PublishedFileId);
    internal record struct SteamUGCQueryCompleted_t(EResult m_eResult, uint m_unNumResultsReturned);
    internal record struct SteamUGCDetails_t(PublishedFileId_t m_nPublishedFileId, EResult m_eResult, bool m_bBanned, uint m_unNumChildren,
        string m_rgchTitle = "Test mod");

    internal sealed class CallResult<T> : IDisposable
    {
        public static Action<T, bool>? Callback;
        public static int Disposals;
        public static CallResult<T> Create(Action<T, bool> callback)
        {
            Callback = callback;
            return new CallResult<T>();
        }
        public void Set(SteamAPICall_t call) { }
        public void Cancel() => Callback = null;
        public void Dispose() { Disposals++; Callback = null; }
    }

    internal static partial class SteamUGC
    {
        public static int Releases;
        public static bool InvalidHandle, InvalidCall, RejectChildren;
        public static bool SetReturnChildren(UGCQueryHandle_t handle, bool enabled) => !RejectChildren;
        public static UGCQueryHandle_t CreateQueryUGCDetailsRequest(PublishedFileId_t[] ids, uint count) => new(InvalidHandle ? 0 : 7);
        public static SteamAPICall_t SendQueryUGCRequest(UGCQueryHandle_t handle) => new(InvalidCall ? 0 : 3);
        public static void ReleaseQueryUGCRequest(UGCQueryHandle_t handle)
        {
            if (handle.Value != 7) throw new InvalidOperationException("Releasing an unowned handle");
            Releases++;
        }
        public static bool GetQueryUGCResult(UGCQueryHandle_t handle, uint index, out SteamUGCDetails_t details)
        {
            details = new(new(42), EResult.k_EResultOK, false, 4);
            return true;
        }
        public static bool GetQueryUGCChildren(UGCQueryHandle_t handle, uint index, PublishedFileId_t[] children, uint count)
        {
            new PublishedFileId_t[] { new(42), new(9), new(9), new(0) }.CopyTo(children, 0);
            return true;
        }
    }
}

internal static class SteamQueryChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var scenario in new[] { "ok", "offline", "invalid handle", "children rejected", "invalid call",
            "timeout", "cancel", "dispose", "IO", "read throws", "wrong item", "no rows" })
        {
            SeaPower.SteamManager.Initialized = scenario != "offline";
            SteamUGC.Releases = CallResult<SteamUGCQueryCompleted_t>.Disposals = 0;
            SteamUGC.InvalidHandle = scenario == "invalid handle";
            SteamUGC.InvalidCall = scenario == "invalid call";
            SteamUGC.RejectChildren = scenario == "children rejected";
            UnityEngine.Time.realtimeSinceStartup = 0;
            var token = new WorkshopInfoRequest();
            var query = new SteamDetailsQuery();
            List<ulong>? result = null;
            IEnumerator request = query.RunItem(scenario == "wrong item" ? 43UL : 42UL,
                SteamDetailsQuery.RequireChildren, (handle, detail) =>
            {
                if (scenario == "read throws") throw new Exception("read");
                result = SteamDetailsQuery.ReadChildren(handle, detail);
            }, token);
            if (request.MoveNext())
            {
                var reply = CallResult<SteamUGCQueryCompleted_t>.Callback!;
                if (scenario == "timeout") UnityEngine.Time.realtimeSinceStartup = 16f;
                else if (scenario == "cancel") token.Cancel();
                else if (scenario == "dispose") ((IDisposable)request).Dispose();
                else reply(new(EResult.k_EResultOK, scenario == "no rows" ? 0u : 1u), scenario == "IO");
                check(!request.MoveNext(), "Steam request completes: " + scenario);
                reply(new(EResult.k_EResultOK, 1), false); // A late callback must not re-enter the reader.
            }
            bool ownsHandle = scenario != "invalid handle" && scenario != "offline";
            bool ownsCallback = ownsHandle && scenario != "children rejected";
            check(SteamUGC.Releases == (ownsHandle ? 1 : 0) && CallResult<SteamUGCQueryCompleted_t>.Disposals == (ownsCallback ? 1 : 0)
                && CallResult<SteamUGCQueryCompleted_t>.Callback == null, "Steam resources released exactly once: " + scenario);
            check(scenario == "ok" ? query.Succeeded && result!.SequenceEqual([9UL]) :
                !query.Succeeded && result == null && (scenario is "cancel" or "dispose" || query.Error.Length != 0),
                "Steam result and children: " + scenario);
        }
    }
}
