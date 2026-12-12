# Token 用量监控（TokenViewerExtension）

基于 PowerToys 命令面板的 DeepSeek Token 消耗监控扩展。配置一次 API Key 和平台 Token 后，即可在命令面板中查看 token 用量、请求次数、消费金额与官方图表。

扩展包含三个模块：

- Token 用量监控（📊）：今日总计、用量详情、官方用量、图表
- 账户监控（💳）：账户余额、今日用量与请求数、官方图表
- 用量诊断（🔍）：检查配置与连接，定位为什么没有数据

## 安装和更新

请先安装 [Microsoft PowerToys](https://learn.microsoft.com/windows/powertoys/command-palette/finding-and-installing-extensions) 并启用命令面板。扩展支持 Windows x64 与 ARM64，保留原有的 COM 激活方式。直接启动只会显示使用说明。

从 [Microsoft Store 安装 TokenViewerExtension](https://apps.microsoft.com/detail/9PGSWBCSXK32)，已有用户可在商店库中检查更新。也可使用商店产品 ID 安装：

~~~powershell
winget install --id 9PGSWBCSXK32 --source msstore
~~~

打开命令面板并执行 Reload，或重启 PowerToys。扩展不会替换 PowerToys。不要在同一台机器上混装 GitHub 的旧版 EXE 与商店版。

## 快速开始

1. 打开命令面板 → 扩展设置（齿轮图标）→ Token 用量监控
2. 填入 DeepSeek API Key（仅查询余额时需要）
3. 填入 DeepSeek 官方平台 Token（查看用量用，获取方法见下一节）
4. 打开「用量诊断」→ 点击「测试 DeepSeek 官方平台 官方接口」→ 显示"拉取成功：N 天数据"即完成配置

## 平台登录凭证

平台用量依赖非公开接口，可能因平台改版或登录过期而不可用。仅在你信任的个人设备配置自己的凭证。不要把浏览器登录凭证、设置文件或账户截图发到 Issues。只用余额功能可以不填写平台 Token。

## 使用说明

- token 消耗来自 DeepSeek 官方平台（约 5 分钟延迟），配置平台 Token 后自动同步
- 官方数据包含：按天/按模型用量、输入/输出/缓存 token、请求次数、消费金额（可用时）、账户余额
- 图表页展示每日用量柱状图与模型占比；按天数据官方尚未更新时，先显示月度汇总
- 诊断页的「测试官方接口」可验证 Token 是否有效

## 常见问题

**为什么显示 0？**

token 消耗来自官方平台数据，需要配置「DeepSeek 官方平台 Token」（与 API Key 是两回事）。未配置或数据未拉取时用量显示为 0。打开「用量诊断」页即可看到各数据源的配置状态。

**数据保存在哪里？**

扩展自己的设置副本保存在 %LOCALAPPDATA%\TokenViewerExtension\settings.json。新版使用 Windows 当前用户数据保护（DPAPI），首次读取会尝试迁移旧配置。命令面板宿主可能另存设置。详见 [隐私说明](PRIVACY.md)。

**官方接口会失效吗？**

平台内部接口可能随时变更，失效时诊断页显示错误提示，复制功能仅包含本地生成的统计摘要；Token 过期时重新获取即可。

## 已知限制

- 官方数据约有 5 分钟延迟；按天明细可能滞后，此时显示月度汇总
- 消费金额与费用为估算值，仅供参考
- 扩展与微软、PowerToys、DeepSeek 无隶属关系，使用平台内部接口为实验性功能，风险自负

## 维护版本 0.0.4

商店包版本为 2026.1212.1.0。修复启动与手动刷新、账户切换、月度回退和区域小数解析。商店实际可用版本取决于微软审核进度。

在 Windows 上使用 .NET 10 SDK 和 Windows SDK 10.0.26100，在仓库根目录运行：

~~~powershell
dotnet run --project tests/Smoke.csproj -c Release -p:Platform=x64
foreach ($arch in 'x64','arm64') {
    dotnet build TokenViewerExtension/TokenViewerExtension.csproj -c Release -p:Platform=$arch -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false "-p:AppxPackageDir=AppPackages/$arch/"
}
./Bundle-Store.ps1 -MakeAppx (Get-Command makeappx.exe).Source
~~~

打包脚本检查两种架构的商店身份、COM 激活和运行时文件。生成的未签名 MSIXBundle 供 Partner Center 提交使用。

## 许可

本项目以 MIT 许可证开源（见 LICENSE）。
