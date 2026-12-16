# 守住方糖村

米洛和伙伴们生活在一张巨大的餐桌上。带着橡果守住村口，回村建造工坊、仓库和花圃，培养伙伴，一起抵御下一波虫群。

[下载 Windows 与 Android 试玩版](https://github.com/wxs-games/Defend-Sugarcube-Village/releases/latest) · [开发交接](HANDOFF.md) · [角色设定](Docs/MiniatureGarden/Village-Cast-Plan.md)

## 运行工程

使用 Unity 2022.3.62f3c1 打开仓库根目录，等待依赖和素材导入后，打开 [DefensePrototype.unity](Assets/Scenes/DefensePrototype.unity) 并进入 Play 模式。手机采用竖屏，Windows 可用鼠标操作。

## 项目结构

- Assets、Packages 和 ProjectSettings 包含游戏源码、运行素材、依赖与工程配置。
- Tools 包含美术、音频生成工具和验证脚本。部分工具依赖 Blender、Python、FFmpeg 或本地素材目录。
- Docs 和 ArtReferences 保存开发文档、制作源文件和预览素材。历史演示可能使用旧名称或旧版美术。

## 构建试玩版

在单独的工程副本中把 Tools/SugarcubePreview.cs 复制到 Assets/Editor，设置环境变量 SUGARCUBE_OUTPUT 为项目外的输出目录。使用安装了对应平台支持的 Unity 编辑器，传入 -batchmode -nographics -quit -projectPath 工程路径 -buildTarget Android -executeMethod SugarcubePreview.Build。Windows x64 改用 -buildTarget Win64。安卓试玩版使用本机调试签名，覆盖安装需使用相同的签名证书。

抖音小游戏使用 WebGL 和编辑器菜单 Tools/Douyin/Export Optimized Game。正式广告位通过环境配置注入。生成的构建、个人密钥和编辑器缓存不纳入代码仓库。
