using System;
using System.Collections.Generic;
using System.Linq;

namespace BookkeeperMDL2.Models
{
    public sealed class Entry
    {
        public long Id { get; set; }
        public string Category { get; set; } = "";
        public string Product { get; set; } = "";
        public string Buyer { get; set; } = "";
        public string AccountId { get; set; } = "";
        public string Currency { get; set; } = "CNY";
        public double Amount { get; set; }
        public bool IsIncome { get; set; }
        public string Note { get; set; } = "";
        public string Date { get; set; } = "";
    }

    public sealed class Account
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
        public string Type { get; set; } = "bank"; // bank / wechat / alipay / yangchengtong
        public string Bank { get; set; } = "";
        public string Last4 { get; set; } = "";
        public string Currency { get; set; } = "CNY";

        public string DisplayName()
        {
            switch (Type)
            {
                case "bank":
                    return string.IsNullOrWhiteSpace(Last4) ? Bank : $"{Bank} · 尾号 {Last4}";
                case "wechat":
                case "alipay":
                    return Name;
                case "yangchengtong":
                    return string.IsNullOrWhiteSpace(Name) ? "羊城通" : Name;
                default:
                    return Name;
            }
        }
    }

    // 常用商品模板：不存支付方式，记账时再选；不含购买人
    public sealed class FreqItem
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Currency { get; set; } = "CNY";
        public double Amount { get; set; }
        public bool IsIncome { get; set; }
        public string Note { get; set; } = "";
    }

    public sealed class CategoryInfo
    {
        public string Name { get; }
        public string Glyph { get; }
        public CategoryInfo(string name, string glyph) { Name = name; Glyph = glyph; }
    }

    public sealed class CurrencyInfo
    {
        public string Code { get; }
        public string Symbol { get; }
        public string Label { get; }
        public CurrencyInfo(string code, string symbol, string label) { Code = code; Symbol = symbol; Label = label; }
    }

    public static class Catalog
    {
        public static readonly IReadOnlyList<CategoryInfo> ExpenseCategories = new List<CategoryInfo>
        {
            new CategoryInfo("餐饮", "\uE72D"),
            new CategoryInfo("交通", "\uE718"),
            new CategoryInfo("购物", "\uE737"),
            new CategoryInfo("居住", "\uE80F"),
            new CategoryInfo("娱乐", "\uE7F4"),
            new CategoryInfo("其他", "\uE71D"),
        };

        public static readonly IReadOnlyList<CategoryInfo> IncomeCategories = new List<CategoryInfo>
        {
            new CategoryInfo("工资", "\uE713"),
            new CategoryInfo("兼职", "\uE713"),
            new CategoryInfo("红包", "\uE8B7"),
            new CategoryInfo("其他", "\uE71D"),
        };

        public static readonly IReadOnlyList<CurrencyInfo> Currencies = new List<CurrencyInfo>
        {
            new CurrencyInfo("CNY", "\u00A5", "人民币"),
            new CurrencyInfo("USD", "$", "美元"),
            new CurrencyInfo("HKD", "HK$", "港币"),
            new CurrencyInfo("JPY", "JP\u00A5", "日元"),
            new CurrencyInfo("EUR", "\u20AC", "欧元"),
        };

        public static readonly IReadOnlyList<string> Banks = new List<string>
        {
            "工商银行", "建设银行", "农业银行", "中国银行",
            "招商银行", "交通银行", "邮储银行", "中信银行", "浦发银行", "其他"
        };

        public static string Symbol(string code)
        {
            var c = Currencies.FirstOrDefault(x => x.Code == code);
            return c != null ? c.Symbol : "\u00A5";
        }

        public static CategoryInfo Category(string name, bool isIncome)
        {
            var src = isIncome ? IncomeCategories : ExpenseCategories;
            return src.FirstOrDefault(x => x.Name == name) ?? new CategoryInfo("其他", "\uE71D");
        }
    }

    public static class ArchiveSchema
    {
        public const string Version = "version";
        public const string ExportedAt = "exportedAt";
        public const string Entries = "entries";
        public const string Accounts = "accounts";
        public const string FreqItems = "freqItems";
    }
}
