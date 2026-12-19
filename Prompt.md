# LM Studio — Local Agentic Coding Environment Setup

## Mission
Thoroughly inspect, install, configure, optimize, and validate **LM Studio as a local AI inference environment for agentic software development** on this computer.

You are operating as the VS Code AI agent using DeepSeek V4.1 Flash. Your job is to establish a separate, locally hosted coding model that can be used by compatible VS Code coding agents and tools.

The objective is not simply to download an LLM and make it respond to chat messages.

The finished environment must support:

- Complex software development and codebase analysis.
- Multi-step agentic workflows.
- Native function/tool calling.
- Reading, searching, and reasoning across large repositories.
- Generating and modifying code through compatible VS Code agents.
- Debugging, test generation, and iterative error correction.
- Long-context development sessions.
- Reliable GPU-accelerated local inference.
- An OpenAI-compatible local API for supported integrations.
Do not assume that the biggest model is the best model. Optimize for actual coding performance, tool reliability, usable context, and responsiveness on the available hardware.

---

# 1. Known Hardware Configuration
Use the following information as your initial hardware inventory. Verify everything directly on the computer before making configuration decisions.

Component | Known specification

Operating System | Windows 11 Home

Windows Build | 10.0.26300

CPU | Intel Core i9-14900K

CPU Cores | 24 physical cores

Logical Processors | 32

GPU | NVIDIA GeForce RTX 5070 Ti

GPU Architecture | Blackwell

GPU Memory | 16GB GDDR7

System RAM | 64GB

Available RAM at screenshot capture | Approximately 48GB

Storage Drive 1 | Approximately 1.8TB SSD

Storage Drive 2 | Approximately 931.5GB SSD

Motherboard | MSI PRO Z790-P WIFI

Motherboard Model | MS-7E06

NVIDIA Driver | Game Ready 621.47

BIOS Mode | UEFI

Secure Boot | Enabled

Virtualization-Based Security | Running

Hypervisor-Enforced Code Integrity | Enabled

Current Page File | Approximately 4GB

Display | LG 3440 × 1440, 240Hz
Important considerations:

- The RTX 5070 Ti has 16GB of VRAM, not 64GB.
- The 64GB system RAM provides additional capacity for CPU-side model weights and hybrid GPU/CPU inference.
- Leave sufficient VRAM available for Windows, the desktop, and other GPU applications.
- Do not assume a model's active parameter count represents its total memory requirement.
- Do not assume a model's advertised maximum context length is practical on this hardware.
- Check actual SSD free space before downloading anything.
- Preserve Windows security features, including Secure Boot and virtualization-based security.

---

# 2. Operational Rules and Approval Requirements
You may perform read-only inspection without asking permission.

**Before every individual proposed change, use the VS Code **`askUser`** capability and wait for approval.**

This applies to:

- Installing or updating LM Studio.
- Installing or updating inference runtimes.
- Downloading models.
- Moving model storage directories.
- Changing application settings.
- Changing Windows settings.
- Modifying environment variables.
- Modifying VS Code configuration.
- Installing VS Code extensions.
- Changing startup behavior or background services.
- Changing page-file configuration.
- Changing firewall or network settings.
Do not combine unrelated changes into one approval request.

If `askUser` is unavailable, stop before making the change and present the proposed action for approval.

Additional restrictions:

1. Never uninstall existing AI tools without explicit approval.
2. Never overwrite existing VS Code settings without backing them up.
3. Never expose the LM Studio server to the public internet.
4. Never bind the local server to `0.0.0.0` unless explicitly authorized.
5. Never disable Windows security features to improve model performance.
6. Do not reinstall NVIDIA drivers unless an actual compatibility problem requires it.
7. Do not install CUDA Toolkit, Python, or unrelated development packages unless specifically required.
8. Never place API credentials or tokens in source-controlled files.
9. Preserve the existing DeepSeek V4.1 Flash workflow as a separate fallback.
10. Do not modify unrelated repositories or project files.
Maintain a record of all proposed, approved, declined, and completed changes.

---

# 3. Phase One — Complete Hardware and Software Audit
Start with a comprehensive read-only audit.

Inspect:

### Windows

- Windows edition and build.
- CPU model, physical cores, logical processors.
- Installed RAM and currently available RAM.
- Current memory commit limit and page-file configuration.
- Available disk capacity on every SSD.
- Current GPU driver version.
- Windows virtualization and security configuration.

### NVIDIA
Use NVIDIA utilities where available.

Inspect:

- GPU model.
- Total VRAM.
- Currently available VRAM.
- Driver version.
- CUDA compatibility.
- GPU utilization.
- GPU temperature.
- Power consumption.
- Active GPU processes.
Use `nvidia-smi` where supported.

### LM Studio
Check whether LM Studio is already installed.

Determine:

- Installed version.
- Official installation location.
- Model storage location.
- Whether the `lms` CLI is installed.
- Installed inference runtimes.
- Currently downloaded models.
- Currently loaded models.
- Existing local server configuration.
- Whether a local API server is already running.

### VS Code
Inspect installed extensions and existing AI coding configurations.

Identify:

- GitHub Copilot.
- Continue.
- Cline.
- Roo Code.
- Any other installed coding-agent extensions.
- Existing OpenAI-compatible provider configurations.
- Existing local model configurations.
Determine which existing extension can connect to an OpenAI-compatible local endpoint and supports actual tool calling.

