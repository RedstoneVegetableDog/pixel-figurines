using System;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 目录页的透明按钮（action=goto_N）注册成 PaperUI 的页面跳转。
    /// 不用 Harmony：PaperBookRegistry.OnOpened 本身就是官方给模组用的回调。
    /// </summary>
    internal static class PaperManualActions
    {
        public const string BookFullId = "figurine.gs:figurine_manual";
        private const string JumpWindowId = "figurine.manual.jump";
        private static bool _installed;

        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            try
            {
                PaperBookRegistry.OnOpened(BookFullId, Register);
                UnityEngine.Debug.Log(FigurineMod.LogTag + "手册目录跳转已登记");
            }
            catch (Exception e) { Safe.Warn("PaperManualActions.Install", e); }
        }

        private static void Register(PaperUI ui)
        {
            try
            {
                if (ui == null) return;
                // 叉掉后再次打开：回到目录首页
                ui.FlipTo(0);
                ui.OnAction("goto_0", () => { try { ui.FlipTo(0); } catch (Exception e) { Safe.Warn("PaperManualActions.Toc", e); } });
                ui.OnAction("open_jump", () => OpenJump(ui));
                // 第 0 页是目录，角色页是 1..120
                for (int page = 1; page < ui.PageCount; page++)
                {
                    int target = page;
                    ui.OnAction("goto_" + page, () =>
                    {
                        try { ui.FlipTo(target); }
                        catch (Exception e) { Safe.Warn("PaperManualActions.Goto", e); }
                    });
                }
                UnityEngine.Debug.Log(FigurineMod.LogTag + "手册目录跳转已挂载：" + (ui.PageCount - 1) + " 个条目");
            }
            catch (Exception e) { Safe.Warn("PaperManualActions.Register", e); }
        }

        private static void OpenJump(PaperUI ui)
        {
            try
            {
                var mgr = CustomUIManager.Instance;
                if (mgr == null) return;
                if (mgr.GetWindow(JumpWindowId) != null) mgr.CloseWindow(JumpWindowId);
                var b = CustomUIManager.Window(JumpWindowId, "跳转页码", CustomUIManager.LAYER_OVERLAY)
                    .SetSize(360, 210)
                    .Center()
                    .AddLabel("输入 1 ~ " + ui.PageCount + " 的页码");
                var input = b.AddInput("页码", "", null, "page").Last;
                b.BeginRow()
                    .AddButton("跳转", () =>
                    {
                        try
                        {
                            int n;
                            if (input != null && int.TryParse(input.GetString().Trim(), out n))
                            {
                                n = Mathf.Clamp(n, 1, ui.PageCount);
                                ui.FlipTo(n - 1);
                            }
                            CustomUIManager.Instance.CloseWindow(JumpWindowId);
                        }
                        catch (Exception e) { Safe.Warn("PaperManualActions.Jump", e); }
                    }, "go")
                    .AddButton("取消", () => { try { CustomUIManager.Instance.CloseWindow(JumpWindowId); } catch (Exception e) { Safe.Warn("PaperManualActions.Cancel", e); } }, "cancel")
                    .End()
                    .Show();
            }
            catch (Exception e) { Safe.Warn("PaperManualActions.OpenJump", e); }
        }
    }
}

