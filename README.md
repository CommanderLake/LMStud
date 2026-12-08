# LM Stud

> Local LLMs minus the lard.
>
> A fast, slightly unhinged WinForms client for `llama.cpp`, `whisper.cpp`, tools, API models and now entire little committees of models arguing with each other.
>
> **Zero Electron. Zero telemetry. Zero cloud dependency unless you deliberately point it at one.**

LM Stud is a Windows desktop program for running and orchestrating local language models without wrapping the whole thing in a browser pretending to be an operating system. It can chat with local GGUF models, call APIs, expose its own API server, run tools, search and fetch web pages, use speech input/output and route work through multiple model slots.

It runs on Windows 7 and later, because perfectly good old machines deserve to hallucinate too.

R48 is the big slot-system release. If older LM Stud was a local chat client with tools, this version is much closer to a tiny model switchboard.

---

## R48 Headliners

| What changed | Why it matters |
| --- | --- |
| **Slot system** | Create Local, API and MCP slots, then mark them for Chat, Dialectic, Tool or API Server use. |
| **Multiple loaded models** | Different models can be loaded at the same time and generate in parallel. |
| **Shared local weights** | Multiple slots using the same local model share weights, so memory use does not multiply just because you gave the same model more jobs. |
| **llama.cpp v1.1.0** | Official release baseline with MTP and Inkling DSpark support. |
| **KV cache type selection** | Pick cache types including Q4_0, Q5_0 and Q8_0. |
| **Multiple API formats** | Parses OpenAI Responses, Chat Completions, Anthropic, Ollama and Gemini-style responses. |
| **Streaming tool output** | Some tools can stream their output into the chat/API flow instead of waiting in silence. |
| **Dialectic relay** | Let 2 local slots talk to each other, optionally with different models and system prompts. Civilised debate optional. |

---

## What It Does

| Area | Features |
| --- | --- |
| **Local chat** | Load GGUF models through `llama.cpp`, including vision models, chat, edit messages, regenerate from earlier turns and view thinking output when the model provides it. |
| **Model slots** | Configure slots for local models, API models, tool models and API-server routing. The active chat slot is separate from slots used as tools or dialectic partners. |
| **Tools** | Date/time, Google search, webpage fetch, file listing/search/read/write/patch tools and command prompt tools. |
| **API client** | Talk to external model APIs and handle tool calls client-side. |
| **API server** | Expose LM Stud through API endpoints and route requests to eligible slots. |
| **Templates** | Export Jinja chat templates from models that contain them. |
| **Hugging Face** | Search and download models from inside the program. |
| **Speech** | Optional `whisper.cpp` speech input and text-to-speech workflow. |
| **UI sanity** | No Electron. No telemetry. No startup ceremony. Just a WinForms program that gets on with it. |

---

## The Slot System, In Human Terms

Slots are named endpoints inside LM Stud. A slot can be a local model, a remote/API model, or an MCP tool server. Each slot can then be given one or more jobs:

| Slot use | Meaning |
| --- | --- |
| **Chat** | The slot used for your normal conversation. |
| **Dialectic** | A local slot that can participate in relay-style model-to-model conversation. |
| **Tool** | A model slot exposed as a callable tool, so one model can ask another model for help. |
| **API Server** | A slot that LM Stud can route incoming API server requests to. |

The fun bit: slots can generate in parallel and if 2 local slots point at the same model file, LM Stud shares the model weights. You can give one model multiple roles without paying the full memory cost repeatedly.

Local slots can select the devices used for model offload under **Models → Slots → Local**. Choose **Automatic**, select one or more devices, or choose **No model offload**. Save the slot and load it to apply the device choice.

---

## Screenshots

| Chat | Settings | Models | Hugging Face |
| :---: | :---: | :---: | :---: |
| ![Chat](./screenshots/Chat.PNG) | ![Settings](./screenshots/Settings.PNG) | ![Models](./screenshots/Models.PNG) | ![Huggingface](./screenshots/Huggingface.PNG) |

---

## Tools

LM Stud can give models a practical little toolbox:

| Tool family | Notes |
| --- | --- |
| **Web** | Google search, webpage preview and webpage text extraction. |
| **Files** | List directories, inspect file metadata and text statistics, search file names, read file lines, search file contents, create files, replace lines and apply patches. |
| **Command prompt** | Start a Windows command prompt session and execute commands through it. |
| **Model tools** | Local or API model slots can be called as tools by another model. |

File tools are scoped by a base path. If the base path is empty, the file tools can access the full filesystem. That is powerful, useful and exactly the sort of thing you should only enable for models you trust.