Do not assume GitHub Copilot itself can connect to an arbitrary LM Studio endpoint.

### Audit deliverable
Produce a clear hardware and software inventory before proceeding.

Do not begin installations or downloads until the audit is complete.

---

# 4. Phase Two — Install and Prepare LM Studio
Use the official website:

[https://lmstudio.ai/](https://lmstudio.ai/)

If LM Studio is missing, propose installing the latest stable Windows version.

If already installed, inspect whether an update is necessary. Do not update merely because a newer version exists; check compatibility and release information first.

Verify that the `lms` command-line interface works.

Useful commands include:

```
lms --version
lms ls
lms ps
lms runtime ls
lms server status
```
Install or repair the CLI only when necessary.

### Inference runtime
Investigate the latest stable Windows NVIDIA/CUDA inference runtime supported by the installed LM Studio release and RTX 5070 Ti.

Requirements:

- Must support the NVIDIA Blackwell architecture.
- Must provide GPU acceleration.
- Must be compatible with the selected model format.
- Must support Flash Attention when available.
- Must support the selected model's tool-calling format.
Use the LM Studio runtime manager rather than guessing runtime package names.

Investigate:

```
lms runtime ls
lms runtime get
lms runtime select
```
Verify the selected runtime after installation.

Do not install unnecessary inference frameworks alongside LM Studio.

---

# 5. Phase Three — Research and Select the Best Local Coding Model
This is one of the most important parts of the task.

Research the CURRENT LM Studio model catalog and official model cards at execution time.

Do not rely solely on old model recommendations or previously known benchmarks.

Research at least the following candidates if they remain available and compatible:

- Meta Muse Glimmer 1.5 30B.
- Recursive Flint 40B.
- Qwen4-35B-A3B.
- Any newer, demonstrably stronger local coding-agent model.
These are candidates, not mandatory selections.

Also investigate newer models released after these candidates.

### Important distinction
DeepSeek V4.1 Flash is the model running this VS Code agent. It should not automatically be selected as the locally downloaded model.

Verify whether any DeepSeek model advertised by LM Studio is actually available for local download. Do not mistake a cloud-only model for a local model.

### Model evaluation criteria
Score candidates based on:

Category | Importance

Software engineering ability | Critical

Agentic coding performance | Critical

Native tool/function calling | Critical

Multi-step reasoning | Critical

Repository understanding | Very High

Error recovery | Very High

Context window suitability | Very High

Actual memory requirements | Critical

LM Studio runtime compatibility | Critical

GPU acceleration | Very High

Generation speed | High

Licensing and availability | High

Vision support | Useful
Research credible benchmarks where available:

- SWE-bench Verified / Pro.
- Terminal-Bench.
- DeepSWE.
- Other relevant coding-agent evaluations.
Clearly distinguish model-reported benchmarks from independent evaluations. Do not compare different benchmark versions as though they were identical.

### Native tool calling
This is a strict requirement.

Look for models that have native tool-use support in LM Studio.

Confirm:

- Compatible chat template.
- Correct tool-call parsing.
- Function/tool calling through the API.
- Proper multi-turn tool responses.
- Support through the actual selected runtime.
A model that only generates code or describes tool calls in ordinary text is not sufficient.

Consult:

[https://lmstudio.ai/docs/developer/openai-compat/tools](https://lmstudio.ai/docs/developer/openai-compat/tools)

### Quantization selection
Select an appropriate quantization for the actual hardware.

Investigate available formats such as:

- Q4_K_M.
- Q5_K_M.
- Other suitable supported quantizations.
Do not automatically choose the smallest file or the highest quantization.

Balance:

- Model quality.
- Memory requirements.
- GPU offloading.
- Context length.
- Inference speed.
- Tool-call reliability.
The RTX 5070 Ti has 16GB VRAM, while the computer has 64GB system RAM. Select a configuration that takes advantage of both without causing excessive memory pressure.

### Final model-selection requirement
Select ONE primary model.

Download a second model only if there is a compelling reason, sufficient storage, and explicit approval.

Before downloading, report:

1. Selected model and publisher.
2. Why it is the best choice.
3. Model parameter architecture.
4. Exact quantization.
5. Actual download size.
6. Estimated VRAM requirements.
7. Estimated system RAM requirements.
8. Expected GPU/CPU offloading behavior.
9. Selected context length.
10. Native tool-use support.
11. Important limitations.
12. Official download/source page.
Obtain approval before downloading.

---

# 6. Phase Four — Configure the Selected Model
Configure the selected model specifically for this computer.

Do not simply load the default configuration.

### Context length
Begin with a practical agentic coding context of 32,768 tokens.

Evaluate whether 48K or 64K is stable and provides a useful improvement.

Do not automatically configure the model for its advertised maximum context length.

Consider the memory overhead of the KV cache.

Coding agents need sufficient context for:

- System instructions.
- Repository documentation.
- Source files.
- Tool definitions.
- Terminal output.
- Previous tool calls.
- Reasoning and generated code.

### GPU offloading
Optimize GPU offloading based on actual available VRAM.

Requirements:

- Maximize useful GPU acceleration.
- Leave approximately 1.5–2GB of VRAM headroom when practical.
- Do not force full GPU offloading if the model does not fit.
- Use CPU offloading when necessary.
- Monitor actual GPU memory utilization.
Use LM Studio's memory estimator before attempting to load a model.

Relevant command:

```
lms load --estimate-only <model-key>
```
The estimator