using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// DLL 内嵌立绘（`art\` 目录下的单张 PNG，构建时作为 EmbeddedResource 打进程序集）。
    ///
    /// 为什么是单张 PNG：ModLoader 扫描器会把「未知格式 + 高熵」的内嵌资源记为
    /// opaque-resource 硬拦截，只有 PNG/JPEG 等白名单格式放过；同时它会把
    /// `System.IO.File` / `Directory` 之流记为 `files` 能力，声明了又没被开发者验证的
    /// 工坊模组会被安全策略拦。所以立绘既不读盘、也不打自定义包。
    ///
    /// 读取的是自己程序集里的资源流，按需取字节解码，纹理缓存由 CardArt / TrayArt 管。
    /// </summary>
    internal static class ArtPack
    {
        private const string Prefix = "FigurineMod.Art.";
        private const string Suffix = ".png";

        private static bool _loaded;
        private static HashSet<string> _keys;
        private static int _fakeCount;

        public static int Count
        {
            get { EnsureLoaded(); return _keys != null ? _keys.Count : 0; }
        }

        public static int FakeCount
        {
            get { EnsureLoaded(); return _fakeCount; }
        }

        public static bool Has(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            EnsureLoaded();
            return _keys != null && _keys.Contains(key);
        }

        /// <summary>取一张 PNG 的字节；没有返回 null。</summary>
        public static byte[] GetBytes(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureLoaded();
            if (_keys == null || !_keys.Contains(key)) return null;
            try
            {
                var asm = typeof(ArtPack).Assembly;
                using (var stream = asm.GetManifestResourceStream(Prefix + key + Suffix))
                {
                    if (stream == null) return null;
                    var bytes = new byte[stream.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = stream.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    return read == bytes.Length ? bytes : null;
                }
            }
            catch (Exception ex)
            {
                Safe.Warn("ArtPack.GetBytes", ex);
                return null;
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                var asm = typeof(ArtPack).Assembly;
                var names = asm.GetManifestResourceNames();
                var set = new HashSet<string>(StringComparer.Ordinal);
                int fakes = 0;
                foreach (var n in names)
                {
                    if (n == null || !n.StartsWith(Prefix, StringComparison.Ordinal) || !n.EndsWith(Suffix, StringComparison.Ordinal)) continue;
                    string key = n.Substring(Prefix.Length, n.Length - Prefix.Length - Suffix.Length);
                    set.Add(key);
                    if (key.IndexOf("_fake", StringComparison.Ordinal) >= 0) fakes++;
                }
                _keys = set;
                _fakeCount = fakes;
                Debug.Log(FigurineMod.LogTag + "内嵌立绘已登记：" + set.Count + " 张（赝品 " + fakes + "）");
            }
            catch (Exception ex)
            {
                Safe.Warn("ArtPack.Load", ex);
            }
        }
    }
}
