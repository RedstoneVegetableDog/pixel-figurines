using System;
using System.Collections.Generic;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 托盘立绘的**按需解码**。
    ///
    /// 历史：0.8.0-beta 的托盘图是原尺寸（1254×1254 / 1024×1536 …），
    /// 而正式版框架的 `ModLoader` 会把 `Textures\` 下每张 PNG 在启动时全部解码成
    /// RGBA32 不压缩纹理（98 张就吃过 +600 MB 的亏），所以当年把托盘图放在 `Tray\`
    /// 目录、用的时候再读盘，并因此声明 `files` 能力。
    ///
    /// 1.2.9 起：托盘图统一缩到 256×256，打包进 DLL 内嵌的 art.bin（见 <see cref="ArtPack"/>），
    /// 按需取字节解码，缓存少量贴图 —— 不读本机文件，不需要 `files` 能力。
    ///
    /// 目录（打包前的源素材，发布包里不再带）：
    /// ```
    /// 手办MOD\资源  ← tools\pack_art.ps1 读这里的 Tray 素材
    /// ```
    /// 运行时 key 仍是 `figurine_tray_<短id>` / `figurine_tray_<短id>_fakeN`。
    /// </summary>
    internal static class TrayArt
    {
        private const int CacheSize = 3;

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly List<string> _order = new List<string>();
        private static readonly HashSet<string> _missingLogged = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>取托盘图；没有这张资源返回 null（调用方自己决定回落到什么）。</summary>
        public static Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            Sprite cached;
            if (_cache.TryGetValue(key, out cached) && cached != null)
            {
                Touch(key);
                return cached;
            }

            var sp = Load(key);
            if (sp == null) return null;

            _cache[key] = sp;
            if (!_order.Contains(key)) _order.Add(key);
            Trim(key);
            return sp;
        }

        /// <summary>资源是否在（不解码）。</summary>
        public static bool Exists(string key)
        {
            return ArtPack.Has(key);
        }

        /// <summary>内嵌立绘总数（自检用）。</summary>
        public static int FileCount()
        {
            return ArtPack.Count;
        }

        /// <summary>内嵌赝品立绘数量（自检用）。</summary>
        public static int FakeFileCount()
        {
            return ArtPack.FakeCount;
        }

        public static void Clear()
        {
            foreach (var kv in _cache) DestroySprite(kv.Value);
            _cache.Clear();
            _order.Clear();
        }

        // ───────────────────────── 内部 ─────────────────────────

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
                    DestroySprite(sp);
                }
            }
        }

        private static void DestroySprite(Sprite sp)
        {
            try
            {
                if (sp == null) return;
                var tex = sp.texture;
                UnityEngine.Object.Destroy(sp);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            catch (System.Exception __ex) { Safe.Warn("TrayArt.cs:Destroy", __ex); }
        }

        private static Sprite Load(string key)
        {
            try
            {
                var bytes = ArtPack.GetBytes(key);
                if (bytes == null)
                {
                    if (_missingLogged.Add(key))
                        Debug.LogWarning(FigurineMod.LogTag + "托盘图缺失：" + key);
                    return null;
                }

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    Debug.LogWarning(FigurineMod.LogTag + "托盘图解码失败：" + key);
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Bilinear;   // 立绘是彩绘；256 缩图放大到镜片尺寸时双线性更顺眼
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply(false, false);

                var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                Debug.Log(FigurineMod.LogTag + $"托盘图按需加载 {key} {tex.width}×{tex.height}（缓存 {_cache.Count + 1} 张）");
                return sp;
            }
            catch (Exception e)
            {
                Debug.LogWarning(FigurineMod.LogTag + "托盘图加载异常：" + key + " " + e.GetType().Name + ": " + e.Message);
                return null;
            }
        }
    }
}
