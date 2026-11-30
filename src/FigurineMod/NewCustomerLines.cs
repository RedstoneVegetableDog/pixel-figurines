using System;

namespace FigurinePort
{
    /// <summary>
    /// 新增 5 位顾客的台词登记。
    /// 完整池数据在 CustomerLinesArlene/ChenXi/Isabella/Yukiko/WeiXin.g.cs，
    /// 每位 22 个普通池 × 20 条 + 议价 12 阶段 × 20 条，与米拉/白鹭/雀儿同规格。
    /// 这里只负责登记 + 拒收台词。
    /// </summary>
    internal static class NewCustomerLines
    {
        public static void RegisterAll()
        {
            RegisterArlene();
            RegisterChenXi();
            RegisterIsabella();
            RegisterYukiko();
            RegisterWeiXin();
        }

        private static CustomerLines.Pool Build(Action<CustomerLines.Pool> fill)
        {
            var p = new CustomerLines.Pool();
            fill(p);
            return p;
        }

        private static void RegVoice(string id, Action<CustomerLines.Pool> fill, string label)
        {
            try { CustomerLines.Register(id, Build(fill)); }
            catch (Exception e) { UnityEngine.Debug.LogWarning(FigurineMod.LogTag + "新顾客台词登记失败 " + label + "：" + e.GetType().Name); }
        }

        private static void RegRefusal(string id, string[] duplicate, string[] stolen, string[] fake)
        {
            try { FigurineRefusals.Register(id, new FigurineRefusals.Pool { Duplicate = duplicate, Stolen = stolen, Fake = fake }); }
            catch (Exception e) { UnityEngine.Debug.LogWarning(FigurineMod.LogTag + "新顾客拒收台词登记失败 " + id + "：" + e.GetType().Name); }
        }

        private static void RegisterArlene()
        {
            RegVoice(NewCustomers.ArleneId, CustomerLinesArlene.Fill, "阿琳");
            RegRefusal(NewCustomers.ArleneId,
                new[] { "这件我好像已经收过了。", "重复的款式，我就先不要了。" },
                new[] { "赃物的话……我不能收。", "抱歉，这件来路不明，我不能要。" },
                new[] { "这是赝品吧？我不能收。", "抱歉，赝品不在我的收藏范围内。" });
        }

        private static void RegisterChenXi()
        {
            RegVoice(NewCustomers.ChenXiId, CustomerLinesChenXi.Fill, "陈西");
            RegRefusal(NewCustomers.ChenXiId,
                new[] { "这笔单里已经有了。", "同款我不需要第二件。" },
                new[] { "赃物我不收。", "这件来路不明，拿回去吧。" },
                new[] { "赝品我不收。", "这件不是正品，不用谈了。" });
        }

        private static void RegisterIsabella()
        {
            RegVoice(NewCustomers.IsabellaId, CustomerLinesIsabella.Fill, "伊莎贝拉");
            RegRefusal(NewCustomers.IsabellaId,
                new[] { "抱歉，这一款我已经有了。", "同款再收一件，就没有意义了。" },
                new[] { "赃物我不会收，请拿回去。", "这件来路不明，还是算了。" },
                new[] { "赝品的话，就不必谈了。", "抱歉，我不收赝品。" });
        }

        private static void RegisterYukiko()
        {
            RegVoice(NewCustomers.YukikoId, CustomerLinesYukiko.Fill, "藤原雪子");
            RegRefusal(NewCustomers.YukikoId,
                new[] { "这个我有了，换一个吧！", "同款就不用啦，我收过了。" },
                new[] { "赃物？那还是算了吧。", "这件来路不明，我可不敢收。" },
                new[] { "赝品我可不要。", "这个一看就不对，收不了。" });
        }

        private static void RegisterWeiXin()
        {
            RegVoice(NewCustomers.WeiXinId, CustomerLinesWeiXin.Fill, "韦心");
            RegRefusal(NewCustomers.WeiXinId,
                new[] { "这件我有了。", "重复的就算了。" },
                new[] { "赃物？不收。", "这件来路不明，拿走。" },
                new[] { "赝品啊……那算了。", "我不收假货。" });
        }
    }
}
