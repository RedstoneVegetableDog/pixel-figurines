using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 游戏内逐张调整 17 张顾客高清立绘：大小、水平/垂直偏移、层级偏移。
    /// F8 独立打开，修改立即生效并自动保存。
    /// </summary>
    internal static class CustomerPortraitConfigUI
    {
        private const string WindowId = "figurine.portrait.config";
        private static string _selectedKey;
        private static readonly string[] Names =
        {
            "米拉 1", "米拉 2", "米拉 3", "米拉 4",
            "白鹭 1", "白鹭 2", "白鹭 3", "白鹭 4",
            "雀儿 1", "雀儿 2", "雀儿 3", "雀儿 4",
            "阿琳", "陈西", "伊莎贝拉", "藤原雪子", "韦心",
        };

        public static void Open()
        {
            try
            {
                var mgr = CustomUIManager.Instance;
                if (mgr == null) return;
                if (mgr.GetWindow(WindowId) != null) { mgr.CloseWindow(WindowId); return; }

                var keys = CustomerPortraitUI.Keys;
                if (keys == null || keys.Length == 0) return;
                CustomerPortraitUI.EnsureConfigLoaded();
                string currentKey = CustomerPortraitUI.GetCurrentKey();
                if (!string.IsNullOrEmpty(currentKey) && Array.IndexOf(keys, currentKey) >= 0)
                    _selectedKey = currentKey;
                int index = Array.IndexOf(keys, _selectedKey);
                if (index < 0) { index = 0; _selectedKey = keys[0]; }
                CustomerPortraitUI.SetPreview(_selectedKey);
                var cfg = CustomerPortraitUI.GetSettings(_selectedKey);

                var options = new List<string>(Names);
                for (int i = 0; i < options.Count && i < keys.Length; i++)
                {
                    string k = keys[i];
                    if (CustomerPortraitUI.GetSettings(k).Locked) options[i] = options[i] + "  [锁]";
                }
                var b = CustomUIManager.Window(WindowId, "顾客立绘逐张调整（F8 开关）", CustomUIManager.LAYER_OVERLAY)
                    .SetSize(520, 940)
                    .Center()
                    .UseMetaPrefabs(true)
                    .OnClose(() => CustomerPortraitUI.SetPreview(null))
                    .AddLabel("选择要调的那一张高清层；当前顾客会立即切换成这一张预览");
                b.AddDropdown(options, index, i =>
                {
                    if (i < 0 || i >= keys.Length) return;
                    _selectedKey = keys[i];
                    CustomerPortraitUI.CommitCurrent(_selectedKey);
                    try
                    {
                        var m = CustomUIManager.Instance;
                        if (m != null) m.CloseWindow(WindowId);
                    }
                    catch { }
                    Open();
                }, "layer");
                bool locked = cfg.Locked;
                bool posLocked = cfg.PositionLocked;
                b.AddLabel(locked ? "数值：已锁定（要修改请先解锁）" : "数值：未锁定");
                b.AddLabel(posLocked ? "位置：已固定（相对顾客，仍跟随走动）" : "位置：未固定");

                float scale = cfg.Scale, ox = cfg.OffsetX, oy = cfg.OffsetY, layer = cfg.LayerOffset;

                var scaleLabel = b.AddLabel("大小  " + scale.ToString("0.00")).Last;
                CustomUIElement scaleInput = null;
                var scaleSlider = b.AddSlider(0.1f, 8f, scale, v =>
                {
                    scale = v;
                    scaleLabel.SetText("大小  " + v.ToString("0.00"));
                    if (scaleInput != null) scaleInput.SetString(v.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;
                scaleInput = b.AddInput("输入大小 0.1 ~ 8", scale.ToString("0.###"), v =>
                {
                    float f;
                    if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return;
                    scale = Mathf.Clamp(f, 0.1f, 8f);
                    scaleSlider.SetFloat(scale);
                    scaleLabel.SetText("大小  " + scale.ToString("0.00"));
                    scaleInput.SetString(scale.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;

                var oxLabel = b.AddLabel("水平偏移  " + ox.ToString("0.00")).Last;
                CustomUIElement oxInput = null;
                var oxSlider = b.AddSlider(-2f, 2f, ox, v =>
                {
                    ox = v;
                    oxLabel.SetText("水平偏移  " + v.ToString("0.00"));
                    if (oxInput != null) oxInput.SetString(v.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;
                oxInput = b.AddInput("输入水平偏移 -2 ~ 2", ox.ToString("0.###"), v =>
                {
                    float f;
                    if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return;
                    ox = Mathf.Clamp(f, -2f, 2f);
                    oxSlider.SetFloat(ox);
                    oxLabel.SetText("水平偏移  " + ox.ToString("0.00"));
                    oxInput.SetString(ox.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;

                var oyLabel = b.AddLabel("垂直偏移  " + oy.ToString("0.00")).Last;
                CustomUIElement oyInput = null;
                var oySlider = b.AddSlider(-6f, 6f, oy, v =>
                {
                    oy = v;
                    oyLabel.SetText("垂直偏移  " + v.ToString("0.00"));
                    if (oyInput != null) oyInput.SetString(v.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;
                oyInput = b.AddInput("输入垂直偏移 -6 ~ 6", oy.ToString("0.###"), v =>
                {
                    float f;
                    if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return;
                    oy = Mathf.Clamp(f, -6f, 6f);
                    oySlider.SetFloat(oy);
                    oyLabel.SetText("垂直偏移  " + oy.ToString("0.00"));
                    oyInput.SetString(oy.ToString("0.###"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;

                var layerLabel = b.AddLabel("层级偏移  " + layer.ToString("0.0")).Last;
                CustomUIElement layerInput = null;
                var layerSlider = b.AddSlider(-20f, 20f, layer, v =>
                {
                    layer = Mathf.Round(v);
                    layerLabel.SetText("层级偏移  " + layer.ToString("0"));
                    if (layerInput != null) layerInput.SetString(layer.ToString("0"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }, true).Last;
                layerInput = b.AddInput("输入层级偏移 -20 ~ 20", layer.ToString("0"), v =>
                {
                    float f;
                    if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return;
                    layer = Mathf.RoundToInt(Mathf.Clamp(f, -20f, 20f));
                    layerSlider.SetFloat(layer);
                    layerLabel.SetText("层级偏移  " + layer.ToString("0"));
                    layerInput.SetString(layer.ToString("0"));
                    CustomerPortraitUI.SetConfig(_selectedKey, scale, ox, oy, layer, true);
                }).Last;

                if (locked)
                {
                    scaleSlider.SetInteractable(false); scaleInput.SetInteractable(false);
                    oxSlider.SetInteractable(false); oxInput.SetInteractable(false);
                    oySlider.SetInteractable(false); oyInput.SetInteractable(false);
                    layerSlider.SetInteractable(false); layerInput.SetInteractable(false);
                }
                else if (posLocked)
                {
                    oxSlider.SetInteractable(false); oxInput.SetInteractable(false);
                    oySlider.SetInteractable(false); oyInput.SetInteractable(false);
                }

                int prev = (index - 1 + keys.Length) % keys.Length;
                int next = (index + 1) % keys.Length;
                b.BeginRow()
                    .AddButton("上一张", () =>
                    {
                        _selectedKey = keys[prev];
                        CustomerPortraitUI.CommitCurrent(_selectedKey);
                        try { CustomUIManager.Instance.CloseWindow(WindowId); } catch { }
                        Open();
                    })
                    .AddButton("下一张", () =>
                    {
                        _selectedKey = keys[next];
                        CustomerPortraitUI.CommitCurrent(_selectedKey);
                        try { CustomUIManager.Instance.CloseWindow(WindowId); } catch { }
                        Open();
                    })
                    .End();

                b.BeginRow()
                    .AddButton(posLocked ? "解除位置锁定" : "锁定位置", () =>
                    {
                        if (posLocked) CustomerPortraitUI.UnlockPosition(_selectedKey);
                        else CustomerPortraitUI.LockPosition(_selectedKey);
                        try { CustomUIManager.Instance.CloseWindow(WindowId); } catch { }
                        Open();
                    })
                    .End();

                b.BeginRow()
                    .AddButton(locked ? "解锁这一张" : "锁定这一张", () =>
                    {
                        CustomerPortraitUI.SetLocked(_selectedKey, !locked);
                        try { CustomUIManager.Instance.CloseWindow(WindowId); } catch { }
                        Open();
                    })
                    .AddButton("重置这一张", () =>
                    {
                        CustomerPortraitUI.ResetConfig(_selectedKey);
                        try { CustomUIManager.Instance.CloseWindow(WindowId); } catch { }
                        Open();
                    })
                    .AddButton("关闭", () => CustomUIManager.Instance.CloseWindow(WindowId))
                    .End()
                    .Show();
            }
            catch (Exception e) { Safe.Warn("CustomerPortraitConfigUI.Open", e); }
        }
    }
}
