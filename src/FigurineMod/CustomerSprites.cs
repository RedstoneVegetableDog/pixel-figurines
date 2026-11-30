using System;
using System.Collections.Generic;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 顾客立绘。
    ///
    /// 按**本模组原来的到店随机逻辑**：
    ///   每次创建顾客时 UnityEngine.Random.Range(1, count + 1) 取一张，
    ///   米拉/白鹭/雀儿各 4 张，新 5 位各 1 张。
    /// 高清 UI 只显示这次已经选好的 key，不再二次随机。
    /// </summary>
    internal static class CustomerSprites
    {
        private static readonly Dictionary<string, string> PrefixById = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { CustomerMira.ClientId, "mila" },
            { CustomerSellers.BailuId, "bailu" },
            { CustomerSellers.QueerId, "queer" },
            { NewCustomers.ArleneId, "arlene" },
            { NewCustomers.ChenXiId, "chenxi" },
            { NewCustomers.IsabellaId, "isabella" },
            { NewCustomers.YukikoId, "yukiko" },
            { NewCustomers.WeiXinId, "weixin" },
        };

        private static readonly Dictionary<string, int> CountByPrefix = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "mila", 4 }, { "bailu", 4 }, { "queer", 4 },
            { "arlene", 1 }, { "chenxi", 1 }, { "isabella", 1 }, { "yukiko", 1 }, { "weixin", 1 },
        };

        public static string Prefix(string id)
        {
            return id != null && PrefixById.TryGetValue(id, out var p) ? p : null;
        }

        public static bool IsModCustomer(string id)
        {
            return id != null && PrefixById.ContainsKey(id);
        }

        /// <summary>
        /// 按本模组原来的到店随机逻辑，直接选一张高清立绘。
        /// </summary>
        public static void Setup(StoreClient c, string id)
        {
            if (c == null) return;
            string prefix = Prefix(id);
            if (string.IsNullOrEmpty(prefix)) return;
            int count = 1;
            CountByPrefix.TryGetValue(prefix, out count);
            int n = UnityEngine.Random.Range(1, Math.Max(1, count) + 1);
            string key = "cust_" + prefix + "_hi_" + n;

            if (!Inject(key))
            {
                // 极端情况：高清图缺失，退回原版随机池
                try { c.spriteName = SpriteDict.GetRandomLowerLevelSpriteName(); } catch { }
                return;
            }
            c.spriteName = key;
            c.possibleSprites = new List<string> { key };
        }

        private static bool Inject(string key)
        {
            try
            {
                var dict = SpriteDict.Instance != null ? SpriteDict.Instance.spriteDictionary : null;
                if (dict != null && dict.ContainsKey(key)) return true;
                var tex = LoadTexture(key);
                if (tex == null) return false;
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                sp.name = key;
                if (dict != null) dict[key] = sp;
                return true;
            }
            catch (System.Exception __ex) { Safe.Warn("CustomerSprites.Inject:" + key, __ex); return false; }
        }

        public static Texture2D LoadTexture(string key)
        {
            try
            {
                var mods = ModLoader.Mods;
                if (mods == null) return null;
                foreach (var m in mods)
                {
                    if (m == null || m.Manifest == null || m.Manifest.ID != "figurine.gs") continue;
                    if (m.Textures != null && m.Textures.TryGetValue(key, out var t) && t != null) return t;
                }
            }
            catch (System.Exception __ex) { Safe.Warn("CustomerSprites.Load:" + key, __ex); }
            return null;
        }
    }
}
