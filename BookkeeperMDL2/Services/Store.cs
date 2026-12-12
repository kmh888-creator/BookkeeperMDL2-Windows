using System;
using System.Collections.Generic;
using System.Linq;
using BookkeeperMDL2.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Windows.Storage;

namespace BookkeeperMDL2.Services
{
    public sealed class Store
    {
        private const string KeyEntries = "entries";
        private const string KeyAccounts = "accounts";
        private const string KeyFreq = "freqItems";

        private ApplicationDataContainer _settings;
        private bool _settingsAvailable;

        public List<Entry> Entries { get; } = new List<Entry>();
        public List<Account> Accounts { get; } = new List<Account>();
        public List<FreqItem> FreqItems { get; } = new List<FreqItem>();

        public Store()
        {
            // 某些开发模式 / 受限环境下状态存储不可用，此时退化为内存模式，绝不抛异常
            try
            {
                _settings = ApplicationData.Current.LocalSettings;
                _settingsAvailable = true;
            }
            catch
            {
                _settings = null;
                _settingsAvailable = false;
            }
        }

        public void Load()
        {
            Entries.Clear();
            Accounts.Clear();
            FreqItems.Clear();
            Entries.AddRange(Read<List<Entry>>(KeyEntries) ?? new List<Entry>());
            Accounts.AddRange(Read<List<Account>>(KeyAccounts) ?? new List<Account>());
            FreqItems.AddRange(Read<List<FreqItem>>(KeyFreq) ?? new List<FreqItem>());
        }

        public void SaveEntries() => Write(KeyEntries, Entries);
        public void SaveAccounts() => Write(KeyAccounts, Accounts);
        public void SaveFreq() => Write(KeyFreq, FreqItems);

        // ---------- 归档导出 / 导入（与 Android 端同 schema） ----------
        public string BuildArchive()
        {
            var root = new JObject
            {
                [ArchiveSchema.Version] = 1,
                [ArchiveSchema.ExportedAt] = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                [ArchiveSchema.Entries] = JArray.FromObject(Entries),
                [ArchiveSchema.Accounts] = JArray.FromObject(Accounts),
                [ArchiveSchema.FreqItems] = JArray.FromObject(FreqItems),
            };
            return root.ToString(Formatting.Indented);
        }

        public void ImportArchive(string json)
        {
            JObject root;
            try { root = JObject.Parse(json); }
            catch { return; }

            long baseId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entryArr = root[ArchiveSchema.Entries] as JArray ?? new JArray();
            foreach (var e in entryArr)
            {
                Entries.Add(new Entry
                {
                    Id = baseId++,
                    Category = (string)e["category"] ?? "",
                    Product = (string)e["product"] ?? "",
                    Buyer = (string)e["buyer"] ?? "",
                    AccountId = (string)e["accountId"] ?? "",
                    Currency = (string)e["currency"] ?? "CNY",
                    Amount = (double?)e["amount"] ?? 0,
                    IsIncome = (bool?)e["isIncome"] ?? false,
                    Note = (string)e["note"] ?? "",
                    Date = (string)e["date"] ?? "",
                });
            }
            baseId += 100000;

            var accArr = root[ArchiveSchema.Accounts] as JArray ?? new JArray();
            foreach (var a in accArr)
            {
                Accounts.Add(new Account
                {
                    Id = baseId++,
                    Name = (string)a["name"] ?? "",
                    Type = (string)a["type"] ?? "bank",
                    Bank = (string)a["bank"] ?? "",
                    Last4 = (string)a["last4"] ?? "",
                    Currency = (string)a["currency"] ?? "CNY",
                });
            }
            baseId += 100000;

            var fArr = root[ArchiveSchema.FreqItems] as JArray ?? new JArray();
            foreach (var f in fArr)
            {
                FreqItems.Add(new FreqItem
                {
                    Id = baseId++,
                    Name = (string)f["name"] ?? "",
                    Category = (string)f["category"] ?? "",
                    Currency = (string)f["currency"] ?? "CNY",
                    Amount = (double?)f["amount"] ?? 0,
                    IsIncome = (bool?)f["isIncome"] ?? false,
                    Note = (string)f["note"] ?? "",
                });
            }

            SaveEntries();
            SaveAccounts();
            SaveFreq();
        }

        private T Read<T>(string key) where T : class
        {
            if (!_settingsAvailable || _settings == null) return null;
            if (!_settings.Values.ContainsKey(key)) return null;
            var raw = _settings.Values[key] as string;
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try { return JsonConvert.DeserializeObject<T>(raw); }
            catch { return null; }
        }

        private void Write<T>(string key, T value)
        {
            if (!_settingsAvailable || _settings == null) return;
            try { _settings.Values[key] = JsonConvert.SerializeObject(value); }
            catch { /* 状态存储不可用时静默跳过 */ }
        }
    }
}