`list_directory` returns at most 200 entries by default, with a hard limit of 1,000 entries and 16 KiB of entry JSON per response. Recursive listings default to `max_depth: 4` and show common dependency/build directories (including `packages`, `node_modules`, `vendor`, `bin`, `obj`, `.vs` and virtual environments) without descending into them. Set `include_generated: true`, list one of these directories directly, or increase `max_depth` (up to 32) when needed. `.git` directories remain excluded and nested directory reparse points are not traversed.

Partial listings return a warning, counts of skipped directories, and `truncated: true` with `next_offset` when the output budget is reached. Continue using `offset: <next_offset>` with the same path and options, or narrow the path/use `search_files`. `total_entries` counts the view selected by those options; it is `null` while traversal is cut short, and `entries_seen` provides a lower bound. Paging uses filesystem order, so changes to the directory can shift pages. The tool stops traversal as soon as the budget is reached instead of counting an entire dependency tree first.

With **Read File** enabled, `get_file_info` accepts a `path` and returns its full path, name, extension, type, exact and readable size, creation/modification/access dates in UTC, and read-only/hidden/system attributes. Missing paths return `exists: false`. Set `include_text_stats: false` for metadata only.

For recognized source, config and document text files up to 16 MiB, it also reports encoding/BOM, lines, blank lines, whitespace-delimited words, Unicode character count, longest line, newline style/counts and the final newline. Character counts exclude the BOM and include line terminators; empty files have zero lines, and a final terminator adds no extra line. UTF-8 and BOM-marked UTF-16/UTF-32 are supported; legacy encodings retain line statistics with uncertain character/word counts set to `null`. Binary content, unknown file types, large files, directories and reparse points have an explicit skipped/unavailable reason. Reparse points are not opened for text analysis, and directory sizes are not calculated recursively.

Tool call and output JSON is prettified in the chat UI, because raw one-line JSON walls are bad for the soul.

---

## Google Search Setup

<details>
<summary>Click for Google Search tool setup</summary>

```text
1. Grab an API key
   https://console.cloud.google.com/apis/dashboard
   -> new project
   -> enable "Custom Search API"
   -> copy the key

2. Create a Search Engine ID
   https://programmablesearchengine.google.com/controlpanel/overview
   -> Add
   -> Search the entire web
   -> copy the cx ID

3. Paste both values in Settings -> Google Search Tool.

Google usually gives around 100 free queries per day. Spend them wisely,
or at least entertainingly.
```

</details>

---

## API Notes

Configure a remote model in **Models → Slots**. Choose **Responses**, **Chat Completions**, or **Auto**. Auto switches to Chat Completions when the upstream Responses endpoint is unavailable. Enter the provider's API base URL, including its path prefix if it has one. A host-only URL uses `/v1`. Gemini's OpenAI-compatible base, for example, ends in `/v1beta/openai/`.

Enable **API Server** in Settings to serve local or remote model slots. The default listener accepts requests from the same computer at `http://127.0.0.1:11434`. For LAN access, set **Listen host** to a specific local address and set **Bearer token**. Whenever a token is set, clients must send `Authorization: Bearer <token>`.

- Use `GET /v1/models` to list slot IDs such as `lmstud/main`.
- Send a full `messages` array to `POST /v1/chat/completions` or send `input` to `POST /v1/responses`. Both support server-sent events with `stream:true`.
- Chain Responses calls with `previous_response_id`. Each saved ID refers to that turn, so it can be used to fork a conversation. `store:false` keeps the new turn out of server storage and preserves the parent. The proxy also disables upstream storage for that request.
- Saved Responses are held in memory and can be read or deleted at `/v1/responses/{id}`. The `session_id` and `X-Session-Id` extensions and `POST /v1/reset` are available for existing clients.
- Local slots support text, inline images with a vision projector, and function tools with automatic tool choice. Features such as structured output and forced tool choice require a compatible upstream slot.

[API example.bat](./API%20example.bat) makes a Responses request and follows up without storing the second reply. Set `LMSTUD_API_BASE`, `LMSTUD_API_TOKEN`, or `LMSTUD_API_MODEL` to use a different address, token, or model slot.

---

## Build From Source

### Prerequisites

```text
- Windows 7 or later
- Visual Studio 2017 or later
  - Desktop development with C++
  - .NET desktop development
- .NET Framework 4.8 developer targeting pack or later
- Windows SDK 10.0.17763.0 or later
- CMake, for llama.cpp / whisper.cpp builds
- Optional NVIDIA CUDA toolkit + compatible driver, if using CUDA builds
```

### Build llama.cpp

