PWRAIert

1. What it does

A Windows desktop application that reads GPU, CPU and RAM telemetry, displays it in a live
table, writes every sample to a log file, and exposes the same data over the Model Context
Protocol so an external AI client can query it.

2. Features

- One row per GPU: power (W), temperature (°C), utilization (%), fan (%)
- One row per installed DIMM: slot, manufacturer, part number, capacity, type, speed
- RAM summary: used/total and load percentage
- CPU row: model name and utilization
- Colour-coded event log pane
- CSV log written on every sample; new file per run
- MCP endpoint with two read-only tools: `get_state`, `get_devices` <- (each with their own selectable params, example: get_state.gpus[] would return the GPUs (NVIDIA only)

4. How to run

dotnet run # from source, .NET 9 SDK
pwralert.exe <- Single file build

And then: curl -s -X POST http://127.0.0.1:8765/ -H "Content-Type: application/json" -d "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}"

5. Design decisions

- nvidia-smi is a subprocess, not a library. It comes with the actual driver, so doesn't need a dependency to list.
- `_Total` CPU counter. Windows exposes no per-socket usage, so per-socket rows
- This app is used to MONITOR hardware to show agents their current utilization, not control it, this is because it would be too hard to make under the timelimit, as I had no concrete projects I would have liked to show.

5. Limitations

- CPU temperature and CPU power are not readable without a kernel driver, so they are absent.
- GPU power is card power, not total system power.
- `band` in `get_state` is a placeholder; no alerting is implemented yet.
- the GPU is assumed to have NVIDIA drivers.

6. How to connect to claude code or Hermes agent...

(syntax from claude docs) -> claude mcp add --transport http pwralert http://127.0.0.1:8765/

then in session, -> /mcp

Hermes is fairly similar. -> hermes mcp add pwralert --url http://127.0.0.1:8765/

Find it in your list ->hermes mcp list
MAKE SURE THE APP IS OPEN! IT WILL NOT WORK WITHOUT THE APP OPEN! -> hermes mcp test pwralert

- let your agents work responsibly, atleast to some extent :) -