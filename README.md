<h1 align="center"><img src="./screenshots/lm-stud.svg" width="100%" alt="LM Stud"></h1>

<p align="center">
  <strong>Run a local language model on Windows. Give it someone to argue with.</strong>
</p>

<p align="center">
  <a href="https://github.com/CommanderLake/LMStud/releases"><strong>Download for Windows</strong></a> ·
  <a href="#first-chat">First chat</a> ·
  <a href="#local-api">Local API</a> ·
  <a href="#build-from-source">Build from source</a> ·
  <a href="./README.zh-CN.md">简体中文</a>
</p>

**LM Stud** is a WinForms app that runs GGUF models on your PC using `llama.cpp`. Chat offline, paste a screenshot, or put two models in the same conversation. You can even give one model both parts.

Windows 7 or later · x64 · .NET Framework 4.8 · No Electron · No telemetry

> **This guide follows `master`.** Chat archives, reasoning compaction, per-slot device selection and DSpark/DFlash2 drafting landed after [R52](https://github.com/CommanderLake/LMStud/releases/tag/R52). If your download lacks these features, [build from source](#build-from-source).

## First chat

1. Extract the Windows build and run `LM Stud.exe`. For NVIDIA acceleration, use the CUDA plug-in listed in that build's release notes.
2. In **Settings**, point **Models folder** at the folder containing your GGUF and click **Apply**.
3. Open **Models**, select the model and click **Load Into Main**. In **Chat**, type a message and press **Enter**.

**Need a model?** Pick an existing folder in step 2, then search the **Hugging Face** tab for a chat or instruct model. Select a repository and a GGUF, then click **Download**. LM Stud downloads all parts of a split GGUF together. Before replacing any files, it checks each part against the file size and SHA-256 checksum when Hugging Face provides them.

### The one-button lift

A ten-storey building. One button inside the lift. How do you get to the seventh floor?

![LM Stud showing the one-button lift conversation and the passenger’s unsent question](./screenshots/Chat.PNG)

Save [one-button.lmchat](./examples/one-button.lmchat?raw=true) and open it with **Chat → Restore Chat**. The passenger's next question is already in the input box. Press **Enter** to see how your model handles it, or edit the question and take the design in a different direction.

## Let the passenger talk back

A **slot** gives a model a name, a job and a system prompt. Let `main` design the lift and give it a demanding passenger.

1. Save any chat you want to keep, then click **Reset**. In **Models → Slots**, enter `passenger` as the name, choose **Local** and pick the same GGUF or a different one.
2. Select **Dialectic** as the new slot's only job. Tick **Override** beside **System Prompt** and give it this instruction.

   > You're riding the lift. Find one flaw in the latest design. Describe it in a single sentence, then ask the designer to fix it.

3. Click **Add New**, then **Load Slot**. Back in **Chat**, tick **Dialectic** and send the prompt below. Click **Stop** to pause the exchange.

   > Design a lift for ten floors with only one button inside. No screen, no voice control. Explain your design in two sentences and revise it each time the passenger objects.

If they both suggest taking the stairs, try a different model.

Two local slots with the same GGUF and matching load settings share the weights. Each keeps its own context and KV cache, so budget memory for both. Separate slots can also generate in parallel.

[See the slots](./screenshots/Models.PNG) · [Explore settings](./screenshots/Settings.PNG) · [Browse GGUFs](./screenshots/Huggingface.PNG)

## Keep the good bits

- **Change your mind.** Edit a message, regenerate from an earlier turn, or save the conversation first with **Chat → Export Chat**. A `.lmchat` file includes the draft, tool exchanges and embedded local images. Check it before sharing.
- **Make room.** In an idle local chat, **Chat → Compact reasoning** removes completed reasoning from the model's context. You can still read it in the transcript. The status bar reports the tokens saved. Turn off Dialectic first.
- **Read a long conversation.** The transcript renders the visible messages as you scroll. Under **View**, set font size and word wrap independently for **Chat Box** and **Input Box**.

<details>
<summary><strong>Vision, voice and model settings</strong></summary>

- **Vision** — Put exactly one matching `mmproj*.gguf` beside the text model. Load the model, look for `[vision]` in the status bar, then paste or drop an image into the input box. A web image link stays text for a local model.
- **Voice models** — Select **Speech** on the **Hugging Face** tab to browse Whisper, Parakeet and Silero VAD models. Search by name, enter an `owner/repository` or paste a repository URL. Clear the search and click **Go** to return to the suggestions.
- **Voice input** — Under **Settings → Voice Input**, choose a Whisper or Parakeet model, select **CPU** or a GPU under **Device**, then click **Apply**. LM Stud detects the engine from the file. For Parakeet, use a GGML `.bin` from [ggml-org/parakeet-GGUF](https://huggingface.co/ggml-org/parakeet-GGUF/tree/main). Language and temperature apply only to Whisper. If the selected GPU is unavailable, transcription falls back to the CPU. Basic VAD and Silero VAD always use the CPU. On the Chat tab, **Voice input** listens and **TTS** reads replies using Windows speech synthesis.
- **Hardware** — In **Models → Slots**, choose **Automatic**, **Selected devices** or **No model offload** for a local slot. Use **Save Selected** and reload the slot. Adjust GPU layers, context size, Flash Attention and K/V cache types in **Settings**.
- **KV cache** — For 128-wide attention heads, try Q4_1 or Q5_1. Q2_K through Q6_K require head widths divisible by 256. Set **Flash Attention** to on or automatic for K-quants or a quantized V cache. K-quants and IQ4_NL with Flash Attention keep both caches on the CPU even when model layers run on the GPU.
- **Per-model settings** — Select a GGUF to inspect **Metadata**, extract its Jinja template or override the global settings under **Model Settings**. LM Stud uses the slot’s prompt override first, then the model’s, then the global prompt.
- **Speculative decoding** — For a model with an MTP head, set **MTP Draft Tokens** above zero. For a matching DSpark or DFlash2 GGUF, pick the target model first and use **Model Settings → Speculative draft model**. External drafts need a text-only context. If the draft fails to load, LM Stud reports why and continues with the target.

</details>

## Give a model tools

Try a read-only code review. In **Settings → File Tools**, set **Base Path** to a project folder, tick **List Directory** and **Read File**, then click **Apply**. Ask *“Where does this project start up? Show me the file and the first function it calls.”*

You can watch supported tools stream results into chat. LM Stud keeps each result with its tool name and call ID. If a local model sends a malformed call, it gets the error back so it can try again.

**Leaving Base Path empty gives file tools access to the whole filesystem.** Create, write and command prompt access have separate switches. The file tools' base path does not restrict shell commands.

| To give the model… | Set up… |
| --- | --- |
| A second opinion on demand | A separate **Local** or **API** slot marked **Tool**. Name it `reviewer` and the default tool name is `ask_reviewer`. |
| Tools from an MCP server | An **MCP** slot with **Tool** enabled. Choose **Streamable HTTP** or **Standard I/O (stdio)**. Use **Refresh tools** to check what it offers. |
| The contents of a URL | **Webpage Fetch Tool** for previews and text extraction. Google [set 1 January 2027 as the retirement date](https://developers.google.com/custom-search/v1/overview) for the API used by the separate Google Search tool. |

<details>
<summary><strong>File tool limits and pagination</strong></summary>

- `list_directory` defaults to 200 entries and a recursive depth of 4. The limits are 1,000 entries, 16 KiB of entry JSON per response and a maximum depth of 32. When `truncated` is true, repeat the same request with `offset` set to `next_offset`. `entries_seen` is a lower bound until `total_entries` is known. Entries follow filesystem order, so changes between calls can shift pages.
- Recursive listings show common build and dependency folders without entering them. Set `include_generated` to `true` or list one directly. Traversal skips `.git` and nested directory reparse points. Use `search_files` to narrow a large tree.
- `get_file_info` returns metadata and, for recognised text files up to 16 MiB, encoding, line endings and text statistics. Use `include_text_stats: false` for metadata alone. Missing paths return `exists: false`. Line statistics work with legacy encodings too. Uncertain word and character counts are `null`. Binary files, directories and reparse points skip text analysis.

</details>

## Local API

With `main` loaded, enable **Settings → API Server** and click **Apply**. The default listener accepts requests from this PC at `http://127.0.0.1:11434`. Try this in PowerShell 5.1.

```powershell
$api = 'http://127.0.0.1:11434/v1'
(Invoke-RestMethod "$api/models").data.id

$body = @{
    model = 'lmstud/main'
    input = 'Name a one-button lift. Reply with the name only.'
    store = $false
} | ConvertTo-Json
$reply = Invoke-RestMethod -Method Post -Uri "$api/responses" `
    -ContentType 'application/json' -Body $body
$reply.output.content.text
```

The server lists the active **Chat** slot and any slots marked **Server**. Load a local slot before sending it a request. For LAN access, set a specific **Listen host** and a **Bearer token**. Whenever a token is set, send `Authorization: Bearer <token>`.

<details>
<summary><strong>Streaming, branching and connecting to another API</strong></summary>

- Send `input` to `POST /v1/responses` or a full `messages` array to `POST /v1/chat/completions`. Both support server-sent events with `stream: true`.
- To try two endings, save a Responses turn and pass its ID as `previous_response_id` in two different follow-ups on the same slot. `store: false` leaves the parent intact and skips storage of that follow-up. [API example.bat](./API%20example.bat) demonstrates the round trip. It accepts `LMSTUD_API_BASE`, `LMSTUD_API_MODEL` and `LMSTUD_API_TOKEN`.
- Saved responses live in memory. Use `GET` or `DELETE` on `/v1/responses/{id}`. Existing clients can also use `session_id`, `X-Session-Id` and `POST /v1/reset`.
- Local slots support text, inline images with a vision projector, and function tools with `auto` or `none` for `tool_choice`. Structured output and forced tool selection require a compatible upstream model.
- To use LM Stud as a **client**, add an **API** slot under **Models → Slots**. Enter the provider's base URL including any path prefix, key and model. **Auto** tries **Responses** first and falls back to **Chat Completions** when the endpoint is unavailable. Requests to that slot go to the provider.

</details>

## Build from source

<details>
<summary><strong>Build the x64 WinForms app and Stud.dll</strong></summary>

Use Visual Studio with **Desktop development with C++** and **.NET desktop development**, the .NET Framework 4.8 targeting pack, CMake and [vcpkg](https://learn.microsoft.com/en-us/vcpkg/get_started/get-started). [Stud.vcxproj](./Stud/Stud.vcxproj) targets v141 and Windows SDK 10.0.17763.0. Install those components or retarget the project.

**1. Build the native libraries.** Start with [llama.cpp v1.1.0](https://github.com/ggml-org/llama.cpp/releases/tag/v1.1.0). For Inkling DFlash2 use a build containing [llama.cpp #33073](https://github.com/ggml-org/llama.cpp/pull/33073). Run these commands from the llama.cpp source folder in a VS 2022 x64 Native Tools Command Prompt.

```bat
cmake -S . -B build -A x64 -DBUILD_SHARED_LIBS=ON -DGGML_BACKEND_DL=ON ^
  -DGGML_NATIVE=OFF -DGGML_AVX2=ON -DGGML_BMI2=ON -DGGML_CUDA=OFF ^
  -DLLAMA_BUILD_COMMON=ON -DLLAMA_BUILD_TOOLS=ON -DLLAMA_BUILD_TESTS=OFF ^
  -DLLAMA_BUILD_EXAMPLES=OFF -DLLAMA_BUILD_SERVER=OFF -DLLAMA_BUILD_UI=OFF
cmake --build build --config Release
```

This example targets AVX2 and BMI2 CPUs. For NVIDIA offload, set `GGML_CUDA=ON` with a compatible CUDA toolkit and driver. Keep the headers, import libraries and DLLs from the same build.

Build [whisper.cpp](https://github.com/ggml-org/whisper.cpp) 1.9.6 as an x64 shared library. Build both the `whisper` and `parakeet` targets. Stud links both import libraries. Install the remaining static dependencies with vcpkg.

```bat
vcpkg install sdl2:x64-windows-static curl[openssl]:x64-windows-static
```

**2. Point Stud at your builds.** Open [LM Stud.sln](./LM%20Stud.sln), restore NuGet packages for the tests and select **Release** for **x64**. Under **Stud → Properties → VC++ Directories**, replace the machine-specific include and library paths for llama.cpp (including `common`, `ggml` and `tools\mtmd`), whisper.cpp and vcpkg. Check each configuration you use. The supplied `ReleaseCUDA12` configuration looks for a `RelWithDebInfo` build of llama.cpp.

**3. Build the solution.** Stud copies itself and the runtime DLLs it finds via `llama.lib` to `LM Stud\bin\x64\Release`. Copy the matching `whisper.dll` beside `LM Stud.exe`. Include `parakeet.dll` there too for Parakeet transcription. Stud loads it only when needed. For a custom layout, check that `llama.dll`, `llama-common.dll`, `mtmd.dll`, `ggml*.dll` and any required CUDA DLLs are there too.

</details>

## License

Copyright (c) 2026 CommanderLake  
All rights reserved.

No right is granted to reproduce, redistribute, publish, sublicense, or share this software or any modified version of it, whether in source or compiled form, except as permitted below.

You may download, clone, view, modify, compile and use the source code and official releases privately for personal or internal use.

Public redistribution is not permitted. This includes, without limitation, posting copies or modified versions in other repositories, creating mirrors, sharing release files, or distributing compiled builds to third parties.

### Disclaimer

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT, TO THE MAXIMUM EXTENT PERMITTED BY LAW.
