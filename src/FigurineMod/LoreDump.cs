#if LORE_DUMP
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace FigurinePort
{
    /// <summary>临时调试：把原版 ClientName 本地化表与角色物品目录 dump 到 Player.log，用完删。</summary>
    internal static class LoreDump
    {
        public static void Run()
        {
            try
            {
                var t = LocalizationSettings.StringDatabase.GetTable("ClientName");
                if (t == null)
                {
                    Debug.Log("[LORE] ClientName table = null");
                }
                else
                {
                    int n = 0;
                    foreach (var e in t.Values)
                    {
                        if (e == null) continue;
                        Debug.Log("[LORE] CLIENTNAME|" + e.Key + "|" + e.Value);
                        n++;
                    }
                    Debug.Log("[LORE] ClientName entries=" + n);
                }
            }
            catch (Exception e) { Debug.Log("[LORE] ClientName dump failed: " + e.GetType().Name + " " + e.Message); }

            try
            {
                var ids = DirectoryMaster.GetIdentifierList<GameCharacterItem>();
                int n = 0;
                if (ids != null)
                {
                    foreach (var id in ids)
                    {
                        try
                        {
                            var c = DirectoryMaster.CharacterItem(id);
                            if (c == null) { Debug.Log("[LORE] CHAR|" + id + "|<null>"); continue; }
                            string cls = "";
                            try { cls = c.GetTagReadonly("class_name").valueString; } catch { }
                            Debug.Log("[LORE] CHAR|" + id + "|" + c.name + "|" + cls + "|" + (c.shortDescription ?? ""));
                            n++;
                        }
                        catch (Exception e) { Debug.Log("[LORE] CHARFAIL|" + id + "|" + e.GetType().Name); }
                    }
                }
                Debug.Log("[LORE] CHAR entries=" + n);
            }
            catch (Exception e) { Debug.Log("[LORE] CHAR dump failed: " + e.GetType().Name + " " + e.Message); }
        }
    }
}
#endif
