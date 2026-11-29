# 数字孪生场景的 DeepSeek 诊断

每位使用者在自己的电脑上启动后端，需要 .NET 10 SDK。在项目目录打开 PowerShell，执行以下命令并保持终端打开。

```powershell
.\Tools\DeepSeekDiagnosis\Start.ps1
```

在 Unity 中打开并运行 `Assets/Scenes/MapScene_DigitalTwin.unity`。首次点击右下角「AI 诊断」时，在密码框粘贴自己的 API Key 并点击「保存」。设置会收起，之后只显示配置状态。要修改或删除时点击「更换 API Key」。选中一台充电桩后点击「开始诊断」。 [获取 DeepSeek API Key](https://platform.deepseek.com/api_keys)

Windows 凭据管理器为当前账户保存密钥，退出 Unity 再打开时会自动读取。其他平台仅在本次运行内保留密钥。仓库和场景里没有会随克隆或打包分发的用户密钥。

面板输入优先于启动终端中的 `DEEPSEEK_API_KEY` 环境变量。两处都未配置时会使用本地规则。加上 `-LocalOnly` 启动会始终使用本地规则。按 Ctrl+C 停止后端。模型默认使用 `deepseek-flash`，可通过环境变量 `DEEPSEEK_MODEL` 调整。

当前场景使用模拟数据。模型接收设备状态、温度、湿度和预警阈值，设备编号留在本机。告警等级由本地规则判定。缺少密钥或模型请求失败时，面板会标明本地规则及原因。