Build from the [official llama.cpp v1.1.0 release](https://github.com/ggml-org/llama.cpp/releases/tag/v1.1.0).
Use the headers, import libraries, and DLLs from the same build.
Inkling tool argument schemas are enforced by LM Stud.

For the corrected Inkling DFlash2 behavior, use a release containing
[#33073](https://github.com/ggml-org/llama.cpp/pull/33073). If a selected draft
cannot load, LM Stud reports the reason and continues with the target model.

```text
1. Use Visual Studio 2022 or newer for an unmodified llama.cpp source build.
2. Check out tag v1.1.0 or download its source archive.
3. Open "x64 Native Tools Command Prompt for VS <version>".
4. cd to the llama.cpp folder.
5. Run:

   mkdir build && cd build

6. Configure:

   cmake .. -DBUILD_SHARED_LIBS=ON -DGGML_NATIVE=OFF -DGGML_BACKEND_DL=ON -DGGML_AVX2=ON -DGGML_BMI2=ON -DGGML_CUDA=ON -DGGML_CUDA_F16=ON -DLLAMA_CURL=OFF -DLLAMA_ALL_WARNINGS=OFF -DLLAMA_BUILD_COMMON=ON -DLLAMA_BUILD_TESTS=OFF -DLLAMA_BUILD_TOOLS=ON -DLLAMA_BUILD_EXAMPLES=OFF -DLLAMA_BUILD_SERVER=OFF -DLLAMA_BUILD_UI=OFF -DLLAMA_USE_PREBUILT_UI=OFF

7. Open build\llama.cpp.sln in Visual Studio and build Release.
```

For a CPU build, set `-DGGML_CUDA=OFF`.

### Copy Native Files

```text
1. Clone https://github.com/CommanderLake/LMStud
2. Adjust "VC++ Directories" in the Stud project so the paths match your
   local llama.cpp and whisper.cpp folders.
3. The Stud build stages the DLLs associated with llama.lib in VC++ Directories.
   With a custom output layout, copy the DLLs from your matching build to:

   <LMStud solution folder>\LM Stud\bin\x64\Release

4. For Debug builds, repeat the copy step with Debug paths.
5. For whisper.cpp voice input, build whisper.cpp similarly and copy only
   whisper.dll to the same LM Stud output folder.
```

The project currently uses Release for CUDA 10.2 and ReleaseCUDA12 for the CUDA 12.8 build.

### Vision Models

Local vision uses llama.cpp's `mtmd` library. Put the text-model GGUF and its matching
`mmproj*.gguf` projector in the same directory. When exactly one projector is present,
LM Stud loads it with the model and shows `[vision]` in the status bar.

Images attached from local files or data URLs are sent to the native model. HTTP image
links remain Markdown text for local models; remote API models may receive those URLs
directly when their API supports vision.

### Set Up vcpkg Dependencies

```text
1. Set up vcpkg:
   https://learn.microsoft.com/en-us/vcpkg/get_started/get-started

2. From a fresh Visual Studio command prompt:

   vcpkg install SDL2:x64-windows-static
   vcpkg install curl[openssl]:x64-windows-static

3. Open LM Stud.sln in Visual Studio.
4. Adjust "Include Directories" in the Stud project's "VC++ Directories"
   to your llama.cpp, whisper.cpp and vcpkg locations.
5. Build LM Stud.
```

---

## Settings Cheat Sheet

| Section | Useful knobs |
| --- | --- |
| **CPU Params / Batch** | Generation threads and batch threads. |
| **Common** | Context size, GPU layers, temperature and tokens to generate. |
| **Advanced** | NUMA strategy, repeat penalty, top-k/top-p, min-p, batch size and KV cache types. |
| **Slots** | Local/API/MCP slot setup, slot usage flags, per-slot system prompts and active chat selection. |
| **Tools** | Web tools, file tools, command prompt tools and model-tool routing. |
| **Voice** | Whisper model, wake word, VAD, frequency threshold and GPU toggle. |

---

## Philosophy

LM Stud is for people who want local models to feel like local software:

```text
fast to open
plain to inspect
cheap to idle
happy to run without accounts
dangerous only when you explicitly hand it dangerous tools
```

It is not trying to be a cloud platform in a trench coat. It is a desktop app with sharp edges, useful knobs and a suspiciously high tolerance for experimental model behaviour.

---

## License

Copyright (c) 2026 CommanderLake  
All rights reserved.

No right is granted to reproduce, redistribute, publish, sublicense, or share this software or any modified version of it, whether in source or compiled form, except as permitted below.

You may download, clone, view, modify, compile and use the source code and official releases privately for personal or internal use.

Public redistribution is not permitted. This includes, without limitation, posting copies or modified versions in other repositories, creating mirrors, sharing release files, or distributing compiled builds to third parties.

### Disclaimer

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT, TO THE MAXIMUM EXTENT PERMITTED BY LAW.
