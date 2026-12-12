# 记账本 · Windows 10 MDL2（UWP）

Windows 10 原生 UWP（WinUI 2 内置控件栈）实现的记账本，界面是系统自带的 MDL2 视觉规范，不是手写高仿。功能与 Android 版一致：记账、账单详情、常用商品、账户、币种、归档导出/导入。

> 本仓库与 [BookkeeperM3-Android](https://github.com/kmh888-creator/BookkeeperM3-Android)、[BookkeeperM3-iOS](https://github.com/kmh888-creator/BookkeeperM3-iOS) 相互独立，互不干扰。

## 功能

- **记账**：支出 / 收入，金额、分类、支付账户、币种一次录完
- **账单详情**：点任意一笔查看完整信息与支付账户
- **常用商品**：存成模板，记账页一键带入；不含支付方式（记账时再选）、不含购买人
- **账户**：银行卡（选银行 + 尾号 4 位）、微信、支付宝、羊城通，以及名称账户
- **归档**：导出 `.json` / `.m3bk`，在另一台装了本软件的设备上导入，合并读取账目、账户与常用商品；归档 schema 与 Android 端一致，可跨端互导

## 工程结构

```
BookkeeperMDL2/
├── App.xaml / App.xaml.cs          # 应用入口
├── MainPage.xaml / MainPage.xaml.cs # 四页 Pivot、列表、对话框、归档
├── Models/Models.cs                 # 账单、账户、常用商品、分类/币种/银行目录
├── Services/Store.cs                # LocalSettings 存储与归档序列化
├── Package.appxmanifest             # UWP 包清单
├── Assets/                          # 启动磁贴与图标
└── BookkeeperMDL2.csproj
```

## 技术栈

- C# / UWP（TargetPlatform 10.0.19041，min 10.0.17763）
- 原生 UWP 控件：Pivot、CommandBar、ListView 等价面板、ContentDialog、RadioButton、ComboBox、TextBox、FileSavePicker / FileOpenPicker
- Newtonsoft.Json 做归档序列化
- 数据存于 `ApplicationData.Current.LocalSettings`，无网络权限、无统计埋点

## 本地编译（需要 Windows + VS2022，含 UWP 开发工作负载）

```powershell
nuget restore BookkeeperMDL2.sln
msbuild BookkeeperMDL2.sln /p:Configuration=Release /p:Platform=x64 /p:AppxPackage=true
```

CI 在 Windows runner 上产出未签名 MSIX，见 Releases。

## 关于签名

CI 产出的是**未签名**包，不能直接侧载安装，需要用自己的证书重签，或通过 TestFlight 式的企业 / 个人分发渠道安装。
