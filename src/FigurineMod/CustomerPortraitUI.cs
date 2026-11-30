using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FigurinePort
{
    /// <summary>
    /// A 版：保留原版顾客逻辑、对话与买卖，只把 8 位模组顾客的立绘换成高分辨率自定义 UI。
    ///
    /// 随机按本模组原逻辑：每次创建顾客时 Random.Range(1, count + 1) 选一张高清图。
    /// 17 张高清图（米拉/白鹭/雀儿各 4 + 新 5 位各 1）都有独立的 scale/offset/layer 配置。
    /// </summary>
    internal static class CustomerPortraitUI
    {
        public const float DefaultScale = 1.5f;
        public const float DefaultOffsetX = 0f;
        public const float DefaultOffsetY = -0.35f;
        public const float DefaultLayerOffset = -1f;

        /// <summary>1.2.9 起配置存进存档 ModData（ModHelper），不再写模组目录里的 txt，避免 files 能力。
        /// 1.2.10 换 key：忽略 1.2.9 那次错误写出的 1.5 倍默认值，回到作者调好的内置参数。</summary>
        private const string ConfigKey = "customerPortrait.v2.ini";

        public sealed class PortraitSettings
        {
            public float Scale = DefaultScale;
            public float OffsetX = DefaultOffsetX;
            public float OffsetY = DefaultOffsetY;
            public float LayerOffset = DefaultLayerOffset;
            public bool Locked;
            public bool PositionLocked;
        }

        public static readonly string[] Keys =
        {
            "cust_mila_hi_1", "cust_mila_hi_2", "cust_mila_hi_3", "cust_mila_hi_4",
            "cust_bailu_hi_1", "cust_bailu_hi_2", "cust_bailu_hi_3", "cust_bailu_hi_4",
            "cust_queer_hi_1", "cust_queer_hi_2", "cust_queer_hi_3", "cust_queer_hi_4",
            "cust_arlene_hi_1", "cust_chenxi_hi_1", "cust_isabella_hi_1", "cust_yukiko_hi_1", "cust_weixin_hi_1",
        };

        private static readonly Dictionary<string, PortraitSettings> _settings = new Dictionary<string, PortraitSettings>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly int SolidBlendId = Shader.PropertyToID("_SolidBlend");
        private static readonly int SolidColorId = Shader.PropertyToID("_SolidColor");

        private static SpriteRenderer _high;
        private static Material _highMaterial;
        private static MaterialPropertyBlock _mpb;
        private static Sprite _currentSprite;
        private static string _currentKey;
        private static string _currentCid;
        private static SpriteRenderer _original;
        private static bool _originalWasEnabled;
        private static bool _shown;
        private static string _previewKey;

        public static void SetPreview(string key)
        {
            _previewKey = string.IsNullOrEmpty(key) ? null : key;
        }

        /// <summary>当前顾客实际使用的 key（避开临时预览）。</summary>
        public static string GetCurrentKey()
        {
            try
            {
                var store = PlayerStore.Instance;
                var cur = store != null ? store.currentClientInstance : null;
                var bp = cur != null ? cur.GetClientBlueprint() : null;
                if (bp == null) return null;
                string key = bp.spriteName;
                if (string.IsNullOrEmpty(key)) key = bp.GetSprite();
                return key;
            }
            catch { return null; }
        }

        /// <summary>把选中的立绘真正写给当前顾客，关闭面板后不会切回去。</summary>
        public static void CommitCurrent(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            try
            {
                var store = PlayerStore.Instance;
                var cur = store != null ? store.currentClientInstance : null;
                var bp = cur != null ? cur.GetClientBlueprint() : null;
                if (bp == null) return;
                bp.spriteName = key;
                bp.possibleSprites = new System.Collections.Generic.List<string> { key };
                Debug.Log(FigurineMod.LogTag + "当前顾客立绘切换为：" + key);
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.CommitCurrent", e); }
        }
        private static bool _configLoaded;

        public static PortraitSettings GetSettings(string key)
        {
            if (!_configLoaded) LoadConfig();
            PortraitSettings s;
            if (!_settings.TryGetValue(key, out s) || s == null)
            {
                s = new PortraitSettings();
                ApplyTunedDefaults(s, key);
                _settings[key] = s;
            }
            return s;
        }

        /// <summary>
        /// 作者原本用 CustomerPortrait.txt 调好的逐张参数（scale/offset/layer/locked）。
        /// 1.2.9 把配置搬进 ModData 后旧 txt 不读了，这里把原值写成内置默认，保证观感不变。
        /// </summary>
        private static void ApplyTunedDefaults(PortraitSettings s, string key)
        {
            s.Scale = DefaultScale;
            s.OffsetX = DefaultOffsetX;
            s.OffsetY = DefaultOffsetY;
            s.LayerOffset = DefaultLayerOffset;
            s.Locked = false;
            s.PositionLocked = false;
            switch (key)
            {
                case "cust_mila_hi_1":
                case "cust_mila_hi_2":
                    s.Scale = 0.16f; s.OffsetY = 4.1f; s.LayerOffset = -1f; break;
                case "cust_mila_hi_3":
                case "cust_mila_hi_4":
                    s.Scale = 0.16f; s.OffsetY = 4.1f; s.LayerOffset = -1f; s.Locked = true; s.PositionLocked = true; break;
                case "cust_bailu_hi_1":
                case "cust_bailu_hi_3":
                    s.Scale = 0.16f; s.OffsetY = 5.05f; s.LayerOffset = -1f; break;
                case "cust_bailu_hi_2":
                    s.Scale = 0.16f; s.OffsetY = 5.05f; s.LayerOffset = -1f; s.Locked = true; break;
                case "cust_bailu_hi_4":
                    s.Scale = 0.15f; s.OffsetY = 5.1f; s.LayerOffset = -1f; break;
                case "cust_queer_hi_1":
                    s.Scale = 0.16f; s.OffsetY = 4f; s.LayerOffset = -1f; break;
                case "cust_queer_hi_2":
                    s.Scale = 0.17f; s.OffsetY = 4.2f; s.LayerOffset = -2f; s.PositionLocked = true; break;
                case "cust_queer_hi_3":
                    s.Scale = 0.17f; s.OffsetY = 4.05f; s.LayerOffset = -1f; s.Locked = true; break;
                case "cust_queer_hi_4":
                    s.Scale = 0.165f; s.OffsetY = 3.575f; s.LayerOffset = -2f; s.Locked = true; break;
                case "cust_arlene_hi_1":
                    s.Scale = 0.2f; s.OffsetY = 3.7f; s.LayerOffset = -1f; s.PositionLocked = true; break;
                case "cust_chenxi_hi_1":
                    s.Scale = 0.21f; s.OffsetY = 3.5f; s.LayerOffset = -1f; s.PositionLocked = true; break;
                case "cust_isabella_hi_1":
                    s.Scale = 0.22f; s.OffsetY = 3.65f; s.LayerOffset = -1f; break;
                case "cust_yukiko_hi_1":
                    s.Scale = 0.225f; s.OffsetY = 3.45f; s.LayerOffset = -1f; s.Locked = true; s.PositionLocked = true; break;
                case "cust_weixin_hi_1":
                    s.Scale = 0.225f; s.OffsetY = 3.45f; s.LayerOffset = -1f; break;
            }
        }

        /// <summary>面板打开前必须先读盘，避免面板先显示默认值、随后又把默认值写回去。</summary>
        public static void EnsureConfigLoaded()
        {
            if (!_configLoaded) LoadConfig();
        }

        public static void SetConfig(string key, float scale, float offsetX, float offsetY, float layerOffset, bool save)
        {
            var s = GetSettings(key);
            s.Scale = Mathf.Clamp(scale, 0.1f, 8f);
            s.OffsetX = Mathf.Clamp(offsetX, -2f, 2f);
            s.OffsetY = Mathf.Clamp(offsetY, -6f, 6f);
            s.LayerOffset = Mathf.Clamp(layerOffset, -20f, 20f);
            if (save) SaveConfig();
        }

        public static void ResetConfig(string key)
        {
            var s = GetSettings(key);
            ApplyTunedDefaults(s, key);
            _settings[key] = s;
            SaveConfig();
        }

        public static void SetLocked(string key, bool locked)
        {
            GetSettings(key).Locked = locked;
            SaveConfig();
        }

        /// <summary>把当前相对顾客的位置锁进 offsetX / offsetY；仍然跟随顾客走动。</summary>
        public static void LockPosition(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_high == null || !_high.gameObject.activeInHierarchy || _original == null) return;
            float refH = 2.11f;
            try
            {
                if (_currentSprite != null)
                    refH = _currentSprite.rect.height / Mathf.Max(1f, _currentSprite.pixelsPerUnit);
            }
            catch { }
            var s = GetSettings(key);
            Vector3 p = _high.transform.position;
            Vector3 o = _original.transform.position;
            s.OffsetX = Mathf.Clamp(p.x - o.x, -2f, 2f);
            s.OffsetY = Mathf.Clamp((p.y - o.y) + refH * 0.5f, -6f, 6f);
            s.PositionLocked = true;
            SaveConfig();
        }

        public static void UnlockPosition(string key)
        {
            var s = GetSettings(key);
            s.PositionLocked = false;
            SaveConfig();
        }

        public static void SaveConfig()
        {
            try
            {
                if (!_configLoaded) LoadConfig();
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("# 顾客高清立绘逐张配置（游戏内 F8 面板实时修改；1.2.9 起存进存档 ModData）");
                foreach (var key in Keys)
                {
                    var s = GetSettings(key);
                    sb.AppendLine("[" + key + "]");
                    sb.AppendLine("scale=" + s.Scale.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.AppendLine("offsetX=" + s.OffsetX.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.AppendLine("offsetY=" + s.OffsetY.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.AppendLine("layerOffset=" + s.LayerOffset.ToString("0.###", CultureInfo.InvariantCulture));
                    sb.AppendLine("locked=" + (s.Locked ? "1" : "0"));
                    sb.AppendLine("positionLocked=" + (s.PositionLocked ? "1" : "0"));
                }
                ModData.Set(ConfigKey, sb.ToString());
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.SaveConfig", e); }
        }

        public static void Tick()
        {
            try
            {
                var mono = StoreClientMono.Instance;
                if (mono == null || mono.image == null || !mono.gameObject.activeInHierarchy)
                {
                    HideCanvas();   // 顾客离开：只隐藏高清层，绝不恢复原版
                    return;
                }

                string cid = null;
                try
                {
                    var store = PlayerStore.Instance;
                    var cur = store != null ? store.currentClientInstance : null;
                    var bp = cur != null ? cur.GetClientBlueprint() : null;
                    cid = bp != null ? bp.identifier : null;
                }
                catch { }

                if (cid == null)
                {
                    // 离店：原版还要沿路径走回去并做暗化，等它走完再隐藏
                    if (_shown && mono.IsMoving()) { Show(mono); return; }
                    HideCanvas();
                    return;
                }

                if (!CustomerSprites.IsModCustomer(cid))
                {
                    if (_shown && mono.IsMoving()) { Show(mono); return; }
                    HideCanvas();
                    RestoreOriginal();
                    return;
                }

                // 预览只允许作用于当前顾客；否则面板开着换顾客时，
                // 上一个顾客的 key 会覆盖到新顾客身上。
                if (!string.IsNullOrEmpty(_previewKey))
                {
                    string previewPrefix = _previewKey.Split('_').Length >= 3 ? _previewKey.Split('_')[1] : null;
                    string currentPrefix = CustomerSprites.Prefix(cid);
                    if (!string.Equals(previewPrefix, currentPrefix, StringComparison.Ordinal))
                        _previewKey = null;
                }

                if (!EnsureUI()) { HideCanvas(); return; }
                LoadConfig();

                string key = null;
                try
                {
                    var store = PlayerStore.Instance;
                    var cur = store != null ? store.currentClientInstance : null;
                    var bp = cur != null ? cur.GetClientBlueprint() : null;
                    if (bp != null)
                    {
                        key = bp.spriteName;
                        if (string.IsNullOrEmpty(key)) key = bp.GetSprite();
                    }
                }
                catch { }
                if (string.IsNullOrEmpty(key) || key.IndexOf("_hi_", StringComparison.Ordinal) < 0)
                    key = "cust_" + CustomerSprites.Prefix(cid) + "_hi_1";
                if (!string.IsNullOrEmpty(_previewKey)) key = _previewKey;

                if (!string.Equals(_currentKey, key, StringComparison.Ordinal) || _currentSprite == null)
                {
                    var sp = LoadSprite(key);
                    if (sp == null) { HideCanvas(); return; }
                    _currentKey = key;
                    _currentSprite = sp;
                }
                _currentCid = cid;
                Show(mono);
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.Tick", e); }
        }

        private static bool EnsureUI()
        {
            if (_high != null) return true;
            try
            {
                var go = new GameObject("FigurinePortraitSprite");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _high = go.AddComponent<SpriteRenderer>();
                _high.enabled = false;
                go.SetActive(false);
                return true;
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.Create", e); return false; }
        }

        private static Sprite LoadSprite(string key)
        {
            Sprite cached;
            if (_sprites.TryGetValue(key, out cached) && cached != null) return cached;
            try
            {
                var tex = CustomerSprites.LoadTexture(key);
                if (tex != null)
                {
                    var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
                    sp.name = key + "_ui";
                    _sprites[key] = sp;
                    Debug.Log(FigurineMod.LogTag + "A 版立绘层：已载入 " + key + " " + tex.width + "x" + tex.height);
                    return sp;
                }
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.Load:" + key, e); }
            return null;
        }

        private static void Show(StoreClientMono mono)
        {
            try
            {
                if (_original != mono.image)
                {
                    _original = mono.image;
                    _originalWasEnabled = _original.enabled;
                }
                _original.enabled = false;
                _shown = true;
                _high.gameObject.SetActive(true);
                _high.enabled = true;
                _high.sprite = _currentSprite;

                // 直接用原版 SpriteRenderer 的材质和属性块：
                // _SolidBlend 只作用在立绘不透明像素上，不会把透明区也涂黑。
                // 但材质里可能钉死了当前原版 sprite 的 _MainTex，必须清掉，
                // 否则切换高清 key 时只会变尺寸/形状，贴图仍是上一张。
                try
                {
                    var srcMat = _original.sharedMaterial;
                    if (srcMat != null)
                    {
                        if (_highMaterial == null || _highMaterial.shader != srcMat.shader)
                            _highMaterial = new Material(srcMat);
                        _highMaterial.mainTexture = null;
                        _high.sharedMaterial = _highMaterial;
                    }
                    else
                    {
                        _high.sharedMaterial = null;
                    }
                }
                catch { _high.sharedMaterial = _original.sharedMaterial; }
                _high.color = _original.color;
                _high.flipX = _original.flipX;
                _high.flipY = _original.flipY;
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                _original.GetPropertyBlock(_mpb);
                _high.SetPropertyBlock(_mpb);

                var cfg = GetSettings(_currentKey);
                float refWorldH = 2.11f;
                try
                {
                    if (_currentSprite != null)
                        refWorldH = _currentSprite.rect.height / Mathf.Max(1f, _currentSprite.pixelsPerUnit);
                }
                catch { }

                _high.sortingLayerID = _original.sortingLayerID;
                _high.sortingOrder = _original.sortingOrder + (int)cfg.LayerOffset;

                var t = _high.transform;
                // 始终跟随顾客；PositionLocked 只是把调好的相对 offset 固定下来
                t.position = _original.transform.position
                    + new Vector3(cfg.OffsetX, -refWorldH * 0.5f + cfg.OffsetY, 0f);
                t.rotation = _original.transform.rotation;
                t.localScale = Vector3.one * Mathf.Clamp(cfg.Scale, 0.1f, 8f);
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.Show", e); }
        }

        private static void HideCanvas()
        {
            try
            {
                if (_high != null)
                {
                    _high.enabled = false;
                    _high.gameObject.SetActive(false);
                }
                _shown = false;
                _currentCid = null;
                _currentKey = null;
                _currentSprite = null;
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.HideCanvas", e); }
        }

        private static void RestoreOriginal()
        {
            try
            {
                if (_original != null && _originalWasEnabled) _original.enabled = true;
            }
            catch { }
            _original = null;
        }

        private static void LoadConfig()
        {
            if (_configLoaded) return;
            _configLoaded = true;
            try
            {
                var text = ModData.Get(ConfigKey, "");
                if (string.IsNullOrEmpty(text)) return;
                var lines = text.Split('\n');
                string section = null;
                bool sawSection = false;
                float gs = DefaultScale, gx = DefaultOffsetX, gy = DefaultOffsetY, gl = DefaultLayerOffset;
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        sawSection = true;
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    float f;
                    if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) continue;
                    if (section != null)
                    {
                        var s = GetSettings(section);
                        if (k == "scale") s.Scale = Mathf.Clamp(f, 0.1f, 8f);
                        else if (k == "offsetx") s.OffsetX = Mathf.Clamp(f, -2f, 2f);
                        else if (k == "offsety") s.OffsetY = Mathf.Clamp(f, -6f, 6f);
                        else if (k == "layeroffset") s.LayerOffset = Mathf.Clamp(f, -20f, 20f);
                        else if (k == "locked") s.Locked = f != 0f;
                        else if (k == "positionlocked") s.PositionLocked = f != 0f;
                    }
                    else
                    {
                        if (k == "scale") gs = Mathf.Clamp(f, 0.1f, 8f);
                        else if (k == "offsetx") gx = Mathf.Clamp(f, -2f, 2f);
                        else if (k == "offsety") gy = Mathf.Clamp(f, -6f, 6f);
                        else if (k == "layeroffset") gl = Mathf.Clamp(f, -20f, 20f);
                    }
                }
                if (!sawSection)
                {
                    foreach (var key in Keys) SetConfig(key, gs, gx, gy, gl, false);
                }
                Debug.Log(FigurineMod.LogTag + "顾客立绘配置已载入（逐张）");
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitUI.Config", e); }
        }
    }
}
