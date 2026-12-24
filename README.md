# TokenMeter

**niuerhaha/TokenMeter** 是独立的 Windows 社区项目，与各模型和 Agent 厂商无隶属关系。项目由个人非商业维护，代码仍采用 MIT 许可证。参阅 [隐私说明](PRIVACY.md) 和 [免责声明](DISCLAIMER.md)。

## 初次使用

所有来源默认关闭。点击右上角菜单中的“数据来源与隐私”，只选择有权读取的目录对应的来源并保存。首次开启会包含现有历史记录。当前版本已移除 Antigravity 内部数据库读取器。如有获授权的统计数据，可使用自定义事件格式。

顶部黄色卡片显示所有已选来源的累计用量，紫色卡片仅显示本地今日用量。默认从现存日志重建。可勾选“保留累计用量”跨重启保留已计入的数据。关闭保留或移除来源并保存会清除对应的历史累计。明细和今日统计仍只使用现存日志。

Windows x64 桌面用量小组件，基于 WPF 和 .NET Framework 4.8。每 10 秒检查本机文件的修改时间。无需密钥，无后台服务。拖动卡片移动，右键置顶，点击底部查看全部记录，按日期、Agent 或模型搜索。悬停额度数字查看快照和重置时间。

## 构建和测试

仅使用 Codex 或 Claude Code 时可直接构建。DeepSeek Harness 等扩展读取器需要额外安装 Python，压缩日志还需运行 `python -m pip install zstandard`。详见下方多 Agent 读取器说明。
在源码目录用 PowerShell 运行
```powershell
.\build.ps1
.\test.ps1
.\TokenMeter.exe
```
测试使用临时目录中的合成数据。发布前请检查源码包中没有真实日志或用户配置。

## 数据来源与口径
- Codex 读取 ~/.codex/sessions 和 archived_sessions 下的 rollout-*.jsonl。按会话累计计数差分，跳过无变化事件。模型取自 turn_context。第一条按从零开始处理，截断日志、分叉会话、计数重置及合并事件都可能影响准确性。一条更新可能包含多个请求。仅显示最近一次 codex 限额快照，按使用百分比计算剩余量，过期后等待下次更新。多账户未隔离。
- Claude Code 读取 ~/.claude/projects 下的 JSONL assistant 消息。输入包含缓存读取和写入，按消息 ID 保留最新记录。无 ID 时无法去重。未提供配额。
- 今日按电脑当地日期统计。本机累计和明细从现存日志重建。删除日志后对应明细消失。应用在本机读取日志，可能在内存中解析含有对话的行，不上传数据。只接入可信本地文件。
- 已用 Codex、Claude Code、WorkBuddy 和 DeepSeek Harness 的实际日志验证读取功能。大量日志可能拖慢界面。格式变动可能导致漏计。统计仅供参考。

## 其他模型和 Agent
在请求完成后让应用写一行 UTF-8 JSON 到 ~/.tokenmeter/events/ 下任意 .jsonl 文件。每个写入进程可使用独立文件。示例见 emit.py（Python 3，标准库）。
```json
{"timestamp":"2026-01-03T00:00:00Z","id":"request-123","agent":"MyAgent","model":"my-model","input_tokens":800,"cached_input_tokens":500,"output_tokens":100}
```
timestamp 使用带时区的 ISO 8601。agent 和 model 为非空字符串，Codex 和 Claude Code 名称保留。id 在同一 Agent 内唯一，重复时保留时间最新的一行。使用单次请求非负整数，input_tokens 已包含缓存，cached_input_tokens 可省略。不要重复导入已自动采集的调用。无需写入提示词、回复或密钥。无 usage 数据的产品需要先由对应开发者提供统计。新增原生适配时请提交脱敏测试数据、计数规则和去重测试。

MIT License
明细页支持全部或今天筛选、按最新或消耗最高排序、鼠标滚轮翻页、Esc 关闭。拖动标题区移动。
DeepSeek API 接入方式：在 Python 程序中 from emit import record_deepseek，收到含 usage 的完整响应后调用 record_deepseek(response)。支持字典或提供 model_dump() 的 SDK 对象。流式调用只传含 usage 的汇总块一次。无需传入密钥。不会自动监听网页或其他应用。

## 多 Agent 读取器

扩展读取器 readers.py 内嵌在 EXE 中。需要 Windows 注册表登记的 Python 3（本机验证 3.10），压缩日志还需在该解释器安装 zstandard。核心 Codex、Claude Code 和 .tokenmeter/events 不依赖 Python。扩展读取器以隔离模式启动，只解析本地文件，无网络请求。运行 python test_readers.py 验证模拟样本和追加刷新。绿色状态点变橙色时请检查依赖与日志格式。

- DeepSeek Harness 启用后读取 ~/.dsh/sessions 下的 session*.jsonl.zstd 和 session*.jsonl。搜索 DSH 或 DeepSeek Harness。使用头部模型、消息序号、总量减输出得到含缓存的输入，仅在消息没有 usage 时回退到流中最后一次 usage。使用本机历史文件验证。
- WorkBuddy 启用后读取 ~/.workbuddy/projects，按消息 ID 去重，采用已含缓存的输入字段。使用本机历史文件验证。
- 以下仅用模拟样本测试，版本和供应商可能影响字段含义。Gemini CLI 读取 ~/.gemini/tmp 下的 session-*.json，输出按总量减输入估算。OpenClaw 读取 ~/.openclaw/agents 下含 assistant 用量的 JSONL。Cline 和 Roo Code 读取 VS Code 默认 globalStorage 对应扩展 tasks 下的 ui_messages.json，Cline 另支持 ~/.cline/data/tasks。缓存按独立字段累加，模型缺失显示问号。
- 通用 OpenAI 兼容格式读取 ~/.tokenmeter/responses/*.jsonl，每行需要 id、model、created（秒或毫秒）或 timestamp、usage.prompt_tokens 和 usage.completion_tokens。只需写入这些元数据，无需保存回复正文。请勿同时向多个来源导入同一请求。
- 只读取已写入磁盘的用量。首页总量包含已选来源，额度条仍仅代表 Codex。无本地日志、网页端、私有数据库或未知协议不能自动统计。若日志很大，刷新可能阻塞窗口。
