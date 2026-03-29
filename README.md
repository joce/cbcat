# cbcat

Windows-only clipboard CLI for exporting current clipboard contents as JSON.

`cbcat` reads the current Windows clipboard and writes a single compact JSON document to `stdout`. Each clipboard format keeps its original Windows identity and exposes only a text dump, a binary dump, or an unavailable marker.

## Options

- `--help`: show help and exit
- `--version`: show version and exit
- `-b`, `--binary`: include full binary dumps as base64
- `--binary=hex`: include full binary dumps as a full hex dump
- `--binary=base64`: explicit base64 mode

## Example

Minimal output for a clipboard containing a single `CF_UNICODETEXT` entry:

```json
{"tool":{"name":"cbcat","version":"0.1.0"},"clipboard":{"capturedAtUtc":"2026-03-29T20:28:11.482Z","sequenceNumber":4187,"isEmpty":false,"formatCount":1,"owner":null,"formats":[{"index":1,"formatId":13,"formatName":"CF_UNICODETEXT","handleType":"Memory","sizeBytes":12,"dump":{"type":"text","text":"hello"}}]}}
```

## Pretty-printing

`cbcat` intentionally emits compact JSON by default.

```powershell
.\cbcat.exe | ConvertFrom-Json | ConvertTo-Json -Depth 10
```

If you use `jq`:

```powershell
.\cbcat.exe | jq .
```

## Build From Source

You only need this if you want to build or hack on `cbcat` yourself.

Requirements:

- Windows
- .NET 10 SDK

Build and run:

```powershell
dotnet build src/cbcat/cbcat.csproj
dotnet run --project src/cbcat/cbcat.csproj --
```

## Tests

```powershell
dotnet test tests/cbcat.Tests/cbcat.Tests.csproj
```
