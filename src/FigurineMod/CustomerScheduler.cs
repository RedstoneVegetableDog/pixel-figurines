using System;
using System.Collections.Generic;
using UnityEngine;

namespace FigurinePort
{
    /// <summary>
    /// 模组顾客统一排期：
    ///   · 每次开店先掷「来几位」：0~8 位，互不重复；
    ///   · 概率：0:10% / 1:25% / 2:25% / 3:15% / 4:10% / 5:6% / 6:4% / 7:3% / 8:2%；
    ///   · 每位顾客独立掷方向：45% 买 / 45% 卖 / 10% 买卖都做。
    /// 海子 / DORO 不走这里。
    /// </summary>
    internal static class CustomerScheduler
    {
        private static readonly int[] CountWeights = { 10, 25, 25, 15, 10, 6, 4, 3, 2 };

        private static readonly string[] AllIds =
        {
            CustomerMira.ClientId,
            CustomerSellers.BailuId,
            CustomerSellers.QueerId,
            NewCustomers.ArleneId,
            NewCustomers.ChenXiId,
            NewCustomers.IsabellaId,
            NewCustomers.YukikoId,
            NewCustomers.WeiXinId,
        };

        /// <summary>掷本次到店方向。所有模组顾客共用，不再有“默认买方/卖方”。</summary>
        public static StoreClient.ClientIntent RollIntent()
        {
            float v = UnityEngine.Random.Range(0f, 100f);
            return v < 45f ? StoreClient.ClientIntent.BUY
                 : v < 90f ? StoreClient.ClientIntent.SELL
                 : StoreClient.ClientIntent.SELLNBUY;
        }

        private static int RollCount()
        {
            int roll = UnityEngine.Random.Range(0, 100);
            int acc = 0;
            for (int i = 0; i < CountWeights.Length; i++)
            {
                acc += CountWeights[i];
                if (roll < acc) return i;
            }
            return 0;
        }

        private static void Spawn(string id, StoreClient.ClientIntent intent)
        {
            if (id == CustomerMira.ClientId) CustomerMira.TrySchedule(intent);
            else if (id == CustomerSellers.BailuId) CustomerSellers.TryBailu(intent);
            else if (id == CustomerSellers.QueerId) CustomerSellers.TryQueer(intent);
            else NewCustomers.TrySchedule(id, intent);
        }

        public static void OnShopOpened()
        {
            try
            {
                var mgr = PlayerStore.Instance != null ? PlayerStore.Instance.storeClientManager : null;
                if (mgr == null) return;

                int count = RollCount();
                if (count <= 0)
                {
                    Debug.Log(FigurineMod.LogTag + "今天没有模组顾客到店");
                    return;
                }

                // 从 8 位里不放回抽 count 位，保证互不重复
                var pool = new List<string>(AllIds);
                var picked = new List<string>(count);
                for (int i = 0; i < count && pool.Count > 0; i++)
                {
                    int k = UnityEngine.Random.Range(0, pool.Count);
                    picked.Add(pool[k]);
                    pool.RemoveAt(k);
                }

                // AddNextClient 插队首：倒序添加，保证 picked[0] 最先到店
                for (int i = picked.Count - 1; i >= 0; i--)
                {
                    var intent = RollIntent();
                    Spawn(picked[i], intent);
                }
                Debug.Log(FigurineMod.LogTag + "本次开店安排 " + picked.Count + " 位顾客：" + string.Join("、", picked.ToArray()));
            }
            catch (Exception e) { Debug.LogError(FigurineMod.LogTag + "顾客调度异常：" + e.GetType().Name); }
        }
    }
}
