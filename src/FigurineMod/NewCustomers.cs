using System;
using System.Collections.Generic;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 新增的 5 位模组顾客（基础版）：
    /// 阿琳 / 陈西 / 伊莎贝拉 / 藤原雪子 / 韦心。
    ///
    /// 机制与米拉/白鹭/雀儿统一：
    ///   · 到店方向由 CustomerScheduler 掷 45% 买 / 45% 卖 / 10% 买卖都做
    ///   · 买侧 3000 预算，收三 IP 全部手办（ART / LUXURY）
    ///   · 卖侧 2~6 件，每件 9% 赃物、30% 真身赝品、25% 标签错标
    ///   · 30% 概率要求「种类多样」
    ///   · 收赃物/赝品/同款重复时拒收
    ///
    /// 基础版：立绘、完整基础对话池、统一买卖机制；专属剧情/任务以后再加。
    /// </summary>
    internal static class NewCustomers
    {
        public const string ArleneId = "figurine_arlene";
        public const string ChenXiId = "figurine_chenxi";
        public const string IsabellaId = "figurine_isabella";
        public const string YukikoId = "figurine_yukiko";
        public const string WeiXinId = "figurine_weixin";

        public static readonly string[] Ids =
        {
            ArleneId, ChenXiId, IsabellaId, YukikoId, WeiXinId
        };

        private static readonly Dictionary<string, string> Prefixes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { ArleneId, "arlene" },
            { ChenXiId, "chenxi" },
            { IsabellaId, "isabella" },
            { YukikoId, "yukiko" },
            { WeiXinId, "weixin" },
        };

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { ArleneId, "阿琳" },
            { ChenXiId, "陈西" },
            { IsabellaId, "伊莎贝拉" },
            { YukikoId, "藤原雪子" },
            { WeiXinId, "韦心" },
        };

        public static bool IsNew(string id)
        {
            return id != null && Prefixes.ContainsKey(id);
        }

        public static bool IsNewPrefix(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return false;
            foreach (var p in Prefixes.Values) if (p == prefix) return true;
            return false;
        }

        /// <summary>这个 Sprite key 是不是新增顾客的立绘（cust_arlene_1 等）。</summary>
        public static bool IsNewPortraitKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            foreach (var p in Prefixes.Values)
                if (key.StartsWith("cust_" + p + "_", StringComparison.Ordinal)) return true;
            return false;
        }

        public static string PrefixOf(string id)
        {
            return id != null && Prefixes.TryGetValue(id, out var p) ? p : null;
        }

        public static string NameOf(string id)
        {
            return id != null && Names.TryGetValue(id, out var n) ? n : id;
        }

        public static void TrySchedule(string id, StoreClient.ClientIntent? forced = null)
        {
            try
            {
                if (!IsNew(id)) return;
                var mgr = PlayerStore.Instance != null ? PlayerStore.Instance.storeClientManager : null;
                if (mgr == null) return;

                var intent = forced ?? CustomerScheduler.RollIntent();
                var c = new StoreClient();
                c.identifier = id;
                c.displayName = NameOf(id);
                c.realName = c.displayName;
                c.dismissable = true;
                c.isBargainAvailable = true;
                c.tag = new List<string>();
                c.clientFaction = StoreClient.FACTION_TOURIST;
                c.clientIntent = intent;
                c.clientCash = 3000;
                c.useClientBudget = false;

                bool buySide = intent == StoreClient.ClientIntent.BUY || intent == StoreClient.ClientIntent.SELLNBUY;
                bool sellSide = intent == StoreClient.ClientIntent.SELL || intent == StoreClient.ClientIntent.SELLNBUY;
                if (buySide)
                {
                    try { c.SetBudget(3000); c.clientCash = 3000; } catch (System.Exception __ex) { Safe.Warn("NewCustomers.Budget", __ex); }
                }

                c.clientBuyingTagList = new List<string> { "ART", "LUXURY_ITEM" };
                c.clientBuyingIdList = new List<string>();
                foreach (var d in Defs.All()) c.clientBuyingIdList.Add(d.Id);
                c.clientBlackTagList = new List<string> { "STOLEN_TAG" };
                c.clientBlackIdList = new List<string>();

                // 统一：所有顾客都有 30% 概率要求种类多样
                if (UnityEngine.Random.value < 0.30f)
                {
                    try { c.SetVariety(); } catch (System.Exception __ex) { Safe.Warn("NewCustomers.Variety", __ex); }
                }

                CustomerSprites.Setup(c, id);

                try { c.AddBasicDialog(); } catch (System.Exception __ex) { Safe.Warn("NewCustomers.BasicDialog", __ex); }
                try { BargainLines.ApplyFor(id); } catch (System.Exception __ex) { Safe.Warn("NewCustomers.Bargain", __ex); }

                int mode = intent == StoreClient.ClientIntent.SELL ? CustomerVoice.ModeSell
                         : intent == StoreClient.ClientIntent.SELLNBUY ? CustomerVoice.ModeBoth
                         : CustomerVoice.ModeBuy;
                string open = buySide
                    ? NameOf(id) + "：这批手办，我能看看吗？"
                    : NameOf(id) + "：我带了几件东西，你收吗？";
                CustomerVoice.Apply(c, id, c.displayName, mode, open, "成交。", "下次见。");

                if (sellSide) CustomerSellers.ArmWares(id, true);   // 统一 9% 赃物

                try { ModHelper.SetClientSource(c, "figurine.gs"); } catch (System.Exception __ex) { Safe.Warn("NewCustomers.Source", __ex); }
                try { mgr.AddNextClient(c); } catch (System.Exception __ex) { Safe.Warn("NewCustomers.AddNext", __ex); }
                Debug.Log(FigurineMod.LogTag + c.displayName + " 已到店（"
                    + (mode == CustomerVoice.ModeBoth ? "买卖都做" : mode == CustomerVoice.ModeSell ? "卖方" : "买方")
                    + "，3000）");
            }
            catch (Exception e) { Debug.LogError(FigurineMod.LogTag + "新顾客入队失败：" + e.GetType().Name + " | " + e.Message); }
        }
    }
}
