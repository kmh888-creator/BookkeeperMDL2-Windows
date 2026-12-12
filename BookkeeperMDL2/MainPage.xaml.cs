using System;
using System.Collections.Generic;
using System.Linq;
using BookkeeperMDL2.Models;
using BookkeeperMDL2.Services;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace BookkeeperMDL2
{
    public sealed partial class MainPage : Page
    {
        private readonly Store _store = new Store();
        private int _tab;

        private static readonly Windows.UI.Color Accent = Windows.UI.Color.FromArgb(255, 0x00, 0x78, 0xD7);
        private static readonly Windows.UI.Color Green = Windows.UI.Color.FromArgb(255, 0x10, 0x7C, 0x10);
        private static readonly Windows.UI.Color Red = Windows.UI.Color.FromArgb(255, 0xC4, 0x2B, 0x1C);
        private static readonly Windows.UI.Color Gray = Windows.UI.Color.FromArgb(255, 0x60, 0x5E, 0x58);
        private static readonly Windows.UI.Color Light = Windows.UI.Color.FromArgb(255, 0xF2, 0xF2, 0xF2);

        public MainPage()
        {
            InitializeComponent();
            _store.Load();
            RefreshAll();
        }

        // ---------- 刷新 ----------
        private void RefreshAll()
        {
            RefreshBill();
            RefreshStats();
            RefreshFreq();
            RefreshAccount();
        }

        private void OnTabChanged(object sender, SelectionChangedEventArgs e)
        {
            _tab = Tabs.SelectedIndex;
            UpdateAddButton();
        }

        private void UpdateAddButton()
        {
            switch (_tab)
            {
                case 0: AddButton.Label = "记一笔"; break;
                case 2: AddButton.Label = "添加常用商品"; break;
                case 3: AddButton.Label = "添加账户"; break;
                default: AddButton.Label = ""; AddButton.IsEnabled = false; return;
            }
            AddButton.IsEnabled = true;
        }

        private void OnAddClick(object sender, RoutedEventArgs e)
        {
            switch (_tab)
            {
                case 0: _ = ShowEntryDialogAsync(null); break;
                case 2: _ = ShowFreqDialogAsync(); break;
                case 3: _ = ShowAccountDialogAsync(); break;
            }
        }

        // ---------- 账单 ----------
        private void RefreshBill()
        {
            BillPanel.Children.Clear();
            double income = _store.Entries.Where(x => x.IsIncome).Sum(x => x.Amount);
            double expense = _store.Entries.Where(x => !x.IsIncome).Sum(x => x.Amount);

            BillPanel.Children.Add(SummaryCard(income, expense));

            if (_store.Entries.Count == 0)
            {
                BillPanel.Children.Add(EmptyHint("还没有记录，点上方 + 记一笔"));
                return;
            }

            var map = _store.Accounts.ToDictionary(a => a.Id.ToString(), a => a);
            foreach (var entry in _store.Entries)
            {
                map.TryGetValue(entry.AccountId, out var account);
                BillPanel.Children.Add(EntryRow(entry, account, () => _ = ShowDetailDialogAsync(entry, account),
                    () => { _store.Entries.RemoveAll(x => x.Id == entry.Id); _store.SaveEntries(); RefreshBill(); }));
            }
        }

        private FrameworkElement SummaryCard(double income, double expense)
        {
            var card = new Border { Background = new SolidColorBrush(Light), CornerRadius = new CornerRadius(2), Padding = new Thickness(16, 12, 16, 12) };
            var col = new StackPanel { Spacing = 8 };

            col.Children.Add(Text("本月结余", FontWeights.SemiBold, 14));
            col.Children.Add(Text((income - expense).ToString("+0.00;-0.00;0.00"), FontWeights.Bold, 26, Accent));

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var left = new StackPanel();
            left.Children.Add(Text("收入", FontWeights.Normal, 12, Gray));
            left.Children.Add(Text(income.ToString("0.00"), FontWeights.SemiBold, 16, Green));
            var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.Add(Text("支出", FontWeights.Normal, 12, Gray));
            right.Children.Add(Text(expense.ToString("0.00"), FontWeights.SemiBold, 16, Red));
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            row.Children.Add(left);
            row.Children.Add(right);
            col.Children.Add(row);

            card.Child = col;
            return card;
        }

        private FrameworkElement EntryRow(Entry entry, Account account, Action open, Action delete)
        {
            var accountName = account != null ? account.DisplayName() : "现金";
            var category = Catalog.Category(entry.Category, entry.IsIncome);
            var title = string.IsNullOrWhiteSpace(entry.Product) ? entry.Category : entry.Product;
            var parts = new List<string> { entry.Category };
            if (!string.IsNullOrWhiteSpace(entry.Buyer)) parts.Add($"购买人：{entry.Buyer}");
            parts.Add(accountName);
            if (!string.IsNullOrWhiteSpace(entry.Note)) parts.Add(entry.Note);
            parts.Add(entry.Date);

            var row = RowShell(category.Glyph, title, string.Join(" · ", parts),
                AmountText(entry.Currency, entry.Amount, entry.IsIncome),
                entry.IsIncome ? Green : Gray, open, delete);
            return row;
        }

        // ---------- 统计 ----------
        private void RefreshStats()
        {
            StatsPanel.Children.Clear();
            var byCat = _store.Entries.Where(x => !x.IsIncome)
                .GroupBy(x => x.Category)
                .Select(g => new { Cat = g.Key, Total = g.Sum(x => x.Amount) })
                .OrderByDescending(x => x.Total).ToList();

            if (byCat.Count == 0)
            {
                StatsPanel.Children.Add(EmptyHint("暂无支出数据"));
                return;
            }

            var card = new Border { Background = new SolidColorBrush(Light), CornerRadius = new CornerRadius(2), Padding = new Thickness(16, 12, 16, 12) };
            var col = new StackPanel { Spacing = 12 };
            col.Children.Add(Text("支出构成", FontWeights.SemiBold, 14));
            double max = byCat.Max(x => x.Total);

            foreach (var g in byCat)
            {
                var ratio = max > 0 ? g.Total / max : 0;
                var line = new Grid();
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var name = Text(g.Cat, FontWeights.Normal, 13);
                var amt = Text(g.Total.ToString("0.00"), FontWeights.SemiBold, 13);
                Grid.SetColumn(name, 0);
                Grid.SetColumn(amt, 1);
                line.Children.Add(name);
                line.Children.Add(amt);

                var bar = new Grid { Height = 10, Margin = new Thickness(0, 4, 0, 0) };
                var bg = new Rectangle { Fill = new SolidColorBrush(Light), Width = 260, HorizontalAlignment = HorizontalAlignment.Left };
                var fg = new Rectangle { Fill = new SolidColorBrush(Accent), Width = ratio * 260, HorizontalAlignment = HorizontalAlignment.Left };
                bar.Children.Add(bg);
                bar.Children.Add(fg);

                var block = new StackPanel { Spacing = 2 };
                block.Children.Add(line);
                block.Children.Add(bar);
                col.Children.Add(block);
            }

            card.Child = col;
            StatsPanel.Children.Add(card);
        }

        // ---------- 常用商品 ----------
        private void RefreshFreq()
        {
            FreqPanel.Children.Clear();
            if (_store.FreqItems.Count == 0)
            {
                FreqPanel.Children.Add(EmptyHint("还没有常用商品，点上方 + 添加\n记账时点一下就能直接记"));
                return;
            }

            FreqPanel.Children.Add(Text("点卡片直接记一笔", FontWeights.Normal, 12, Gray));
            foreach (var item in _store.FreqItems)
            {
                var category = Catalog.Category(item.Category, item.IsIncome);
                var sub = string.IsNullOrWhiteSpace(item.Note) ? item.Category : $"{item.Category} · {item.Note}";
                var row = RowShell(category.Glyph, item.Name, sub,
                    AmountText(item.Currency, item.Amount, item.IsIncome),
                    item.IsIncome ? Green : Gray,
                    () => RecordFreq(item),
                    () => { _store.FreqItems.RemoveAll(x => x.Id == item.Id); _store.SaveFreq(); RefreshFreq(); });
                FreqPanel.Children.Add(row);
            }
        }

        private void RecordFreq(FreqItem item)
        {
            var account = _store.Accounts.FirstOrDefault();
            var entry = new Entry
            {
                Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Category = item.Category,
                Product = item.Name,
                Buyer = "",
                AccountId = account != null ? account.Id.ToString() : "",
                Currency = item.Currency,
                Amount = item.Amount,
                IsIncome = item.IsIncome,
                Note = item.Note,
                Date = DateTime.Now.ToString("MM-dd HH:mm"),
            };
            _store.Entries.Insert(0, entry);
            _store.SaveEntries();
            RefreshBill();
            Tabs.SelectedIndex = 0;
        }

        // ---------- 账户 ----------
        private void RefreshAccount()
        {
            AccountPanel.Children.Clear();

            var card = new Border { Background = new SolidColorBrush(Light), CornerRadius = new CornerRadius(2), Padding = new Thickness(16, 12, 16, 12) };
            var col = new StackPanel { Spacing = 8 };
            col.Children.Add(Text("数据归档", FontWeights.SemiBold, 14));
            col.Children.Add(Text("导出归档可发给另一台设备，在同软件里导入读取", FontWeights.Normal, 12, Gray));
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
            var exportBtn = new Button { Content = "导出归档" };
            exportBtn.Click += async (s, e) => await ExportAsync();
            var importBtn = new Button { Content = "导入归档" };
            importBtn.Click += async (s, e) => await ImportAsync();
            buttons.Children.Add(exportBtn);
            buttons.Children.Add(importBtn);
            col.Children.Add(buttons);
            card.Child = col;
            AccountPanel.Children.Add(card);

            if (_store.Accounts.Count == 0)
            {
                AccountPanel.Children.Add(EmptyHint("还没有账户，点上方 + 添加"));
                return;
            }

            foreach (var account in _store.Accounts)
            {
                var row = RowShell(AccountGlyph(account), account.DisplayName(), "", "", Gray,
                    null,
                    () => { _store.Accounts.RemoveAll(x => x.Id == account.Id); _store.SaveAccounts(); RefreshAccount(); });
                AccountPanel.Children.Add(row);
            }
        }

        private string AccountGlyph(Account account)
        {
            switch (account.Type)
            {
                case "yangchengtong": return "\uE706";
                case "wechat":
                case "alipay": return "\uE713";
                default: return "\uE713";
            }
        }

        // ---------- 通用行 ----------
        private FrameworkElement RowShell(string glyph, string title, string subtitle, string amountText,
            Windows.UI.Color amountColor, Action open, Action delete)
        {
            var border = new Border { Background = new SolidColorBrush(Light), CornerRadius = new CornerRadius(2), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 4, 0, 4) };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new FontIcon { Glyph = glyph, FontSize = 20, Foreground = new SolidColorBrush(Accent), Margin = new Thickness(0, 0, 12, 0) };
            var middle = new StackPanel();
            middle.Children.Add(Text(title, FontWeights.SemiBold, 14));
            if (!string.IsNullOrWhiteSpace(subtitle))
                middle.Children.Add(Text(subtitle, FontWeights.Normal, 12, Gray));

            Grid.SetColumn(icon, 0);
            Grid.SetColumn(middle, 1);
            grid.Children.Add(icon);
            grid.Children.Add(middle);

            if (!string.IsNullOrWhiteSpace(amountText))
            {
                var amt = Text(amountText, FontWeights.SemiBold, 14, amountColor);
                Grid.SetColumn(amt, 2);
                grid.Children.Add(amt);
            }

            var del = new Button { Content = new FontIcon { Glyph = "\uE74D" }, MinWidth = 36, Margin = new Thickness(8, 0, 0, 0) };
            del.Click += (s, e) => delete?.Invoke();
            Grid.SetColumn(del, 3);
            grid.Children.Add(del);

            border.Child = grid;
            if (open != null)
            {
                border.Tapped += (s, e) => open();
            }
            return border;
        }

        private static TextBlock Text(string content, FontWeight weight, double size, Windows.UI.Color? color = null)
        {
            return new TextBlock
            {
                Text = content,
                FontWeight = weight,
                FontSize = size,
                Foreground = color.HasValue ? new SolidColorBrush(color.Value) : null,
                TextWrapping = TextWrapping.Wrap,
            };
        }

        private static FrameworkElement EmptyHint(string text)
        {
            return new TextBlock { Text = text, Foreground = new SolidColorBrush(Gray), Margin = new Thickness(12, 60, 12, 60), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        }

        private static string AmountText(string currency, double amount, bool isIncome)
        {
            return (isIncome ? "+" : "-") + Catalog.Symbol(currency) + amount.ToString("0.00");
        }

        // ---------- 详情 ----------
        private async System.Threading.Tasks.Task ShowDetailDialogAsync(Entry entry, Account account)
        {
            var accountName = account != null ? account.DisplayName() : "现金";
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = entry.IsIncome ? "收入明细" : "支出明细",
                CloseButtonText = "关闭",
                Content = new StackPanel { Spacing = 10 },
            };
            var content = (StackPanel)dialog.Content;
            content.Children.Add(DetailRow("商品", string.IsNullOrWhiteSpace(entry.Product) ? "—" : entry.Product));
            content.Children.Add(DetailRow("分类", entry.Category));
            if (!string.IsNullOrWhiteSpace(entry.Buyer))
                content.Children.Add(DetailRow("购买人", entry.Buyer));
            content.Children.Add(DetailRow("支付方式", accountName));
            content.Children.Add(DetailRow("币种", entry.Currency));
            content.Children.Add(DetailRow("金额", AmountText(entry.Currency, entry.Amount, entry.IsIncome)));
            if (!string.IsNullOrWhiteSpace(entry.Note))
                content.Children.Add(DetailRow("备注", entry.Note));
            content.Children.Add(DetailRow("时间", entry.Date));
            await dialog.ShowAsync();
        }

        private static FrameworkElement DetailRow(string label, string value)
        {
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = Text(label, FontWeights.Normal, 12, Gray);
            var v = Text(value, FontWeights.SemiBold, 14);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(l, 0);
            Grid.SetColumn(v, 1);
            row.Children.Add(l);
            row.Children.Add(v);
            return row;
        }

        // ---------- 记一笔 ----------
        private async System.Threading.Tasks.Task ShowEntryDialogAsync(FreqItem preset)
        {
            var isIncome = false;
            var category = Catalog.ExpenseCategories.First().Name;
            var currency = "CNY";
            var accountId = _store.Accounts.FirstOrDefault()?.Id.ToString() ?? "";

            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "记一笔",
                PrimaryButtonText = "保存",
                CloseButtonText = "取消",
                Content = new StackPanel { Spacing = 10 },
            };
            var content = (StackPanel)dialog.Content;

            // 常用商品快捷区
            if (_store.FreqItems.Count > 0)
            {
                content.Children.Add(Text("常用商品 · 点一下直接记账", FontWeights.Normal, 12, Gray));
                foreach (var item in _store.FreqItems)
                {
                    var quick = new Border { Background = new SolidColorBrush(Light), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 2, 0, 2) };
                    var qrow = new Grid();
                    qrow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    qrow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    var qi = new FontIcon { Glyph = Catalog.Category(item.Category, item.IsIncome).Glyph, Foreground = new SolidColorBrush(Accent), Margin = new Thickness(0, 0, 10, 0) };
                    var qm = new StackPanel();
                    qm.Children.Add(Text(item.Name, FontWeights.SemiBold, 14));
                    qm.Children.Add(Text($"{item.Category} · {AmountText(item.Currency, item.Amount, item.IsIncome)}", FontWeights.Normal, 12, Gray));
                    Grid.SetColumn(qi, 0);
                    Grid.SetColumn(qm, 1);
                    qrow.Children.Add(qi);
                    qrow.Children.Add(qm);
                    quick.Child = qrow;
                    quick.Tapped += (s, e) => RecordFreq(item);
                    content.Children.Add(quick);
                }
                content.Children.Add(Text("或手动填写", FontWeights.Normal, 12, Gray));
            }

            // 支出 / 收入
            var typeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            var rbExp = new RadioButton { Content = "支出", IsChecked = true, GroupName = "entryType" };
            var rbInc = new RadioButton { Content = "收入", GroupName = "entryType" };
            rbExp.Checked += (s, e) => { isIncome = false; category = Catalog.ExpenseCategories.First().Name; };
            rbInc.Checked += (s, e) => { isIncome = true; category = Catalog.IncomeCategories.First().Name; };
            typeRow.Children.Add(rbExp);
            typeRow.Children.Add(rbInc);
            content.Children.Add(typeRow);

            var amountBox = new TextBox { PlaceholderText = "金额", InputScope = new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } } };
            var productBox = new TextBox { PlaceholderText = "购买商品" };
            var buyerBox = new TextBox { PlaceholderText = "购买人" };
            var noteBox = new TextBox { PlaceholderText = "备注（可选）" };

            var catCombo = new ComboBox { PlaceholderText = "分类" };
            RefreshCatCombo(catCombo, isIncome);

            var curCombo = new ComboBox { PlaceholderText = "币种" };
            foreach (var c in Catalog.Currencies) curCombo.Items.Add($"{c.Symbol} {c.Label}");
            curCombo.SelectedIndex = 0;
            curCombo.SelectionChanged += (s, e) => currency = Catalog.Currencies[curCombo.SelectedIndex].Code;

            var accountPanel = new StackPanel { Spacing = 4 };
            content.Children.Add(Text("选择账户", FontWeights.Normal, 12, Gray));
            if (_store.Accounts.Count == 0)
            {
                accountPanel.Children.Add(Text("还没有账户，先到「账户」页添加", FontWeights.Normal, 12, Gray));
            }
            else
            {
                foreach (var acc in _store.Accounts)
                {
                    var rb = new RadioButton { Content = acc.DisplayName(), GroupName = "entryAccount", IsChecked = acc.Id.ToString() == accountId };
                    rb.Checked += (s, e) => accountId = acc.Id.ToString();
                    accountPanel.Children.Add(rb);
                }
            }

            content.Children.Add(amountBox);
            content.Children.Add(catCombo);
            content.Children.Add(productBox);
            content.Children.Add(buyerBox);
            content.Children.Add(accountPanel);
            content.Children.Add(curCombo);
            content.Children.Add(noteBox);

            catCombo.SelectionChanged += (s, e) => category = (string)catCombo.SelectedItem;

            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return;

            if (!double.TryParse(amountBox.Text, out var amount) || amount <= 0) return;
            var entry = new Entry
            {
                Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Category = category,
                Product = productBox.Text?.Trim() ?? "",
                Buyer = buyerBox.Text?.Trim() ?? "",
                AccountId = accountId,
                Currency = currency,
                Amount = amount,
                IsIncome = isIncome,
                Note = noteBox.Text?.Trim() ?? "",
                Date = DateTime.Now.ToString("MM-dd HH:mm"),
            };
            _store.Entries.Insert(0, entry);
            _store.SaveEntries();
            RefreshBill();
        }

        private static void RefreshCatCombo(ComboBox combo, bool isIncome)
        {
            combo.Items.Clear();
            var src = isIncome ? Catalog.IncomeCategories : Catalog.ExpenseCategories;
            foreach (var c in src) combo.Items.Add(c.Name);
            combo.SelectedIndex = 0;
        }

        // ---------- 账户 ----------
        private async System.Threading.Tasks.Task ShowAccountDialogAsync()
        {
            var type = "bank";
            var bank = Catalog.Banks.First();
            var last4 = "";
            var name = "";

            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "添加账户",
                PrimaryButtonText = "保存账户",
                CloseButtonText = "取消",
                Content = new StackPanel { Spacing = 10 },
            };
            var content = (StackPanel)dialog.Content;

            var typeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            var rbBank = new RadioButton { Content = "银行卡", IsChecked = true, GroupName = "accType" };
            var rbWx = new RadioButton { Content = "微信", GroupName = "accType" };
            var rbZfb = new RadioButton { Content = "支付宝", GroupName = "accType" };
            var rbBus = new RadioButton { Content = "羊城通", GroupName = "accType" };
            typeRow.Children.Add(rbBank);
            typeRow.Children.Add(rbWx);
            typeRow.Children.Add(rbZfb);
            typeRow.Children.Add(rbBus);
            content.Children.Add(typeRow);

            var bankCombo = new ComboBox { PlaceholderText = "选择银行" };
            foreach (var b in Catalog.Banks) bankCombo.Items.Add(b);
            bankCombo.SelectedIndex = 0;
            var last4Box = new TextBox { PlaceholderText = "银行卡尾号（后 4 位）", InputScope = new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } }, MaxLength = 4 };
            var nameBox = new TextBox { PlaceholderText = "账户名" };

            var bankBlock = new StackPanel { Spacing = 10 };
            bankBlock.Children.Add(bankCombo);
            bankBlock.Children.Add(last4Box);

            rbBank.Checked += (s, e) => { type = "bank"; SwitchBlock(content, bankBlock, nameBox, true); };
            rbWx.Checked += (s, e) => { type = "wechat"; nameBox.PlaceholderText = "微信账户名"; SwitchBlock(content, bankBlock, nameBox, false); };
            rbZfb.Checked += (s, e) => { type = "alipay"; nameBox.PlaceholderText = "支付宝账户名"; SwitchBlock(content, bankBlock, nameBox, false); };
            rbBus.Checked += (s, e) => { type = "yangchengtong"; nameBox.PlaceholderText = "羊城通卡名"; SwitchBlock(content, bankBlock, nameBox, false); };

            content.Children.Add(bankBlock);
            content.Children.Add(nameBox);
            nameBox.Visibility = Visibility.Collapsed;

            bankCombo.SelectionChanged += (s, e) => bank = (string)bankCombo.SelectedItem;
            last4Box.TextChanged += (s, e) => last4 = new string(last4Box.Text.Where(char.IsDigit).Take(4).ToArray());
            nameBox.TextChanged += (s, e) => name = nameBox.Text;

            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return;

            bool valid = type == "bank" ? last4.Length == 4 : !string.IsNullOrWhiteSpace(name);
            if (!valid) return;

            _store.Accounts.Add(new Account
            {
                Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Name = name.Trim(),
                Type = type,
                Bank = bank,
                Last4 = last4,
                Currency = "CNY",
            });
            _store.SaveAccounts();
            RefreshAccount();
        }

        private static void SwitchBlock(StackPanel content, StackPanel bankBlock, TextBox nameBox, bool isBank)
        {
            bankBlock.Visibility = isBank ? Visibility.Visible : Visibility.Collapsed;
            nameBox.Visibility = isBank ? Visibility.Collapsed : Visibility.Visible;
        }

        // ---------- 常用商品 ----------
        private async System.Threading.Tasks.Task ShowFreqDialogAsync()
        {
            var isIncome = false;
            var category = Catalog.ExpenseCategories.First().Name;
            var currency = "CNY";

            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "添加常用商品",
                PrimaryButtonText = "保存常用商品",
                CloseButtonText = "取消",
                Content = new StackPanel { Spacing = 10 },
            };
            var content = (StackPanel)dialog.Content;
            content.Children.Add(Text("金额、分类先存好，支付方式记账时再选", FontWeights.Normal, 12, Gray));

            var typeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            var rbExp = new RadioButton { Content = "支出", IsChecked = true, GroupName = "freqType" };
            var rbInc = new RadioButton { Content = "收入", GroupName = "freqType" };
            rbExp.Checked += (s, e) => { isIncome = false; category = Catalog.ExpenseCategories.First().Name; };
            rbInc.Checked += (s, e) => { isIncome = true; category = Catalog.IncomeCategories.First().Name; };
            typeRow.Children.Add(rbExp);
            typeRow.Children.Add(rbInc);
            content.Children.Add(typeRow);

            var nameBox = new TextBox { PlaceholderText = "商品名称（如：午餐、地铁）" };
            var amountBox = new TextBox { PlaceholderText = "金额", InputScope = new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } } };
            var catCombo = new ComboBox { PlaceholderText = "分类" };
            RefreshCatCombo(catCombo, false);
            var curCombo = new ComboBox { PlaceholderText = "币种" };
            foreach (var c in Catalog.Currencies) curCombo.Items.Add($"{c.Symbol} {c.Label}");
            curCombo.SelectedIndex = 0;
            var noteBox = new TextBox { PlaceholderText = "备注（可选）" };

            content.Children.Add(nameBox);
            content.Children.Add(amountBox);
            content.Children.Add(catCombo);
            content.Children.Add(curCombo);
            content.Children.Add(noteBox);

            catCombo.SelectionChanged += (s, e) => category = (string)catCombo.SelectedItem;
            curCombo.SelectionChanged += (s, e) => currency = Catalog.Currencies[curCombo.SelectedIndex].Code;

            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return;

            if (!double.TryParse(amountBox.Text, out var amount) || amount <= 0 || string.IsNullOrWhiteSpace(nameBox.Text)) return;

            _store.FreqItems.Add(new FreqItem
            {
                Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Name = nameBox.Text.Trim(),
                Category = category,
                Currency = currency,
                Amount = amount,
                IsIncome = isIncome,
                Note = noteBox.Text?.Trim() ?? "",
            });
            _store.SaveFreq();
            RefreshFreq();
        }

        // ---------- 归档 ----------
        private async System.Threading.Tasks.Task ExportAsync()
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                DefaultFileExtension = ".json",
                SuggestedFileName = "bookkeeper-" + DateTime.Now.ToString("yyyyMMdd-Hmm"),
            };
            picker.FileTypeChoices.Add("记账归档", new List<string> { ".json", ".m3bk" });
            var file = await picker.PickSaveFileAsync();
            if (file == null) return;
            await FileIO.WriteTextAsync(file, _store.BuildArchive());
        }

        private async System.Threading.Tasks.Task ImportAsync()
        {
            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            };
            picker.FileTypeFilter.Add(".json");
            picker.FileTypeFilter.Add(".m3bk");
            picker.FileTypeFilter.Add("*");
            var file = await picker.PickSingleFileAsync();
            if (file == null) return;
            var text = await FileIO.ReadTextAsync(file);
            _store.ImportArchive(text);
            RefreshAll();
        }
    }
}