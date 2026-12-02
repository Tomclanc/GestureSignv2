# 可选 AI 组件（18.4.16）

默认使用轻量 CPU 版：包含本地采样、训练、评分、纠错和 AI 否决，不携带 ONNX Runtime、DirectML、Windows ML 或 Windows SDK 投影。模型仍是原来的 16 特征分类器，训练数据、模型格式和判断阈值不变。

需要硬件加速时，在安装前选择 NPU / GPU / CPU 版。它保留 Windows ML 的 NPU → GPU → CPU 回退路径。Windows 提供程序仍按需下载；识别到设备不等于该模型能使用它。AMD 路径仍通过 CPU 参考分数保证判断一致。

两版默认复用系统安装的对应架构 .NET 11 Runtime，不再单独附带一份运行时。MSI / 便携主程序要求的 .NET 11 Desktop Runtime 已满足同架构 AI 引擎的要求。商店版自身携带的 .NET 不等于系统已安装共享运行时：使用 AI 前仍需安装对应架构的 .NET 11 Runtime。ARM64 Windows 的 AI 引擎需要 ARM64 运行时，即使前端通过 x64 模拟运行。

普通手势无需 AI。个人模型和训练样本只存于本机用户数据目录。升级当前后端可直接下载或导入新版；切换 CPU / Hardware 后端时先卸载组件。已安装的旧版可以在它原来所需的运行时上继续使用。新版 ZIP 需要带有配套目录和校验值的前端。

AMD 缓存仅清理生成的哈希目录，保留当前及最近一个旧版本，跳过链接和被占用的文件。不会清理样本、模型或 Windows 管理的系统提供程序。

## 构建与发布

需要 .NET 11 SDK。在 PowerShell 中运行：

```powershell
./installer/Build-IntentCatalog.ps1 -OutputDirectory ./publish/intent
```

该命令依次构建 x64 / ARM64 的 CPU / Hardware 四个包，并将各 ZIP 的实际长度及 SHA256 写入前端目录。输出目录必须全新。将同一次构建的四个 ZIP 发布到 `intent-dlc-v18.4.16`，再发布使用该目录构建的主程序。离线测试可直接导入同一次构建生成的 ZIP。

单独构建：

```powershell
./installer/Build-IntentDlc.ps1 -Backend Cpu -Architecture x64 -OutputDirectory ./publish/cpu
./installer/Build-IntentDlc.ps1 -Backend Hardware -Architecture x64 -OutputDirectory ./publish/hardware
```

特殊部署可添加 `-SelfContained` 生成带运行时的 `-standalone.zip`；须将其独立目录条目交付给对应前端，不能用它替换默认 ZIP。

CPU 包须通过 `tools/Test-IntentPackage.ps1` 的依赖检查及 8 MiB 解压体积上限。x64 还运行实际发布引擎自测、训练及后台生命周期测试；ARM64 在 x64 CI 上只验证构建和包结构，不声称完成设备测试。

## English

CPU is the default lightweight component and retains local training, scoring and AI veto. Select NPU / GPU / CPU before installation to retain hardware acceleration. Both packages require the matching architecture of the shared .NET 11 Runtime. Store users may need to install it separately. Earlier versions can keep using the runtime they were built for. Update the current backend in place, or uninstall the component to switch backends. Samples and models are preserved. Build all four archives and regenerate the catalog before building the matching application. Publish the four archives to `intent-dlc-v18.4.16` before publishing the frontend.
