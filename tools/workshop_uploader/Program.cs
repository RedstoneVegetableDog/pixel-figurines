using System;
using System.IO;
using System.Text;
using System.Threading;
using Steamworks;

namespace WorkshopUploader
{
    /// <summary>
    /// 用当前正在运行的 Steam 客户端会话（不需要密码）把本地文件夹更新到已有工坊条目。
    /// 用法：
    ///   WorkshopUploader.exe &lt;内容文件夹&gt; &lt;描述文件.txt&gt; &lt;标题&gt; [更新说明]
    /// 依赖：同目录 steam_appid.txt = 4348910，steam_api64.dll。
    /// </summary>
    internal static class Program
    {
        private const uint AppId = 4348910;
        private const ulong PublishedFileId = 3833497202;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 1 && args[0] == "--check")
            {
                if (!SteamAPI.Init()) { Console.Error.WriteLine("[steam] init failed"); return 3; }
                try
                {
                    Console.WriteLine("[steam] user=" + SteamUser.GetSteamID().m_SteamID);
                    Console.WriteLine("[steam] appowner=" + SteamApps.GetAppOwner().m_SteamID);
                    Console.WriteLine("[steam] app=" + SteamUtils.GetAppID().m_AppId);
                    return 0;
                }
                finally { SteamAPI.Shutdown(); }
            }
            if (args.Length < 3)
            {
                Console.Error.WriteLine("usage: WorkshopUploader <contentDir> <descriptionFile> <title> [changeNote]");
                return 2;
            }

            string contentDir = Path.GetFullPath(args[0]);
            string descFile = Path.GetFullPath(args[1]);
            string title = args[2];
            string changeNote = args.Length > 3 ? args[3] : "update";

            if (!Directory.Exists(contentDir)) { Console.Error.WriteLine("content dir not found: " + contentDir); return 2; }
            if (!File.Exists(descFile)) { Console.Error.WriteLine("description file not found: " + descFile); return 2; }
            string description = File.ReadAllText(descFile);

            Console.WriteLine("[steam] init...");
            if (!SteamAPI.Init())
            {
                Console.Error.WriteLine("[steam] SteamAPI.Init() failed. 请确认 Steam 客户端已登录，且本机拥有 App " + AppId + "。");
                return 3;
            }

            try
            {
                var app = new AppId_t(AppId);
                var item = new PublishedFileId_t(PublishedFileId);
                UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(app, item);
                if (handle == UGCUpdateHandle_t.Invalid)
                {
                    Console.Error.WriteLine("[steam] StartItemUpdate failed (item not owned by this account?)");
                    return 4;
                }

                SteamUGC.SetItemTitle(handle, title);
                SteamUGC.SetItemContent(handle, contentDir);
                SteamUGC.SetItemDescription(handle, description);

                Console.WriteLine("[steam] submitting " + contentDir);
                SteamAPICall_t call = SteamUGC.SubmitItemUpdate(handle, changeNote);

                bool done = false;
                EResult result = EResult.k_EResultNone;
                bool legal = false;
                var cr = CallResult<SubmitItemUpdateResult_t>.Create((r, io) =>
                {
                    result = r.m_eResult;
                    legal = r.m_bUserNeedsToAcceptWorkshopLegalAgreement;
                    done = true;
                });
                cr.Set(call);

                var started = DateTime.UtcNow;
                ulong lastPrint = ulong.MaxValue;
                while (!done && (DateTime.UtcNow - started).TotalMinutes < 90)
                {
                    SteamAPI.RunCallbacks();
                    ulong processed, total;
                    var status = SteamUGC.GetItemUpdateProgress(handle, out processed, out total);
                    if (total > 0)
                    {
                        ulong pct = processed * 100 / total;
                        if (pct != lastPrint && pct % 5 == 0)
                        {
                            Console.WriteLine("[steam] " + pct + "% (" + processed + "/" + total + ")");
                            lastPrint = pct;
                        }
                    }
                    Thread.Sleep(200);
                }

                SteamAPI.RunCallbacks();
                if (!done) { Console.Error.WriteLine("[steam] timed out"); return 5; }
                if (legal) Console.Error.WriteLine("[steam] 需要在 Steam 里接受创意工坊法律协议后重新上传。");
                Console.WriteLine("[steam] result: " + result + " legal=" + legal);
                return result == EResult.k_EResultOK ? 0 : 6;
            }
            finally
            {
                SteamAPI.Shutdown();
            }
        }
    }
}
