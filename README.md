# SmartTeachTool

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Assets/Applogo/white.png">
    <img src="Assets/Applogo/black.png" width="144" alt="SmartTeachTool Logo">
  </picture>
</p>

<p align="center">
  <strong>SmartTeachPen 插件体系与扩展工具集</strong>
</p>

<p align="center">
  <a href="https://github.com/HelloBang-Dev/SmartTeachTool/releases">
    <img src="https://img.shields.io/github/v/release/HelloBang-Dev/SmartTeachTool" alt="Release">
  </a>
  <a href="https://github.com/HelloBang-Dev/SmartTeachTool/blob/main/LICENSE">
    <img src="https://img.shields.io/github/license/HelloBang-Dev/SmartTeachTool" alt="License">
  </a>
  <a href="https://github.com/HelloBang-Dev/SmartTeachTool/issues">
    <img src="https://img.shields.io/github/issues/HelloBang-Dev/SmartTeachTool" alt="Issues">
  </a>
  <a href="https://github.com/HelloBang-Dev/SmartTeachTool/stargazers">
    <img src="https://img.shields.io/github/stars/HelloBang-Dev/SmartTeachTool" alt="Stars">
  </a>
</p>

SmartTeachTool，简称 **STT**，是 SmartTeachPen 的插件开发与扩展工具项目。它提供统一的插件接口、生命周期管理、配置持久化、UI 注册和事件通信能力，用于扩展课堂批注、点名、天气、语音、尺规等教学功能。

## 项目定位

SmartTeachTool 不替代 SmartTeachPen 主程序，而是作为插件体系的基础层，帮助开发者以模块化方式为 SmartTeachPen 添加新功能。

- 插件可独立开发、编译和加载
- 功能模块之间通过统一接口通信
- 插件配置可独立保存与恢复
- 支持按需启用、停用和卸载
- 保持主程序轻量，降低功能耦合

## 功能特性

- **统一插件接口**：定义插件初始化、启动、停止和卸载流程
- **生命周期管理**：支持加载、启用、停用、异常处理与资源释放
- **UI 扩展**：支持注册工具栏、设置页、浮层和快捷入口
- **事件通信**：提供主程序与插件、插件与插件之间的消息传递
- **配置管理**：支持插件独立配置、默认值、导入导出和持久化
- **权限控制**：可按插件声明所需能力，减少不必要的系统访问
- **日志与诊断**：记录插件加载、异常、调用和性能信息
- **示例插件**：提供基础插件模板，便于快速开发

## 支持的扩展方向

- 课堂点名与名单管理
- 语音朗读、TTS 与课堂互动
- 天气、时间、课程信息等桌面组件
- 尺规、图形、公式、学科工具
- 课件增强、投屏、截图与录屏
- 自定义快捷操作和教学工具面板

## 截图预览

> 将截图放入 `Assets/Screenshots/` 目录后，取消下面的注释即可。

<!--
<p align="center">
  <img src="Assets/Screenshots/plugin-manager.png" width="80%" alt="插件管理界面">
</p>
-->

## 快速开始

### 环境要求

- .NET 8 SDK
- Windows 10/11
- Visual Studio 2022 或 Visual Studio 2026
- SmartTeachPen 主程序

### 获取源码

```bash
git clone https://github.com/HelloBang-Dev/SmartTeachTool.git
cd SmartTeachTool
