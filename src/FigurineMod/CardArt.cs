using System;
using System.Collections.Generic;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 商店卡片的高清图**按需解码**。
    ///
    /// 历史：以前把 256×256 卡片图放 `Big\` 目录、用到再读盘，因此必须声明 `files` 能力；
    /// 1.2.9 起改成从 DLL 内嵌的 art.bin 取字节（见 <see cref="ArtPack"/>），
    /// 不碰本机文件，也不再需要 `files` 能力。
    ///
    /// 缓存：只缓不淘汰（曾经用 LRU 淘汰，结果商店一页十几张卡时会销毁仍在显示中的纹理，
    /// 卡片变成白块）。256×256 RGBA 一张约 256 KB。
    /// </summary>
    internal static class CardArt
    {
        /// <summary>缓存上限。276 张全载约 70 MB，正常浏览只会命中一小部分。</summary>
        private const int CacheSize = 160;

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly List<string> _order = new List<string>();
        private static readonly HashSet<string> _missing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>拿高清卡片图；没有这张资源返回 null（调用方自己回落小图）。</summary>
        public static Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            Sprite cached;
            if (_cache.TryGetValue(key, out cached) && cached != null) { Touch(key); return cached; }
            if (_missing.Contains(key)) return null;

            var sp = Load(key);
            if (sp == null) return null;

            _cache[key] = sp;
            if (!_order.Contains(key)) _order.Add(key);
            Trim(key);
            return sp;
        }

        public static int FileCount()
        {
            return ArtPack.Count;
        }

        // ───────────────────────── 内部 ─────────────────────────

        /// <summary>物品 id → 内嵌立绘 key（托盘图 key）。</summary>
        private static string TrayKeyOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id.StartsWith("figurine_tray_", StringComparison.Ordinal)) return id;
            if (!id.StartsWith("figurine_", StringComparison.Ordinal)) return null;
            string rest = id.Substring("figurine_".Length);
            if (rest.StartsWith("gs_", StringComparison.Ordinal)) rest = rest.Substring(3);
            return "figurine_tray_" + rest;
        }

        private static void Touch(string key)
        {
            int i = _order.IndexOf(key);
            if (i < 0) return;
            _order.RemoveAt(i);
            _order.Add(key);
        }

        private static void Trim(string keep)
        {
            while (_order.Count > CacheSize)
            {
                string victim = null;
                for (int i = 0; i < _order.Count; i++)
                {
                    if (_order[i] == keep) continue;
                    victim = _order[i];
                    break;
                }
                if (victim == null) return;
                _order.Remove(victim);

                Sprite sp;
                if (_cache.TryGetValue(victim, out sp))
                {
                    _cache.Remove(victim);
                    try
                    {
                        var tex = sp != null ? sp.texture : null;
                        if (sp != null) UnityEngine.Object.Destroy(sp);
                        if (tex != null) UnityEngine.Object.Destroy(tex);
                    }
                    catch (System.Exception __ex) { Safe.Warn("CardArt.cs:Trim", __ex); }
                }
            }
        }

        private static Sprite Load(string key)
        {
            try
            {
                // 优先用 Big\\ 原图（256×256，卡片构图），没有再用托盘图 key。
                var bytes = ArtPack.GetBytes(key);
                if (bytes == null) bytes = ArtPack.GetBytes(TrayKeyOf(key));
                if (bytes == null) { _missing.Add(key); return null; }

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(tex);
                    _missing.Add(key);
                    return null;
                }
                tex.filterMode = FilterMode.Bilinear;   // 彩绘，不要像素风锐化
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply(false, false);

                var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return sp;
            }
            catch (Exception e)
            {
                Debug.LogWarning(FigurineMod.LogTag + "卡片高清图解码失败：" + key + " " + e.GetType().Name);
                _missing.Add(key);
                return null;
            }
        }
    }
}
