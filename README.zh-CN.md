<h1 align="center"><img src="./screenshots/lm-stud.svg" width="100%" alt="LM Stud"></h1>

<p align="center">
  <strong>在 Windows 上跑个本地大模型，再给它找个抬杠的搭档。</strong>
</p>

<p align="center">
  <a href="https://github.com/CommanderLake/LMStud/releases"><strong>下载 Windows 版</strong></a> ·
  <a href="#第一次聊天">第一次聊天</a> ·
  <a href="#本地-api">本地 API</a> ·
  <a href="#从源码构建">从源码构建</a> ·
  <a href="./README.md">English</a>
</p>

**LM Stud** 是一款 WinForms 桌面应用，通过 `llama.cpp` 在你的电脑上运行 GGUF 模型。你可以离线聊天、粘贴截图，也可以让两个模型轮流发言。手头只有一个模型？让它一人分饰两角。

Windows 7 及以上版本 · x64 · .NET Framework 4.8 · 无 Electron · 无遥测

> **本指南以 `master` 分支为准。** 聊天存档、压缩推理上下文、按槽选择设备和 DSpark/DFlash2 推测解码都是 [R52](https://github.com/CommanderLake/LMStud/releases/tag/R52) 之后新增的功能。如果下载的版本没有这些选项，可以[从源码构建](#从源码构建)。

## 第一次聊天

1. 解压 Windows 版，运行 `LM Stud.exe`。如需 NVIDIA 加速，请使用该版本发行说明中指定的 CUDA 插件。
2. 在**设置**中，把**模型文件夹**设为存放 GGUF 的目录，点击**应用**。
3. 在**模型管理**中选中模型，点击**加载到主槽**。切换到**聊天**，输入消息，按 **Enter** 发送。

**还没有模型？** 在第 2 步选择一个已有的目录，然后到 **Hugging Face** 页搜索聊天或指令微调模型。选中仓库和 GGUF 文件后点击**下载**。分片模型只需选一次，程序会下载全部分片。替换文件前，程序会根据 Hugging Face 提供的文件大小和 SHA-256 校验值（如有）逐一验证各分片。

### 只有一个按钮的电梯

楼有十层，电梯里却只有一个按钮。你怎么去七楼？

![LM Stud 中的单按钮电梯对话，输入框里留着乘客还没发出的追问](./screenshots/Chat-CN.jpg)

保存示例对话 [one-button.zh-CN.lmchat](./examples/one-button.zh-CN.lmchat?raw=true)，通过**聊天 → 恢复聊天**打开。乘客的下一个问题已经写在输入框里了。按 **Enter** 看看你的模型怎么回答，也可以改写问题，试试另一种设计思路。

## 让乘客自己挑毛病

每个**槽**都可以有自己的名称、用途和系统提示词。让 `main` 负责设计电梯，再给它安排一位挑剔的乘客。

1. 先保存想保留的对话，再点击**重置**。进入**模型管理 → 槽**，名称填 `passenger`，来源选**本地**。可以用刚才的 GGUF，也可以换一个模型。
2. 新槽的用途只勾选**辩证**。勾选**系统提示词**旁的**覆盖**，填入下面这段话。

   > 你是电梯里的乘客。每轮找出新方案的一个漏洞，用一句话说明，再请设计师解决。

3. 点击**新增**，再点击**加载槽**。回到**聊天**，勾选**辩证推理**，发送下面的问题。两个槽会轮流发言，点击**停止**即可暂停。

   > 给一栋十层楼设计一部电梯。轿厢里只有一个按钮，没有屏幕，也不能用语音控制。用两句话说明设计，每次乘客提出异议时都要修改方案。

要是双方一致建议你走楼梯，该换个模型了。

如果两个本地槽使用同一个 GGUF 且加载设置一致，模型权重只需加载一份。每个槽仍有独立的上下文和 KV 缓存，记得为两份缓存预留空间。不同槽还可以并行生成。

[查看槽配置](./screenshots/Models-CN.jpg) · [查看设置](./screenshots/Settings-CN.jpg) · [浏览 GGUF](./screenshots/Huggingface-CN.jpg)

## 聊到一半，想换个思路？

- **从中途重试。** 可以编辑消息、从之前的某一轮重新生成，或先用**聊天 → 导出聊天**保存原来的对话。`.lmchat` 文件还包含输入框里的草稿、工具交互和嵌入的本地图片。分享前请检查内容。
- **给上下文腾地方。** 本地模型空闲时，使用**聊天 → 压缩推理上下文**，可以从模型上下文中移除已完成的推理内容。聊天记录里仍然能看到原文，状态栏会显示节省的词元数。使用前请先关闭辩证推理。
- **长对话也能轻松翻阅。** 滚动时，程序只渲染可见的消息。在**视图**里可以分别调整**聊天框**和**输入框**的字号与自动换行。

<details>
<summary><strong>看图、语音与模型设置</strong></summary>

- **看图** — 把匹配的 `mmproj*.gguf` 和文本模型放在同一目录，只保留一个投影文件。加载模型，确认状态栏出现 `[vision]`，再将图片粘贴或拖进输入框。对本地模型来说，网页图片链接仍是文本。
- **语音模型** — 在 **Hugging Face** 页选择**语音**可浏览 Whisper、Parakeet 和 Silero VAD 模型。可以按名称搜索、输入`作者名/仓库名`或粘贴仓库网址。清空搜索框后点击**搜索**即可返回推荐列表。
- **语音输入** — 在**设置 → 语音输入设置**中选择 Whisper 或 Parakeet 模型，在**设备**中选择 CPU 或某个 GPU，然后点击**应用**。LM Stud 根据文件自动识别引擎。使用 Parakeet 时，请从 [ggml-org/parakeet-GGUF](https://huggingface.co/ggml-org/parakeet-GGUF/tree/main) 下载 GGML 格式的 `.bin` 文件。语言和温度设置仅适用于 Whisper。所选 GPU 不可用时，语音转写会改用 CPU。基础 VAD 和 Silero VAD 始终使用 CPU。在聊天页勾选**语音输入**即可说话，勾选**语音合成**则由 Windows 朗读回复。
- **硬件** — 在**模型管理 → 槽**里为本地槽选择**自动**、**指定设备**或**不进行模型卸载**。点击**保存所选**并重新加载槽。GPU 层数、上下文大小、Flash Attention 和 K/V 缓存类型都可以在**设置**中调整。
- **KV 缓存** — 注意力头维度为 128 时，可试用 Q4_1 或 Q5_1。Q2_K 至 Q6_K 要求头维度是 256 的倍数。使用 K 系列量化或量化 V 缓存时，请将 **Flash Attention** 设为开启或自动。使用 K 系列量化，或在启用 Flash Attention 时使用 IQ4_NL，即使模型层在 GPU 上运行，K 和 V 缓存也都存放在 CPU 端。
- **单独配置模型** — 选中 GGUF 后，可以查看**元数据**、提取 Jinja 模板，或在**模型设置**里覆盖全局设置。系统提示词优先采用槽的覆盖值，其次是模型设置，最后才是全局设置。
- **推测解码** — 如果模型带有 MTP 头，将 **MTP 草稿词元数**设为正数。使用配套的 DSpark 或 DFlash2 GGUF 时，先选中目标模型，再到**模型设置 → 推测解码草稿模型**中选择草稿文件。外部草稿模型需要纯文本上下文。加载失败时，LM Stud 会说明原因并继续使用目标模型。

</details>

## 给模型配工具

先试试只读代码审查。在**设置 → 文件工具**中，把**基础路径**设为项目文件夹，勾选**列出目录**和**读取文件**，点击**应用**。然后问它 *“这个项目从哪里启动？给我看看入口文件和它调用的第一个函数。”*

支持流式输出的工具会在聊天中逐步显示结果。LM Stud 会保留每条结果对应的工具名和调用 ID。本地模型发出的工具调用如果无法解析，程序会把错误反馈给模型，让它重试。

**基础路径留空会让文件工具访问整个文件系统。** 创建文件、写入文件和命令提示符有各自的开关。命令提示符执行的命令不受文件工具基础路径的限制。

| 想让模型做什么 | 如何设置 |
| --- | --- |
| 有需要时请另一个模型复核 | 创建**本地**或 **API** 槽，勾选**工具**。槽名填 `reviewer` 时，默认工具名是 `ask_reviewer`。 |
| 调用 MCP 服务器的工具 | 在 **MCP** 槽中勾选**工具**，选择**流式 HTTP** 或**标准输入/输出 (stdio)**。点击**刷新工具**查看可用工具。 |
| 读取网址中的内容 | 启用**网页抓取工具**，获取预览和正文。单独的 Google 搜索工具依赖 [Custom Search JSON API](https://developers.google.com/custom-search/v1/overview)，Google 公布的停用日期为 2027 年 1 月 1 日。 |

<details>
<summary><strong>文件工具的限制和分页规则</strong></summary>

- `list_directory` 默认返回 200 项，递归深度默认为 4。每次最多返回 1,000 项，条目 JSON 最多占 16 KiB，递归深度上限为 32。若 `truncated` 为真，将 `offset` 设为 `next_offset` 并保持其他参数不变即可翻页。`total_entries` 尚未确定时，`entries_seen` 表示已知的最小数量。分页按文件系统顺序进行，两次请求之间的目录变化可能影响分页结果。
- 递归列出目录时，常见的构建和依赖目录只显示名称。把 `include_generated` 设为 `true` 或直接列出该目录即可查看内容。遍历时会跳过 `.git` 和嵌套的目录重解析点。用 `search_files` 可以缩小搜索范围。
- `get_file_info` 返回文件元数据。对能识别且不超过 16 MiB 的文本文件，还会给出编码、换行符和文本统计信息。只要元数据时，设置 `include_text_stats: false`。路径不存在时返回 `exists: false`。旧编码也支持行统计，无法确定的单词数和字符数显示为 `null`。二进制文件、目录和重解析点会跳过文本分析。

</details>

## 本地 API

加载 `main` 后，在**设置 → API 服务器**中勾选**启用**并点击**应用**。默认地址为 `http://127.0.0.1:11434`，仅接受本机请求。在 PowerShell 5.1 中试一下。

```powershell
$api = 'http://127.0.0.1:11434/v1'
(Invoke-RestMethod "$api/models").data.id

$body = @{
    model = 'lmstud/main'
    input = '给只有一个按钮的电梯起个名字。只回复名字。'
    store = $false
} | ConvertTo-Json
$reply = Invoke-RestMethod -Method Post -Uri "$api/responses" `
    -ContentType 'application/json' -Body ([Text.Encoding]::UTF8.GetBytes($body))
$reply.output.content.text
```

服务器会列出当前的**聊天**槽和勾选了**服务器**的槽。向本地槽发送请求前，请先加载模型。需要局域网访问时，填入具体的**监听地址**和**访问令牌**。只要设置了令牌，客户端就必须发送 `Authorization: Bearer <token>`。

<details>
<summary><strong>流式输出、对话分支和外部 API</strong></summary>

- 向 `POST /v1/responses` 发送 `input`，或向 `POST /v1/chat/completions` 发送完整的 `messages` 数组。两者都支持通过 `stream: true` 启用服务器发送事件（SSE）。
- 想试两种结局？保存一次 Responses 回复，在同一个槽的两个后续请求中将 `previous_response_id` 都设为这条回复的 ID。`store: false` 会保留原回复，跳过本次追问的存储。[API example.bat](./API%20example.bat) 演示了连续两次请求，可通过 `LMSTUD_API_BASE`、`LMSTUD_API_MODEL` 和 `LMSTUD_API_TOKEN` 配置。
- 已保存的回复存放在内存中。用 `GET` 或 `DELETE` 访问 `/v1/responses/{id}` 可读取或删除回复。现有客户端也可以使用 `session_id`、`X-Session-Id` 和 `POST /v1/reset`。
- 本地槽支持文本、配有视觉投影文件时的内嵌图片，以及 `tool_choice` 为 `auto` 或 `none` 的函数工具。结构化输出和强制选择工具需要支持这些功能的上游模型。
- 用 LM Stud 作为**客户端**时，在**模型管理 → 槽**中添加 **API** 槽，填写服务商的基础 URL（包括路径前缀）、密钥和模型名。**自动**模式会先尝试 **Responses**，端点不可用时切换到 **Chat Completions**。发往该槽的请求会传给服务商。

</details>

## 从源码构建

<details>
<summary><strong>构建 x64 版 WinForms 应用和 Stud.dll</strong></summary>

请安装 Visual Studio 的“使用 C++ 的桌面开发”和“.NET 桌面开发”工作负载、.NET Framework 4.8 目标包、CMake 和 [vcpkg](https://learn.microsoft.com/en-us/vcpkg/get_started/get-started)。[Stud.vcxproj](./Stud/Stud.vcxproj) 指定了 v141 工具集和 Windows SDK 10.0.17763.0，可安装相应组件或重定向项目。

**1. 构建原生库。** 以 [llama.cpp v1.1.0](https://github.com/ggml-org/llama.cpp/releases/tag/v1.1.0) 为基准。使用 Inkling DFlash2 时，请选择包含 [llama.cpp #33073](https://github.com/ggml-org/llama.cpp/pull/33073) 的版本。在 VS 2022 的 x64 本机工具命令提示符中进入 llama.cpp 源码目录，运行以下命令。

```bat
cmake -S . -B build -A x64 -DBUILD_SHARED_LIBS=ON -DGGML_BACKEND_DL=ON ^
  -DGGML_NATIVE=OFF -DGGML_AVX2=ON -DGGML_BMI2=ON -DGGML_CUDA=OFF ^
  -DLLAMA_BUILD_COMMON=ON -DLLAMA_BUILD_TOOLS=ON -DLLAMA_BUILD_TESTS=OFF ^
  -DLLAMA_BUILD_EXAMPLES=OFF -DLLAMA_BUILD_SERVER=OFF -DLLAMA_BUILD_UI=OFF
cmake --build build --config Release
```

此示例面向支持 AVX2 和 BMI2 的 CPU。若要使用 NVIDIA GPU，请安装兼容的 CUDA 工具包和驱动，并将 `GGML_CUDA` 设为 `ON`。头文件、导入库和 DLL 应来自同一次构建。

将 [whisper.cpp](https://github.com/ggml-org/whisper.cpp) 1.9.6 构建为 x64 动态库。请同时构建 `whisper` 和 `parakeet` 目标。Stud 会链接这两个导入库。用 vcpkg 安装其余静态依赖。

```bat
vcpkg install sdl2:x64-windows-static curl[openssl]:x64-windows-static
```

**2. 设置依赖路径。** 打开 [LM Stud.sln](./LM%20Stud.sln)，为测试项目还原 NuGet 包，选择 **Release** 和 **x64**。在 **Stud → 属性 → VC++ 目录**中，把 llama.cpp（包括 `common`、`ggml` 和 `tools\mtmd`）、whisper.cpp 和 vcpkg 的包含目录与库目录换成本机路径。每种构建配置都要单独检查。项目中的 `ReleaseCUDA12` 配置使用 llama.cpp 的 `RelWithDebInfo` 输出目录。

**3. 构建解决方案。** Stud 会将自身和通过 `llama.lib` 找到的运行库复制到 `LM Stud\bin\x64\Release`。把配套的 `whisper.dll` 放在 `LM Stud.exe` 旁边。如需使用 Parakeet，请将配套的 `parakeet.dll` 也放在此处。Stud 仅在需要时加载该文件。使用自定义输出目录时，请确认 `llama.dll`、`llama-common.dll`、`mtmd.dll`、`ggml*.dll` 以及需要的 CUDA DLL 也在该目录下。

</details>

## 许可证

Copyright (c) 2026 CommanderLake  
保留所有权利。

除下述允许情形外，不授予复制、再分发、发布、再许可或分享本软件及其任何修改版本（无论源码还是编译产物）的权利。

你可以下载、克隆、查看、修改、编译并私下使用源码与官方发布版本，仅限个人或内部用途。

不允许公开再分发。这包括但不限于：在其他仓库发布副本或修改版、创建镜像、分享发布文件，或向第三方分发编译产物。

### 免责声明

本软件按“原样”提供，不附带任何明示或暗示担保，  
包括但不限于适销性、特定用途适用性与不侵权担保，在法律允许的最大范围内适用。
