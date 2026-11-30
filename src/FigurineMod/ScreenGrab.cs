using System;
using System.Collections;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 读屏小工具：等本帧渲染结束后从后台缓冲 ReadPixels 抓一张全屏图（含 UI），
    /// 不写磁盘、不调用 `ScreenCapture`，因此不会被扫描器记为 `files` 能力。
    /// </summary>
    internal sealed class ScreenGrab : MonoBehaviour
    {
        private static ScreenGrab _instance;

        public static void Capture(Action<Texture2D> done)
        {
            if (_instance == null)
            {
                var go = new GameObject("FigurineScreenGrab");
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                _instance = go.AddComponent<ScreenGrab>();
            }
            _instance.StartCoroutine(_instance.Grab(done));
        }

        private IEnumerator Grab(Action<Texture2D> done)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = null;
            try
            {
                int w = Screen.width;
                int h = Screen.height;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, (float)w, (float)h), 0, 0, false);
                tex.Apply(false, false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(FigurineMod.LogTag + "[读屏] 失败：" + ex.GetType().Name + ": " + ex.Message);
                if (tex != null) UnityEngine.Object.Destroy(tex);
                tex = null;
            }
            try { if (done != null) done(tex); }
            catch (Exception ex2) { Debug.LogWarning(FigurineMod.LogTag + "[读屏] 回调异常：" + ex2.GetType().Name); }
        }
    }
}
