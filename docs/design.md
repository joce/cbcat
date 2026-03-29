# cbcat Design

## Summary

`cbcat` is a Windows-only `.NET 10` CLI that reads the current clipboard and writes one compact JSON document to standard output.

The tool is intentionally format-oriented, not semantic. It preserves the Windows clipboard formats that are present, tells you what each format is, and then shows the data only as:

- a text dump
- a binary dump
- an unavailable marker when Windows exposes the format but cbcat cannot dump it directly

That matches the InsideClipboard mental model more closely than a higher-level interpretation layer.

## Goals

- Be easy to use in pipelines.
- Emit stable compact JSON.
- Preserve the original Windows clipboard format identity.
- Keep the public JSON model simple: format metadata plus text or binary dumps.
- Follow the `greenflame` versioning and release philosophy.

## Non-goals

- Cross-platform support.
- Clipboard monitoring.
- Clipboard mutation.
- Rich semantic decoding of every known clipboard format.
- Image normalization, HTML parsing, or other higher-level transformations.

## CLI contract

There are no subcommands.

```text
Usage: cbcat [options]

Dump the current Windows clipboard contents as JSON.

Options:
  -b             Include full binary dumps using base64 encoding.
      --binary   Include full binary dumps using base64 encoding.
      --binary=<format>
                 Include full binary dumps using the selected encoding.
                 Supported values: base64, hex.
      --help     Show help and exit.
      --version  Show version and exit.
```

### Behavior

- `cbcat`
  Captures the current clipboard and prints JSON to `stdout`.
- `cbcat -b`
  Includes full binary dumps as base64.
- `cbcat --binary`
  Same as `-b`.
- `cbcat --binary=base64`
  Includes full binary dumps as base64.
- `cbcat --binary=hex`
  Includes full binary dumps as a full hex dump.
- `cbcat --help`
  Prints help and exits with code `0`.
- `cbcat --version`
  Prints the product version and exits with code `0`.

### Exit codes

- `0`: success
- `1`: invalid CLI usage
- `2`: clipboard open or read failure
- `3`: unexpected internal failure

On success, JSON goes to `stdout` only. Errors go to `stderr`.

## JSON output

## Top-level shape

```json
{
  "tool": {
    "name": "cbcat",
    "version": "0.1.0"
  },
  "clipboard": {
    "capturedAtUtc": "2026-03-29T20:28:11.482Z",
    "sequenceNumber": 4187,
    "isEmpty": false,
    "formatCount": 5,
    "owner": {
      "windowHandle": "0x00000000001204D8",
      "windowTitle": "Mozilla Firefox",
      "processId": 5788,
      "processName": "firefox.exe",
      "processPath": "C:\\Program Files\\Mozilla Firefox\\firefox.exe"
    },
    "formats": [
      {
        "index": 4,
        "formatId": 1,
        "formatName": "CF_TEXT",
        "handleType": "Memory",
        "sizeBytes": 77,
        "dump": {
          "type": "text",
          "text": "hello world"
        }
      },
      {
        "index": 3,
        "formatId": 13,
        "formatName": "CF_UNICODETEXT",
        "handleType": "Memory",
        "sizeBytes": 154,
        "dump": {
          "type": "text",
          "text": "hello world\r\n"
        }
      },
      {
        "index": 2,
        "formatId": 49301,
        "formatName": "HTML Format",
        "handleType": "Memory",
        "sizeBytes": 2910,
        "dump": {
          "type": "text",
          "text": "Version:1.0\r\nStartHTML:00000097\r\n..."
        }
      },
      {
        "index": 1,
        "formatId": 49809,
        "formatName": "text/html",
        "handleType": "Memory",
        "sizeBytes": 5486,
        "dump": {
          "type": "text",
          "text": "<meta charset=\"utf-8\"><p dir=\"ltr\">..."
        }
      },
      {
        "index": 5,
        "formatId": 50678,
        "formatName": "application/x-moz-custom-clipdata",
        "handleType": "Memory",
        "sizeBytes": 33586,
        "dump": {
          "type": "binary",
          "preview": {
            "format": "hex-dump",
            "bytesPerRow": 16,
            "rows": [
              {
                "offset": 0,
                "offsetHex": "00000000",
                "hex": "3C 6D 65 74 61 20 63 68 61 72 73 65 74 3D 22 75",
                "ascii": "<meta charset=\"u"
              }
            ]
          },
          "content": {
            "state": "omitted",
            "message": "Binary dump omitted. Re-run with -b, --binary=base64, or --binary=hex."
          }
        }
      }
    ]
  }
}
```

## Data model

### `tool`

- `name`: always `cbcat`
- `version`: the same human-facing version shown by `--version`

### `clipboard`

- `capturedAtUtc`: UTC capture timestamp in ISO-8601 form
- `sequenceNumber`: value from `GetClipboardSequenceNumber`
- `isEmpty`: `true` when no clipboard formats are present
- `formatCount`: number of entries in `formats`
- `owner`: best-effort owner metadata, or `null`
- `formats`: the clipboard formats in enumeration order

### `owner`

The owner mirrors the status-bar information visible in InsideClipboard.

Fields:

- `windowHandle`
- `windowTitle`
- `processId`
- `processName`
- `processPath`

If the owner cannot be resolved, `owner` is `null`.

### `formats[]`

Each format entry contains:

- `index`: enumeration index
- `formatId`: numeric clipboard format ID
- `formatName`: standard or registered format name
- `handleType`: human-readable handle class such as `Memory`, `Bitmap`, or `Handle`
- `sizeBytes`: byte size when known
- `dump`: the public representation of the format data

### `dump`

`dump.type` is one of:

- `text`
- `binary`
- `unavailable`

#### Text dumps

```json
{
  "type": "text",
  "text": "hello world"
}
```

This is used for:

- `CF_UNICODETEXT`
- `CF_TEXT`
- `CF_OEMTEXT`
- registered text-like formats such as `HTML Format`, `Rich Text Format`, and `text/html`
- `CF_HDROP`, rendered as a CRLF-delimited text dump of file paths

#### Binary dumps

```json
{
  "type": "binary",
  "preview": {
    "format": "hex-dump",
    "bytesPerRow": 16,
    "rows": [
      {
        "offset": 0,
        "offsetHex": "00000000",
        "hex": "52 49 46 46 24 08 00 00 57 41 56 45 66 6D 74 20",
        "ascii": "RIFF$...WAVEfmt "
      }
    ]
  },
  "content": {
    "state": "omitted",
    "message": "Binary dump omitted. Re-run with -b, --binary=base64, or --binary=hex."
  }
}
```

Every binary dump always includes a short hex preview.

`content.state` is:

- `omitted` by default
- `included` when `-b`, `--binary`, or `--binary=<format>` is used

Full binary output modes:

- default with `-b` or `--binary`: base64
- `--binary=base64`: base64
- `--binary=hex`: full hex dump rows

Example with `--binary=base64`:

```json
{
  "type": "binary",
  "preview": {
    "format": "hex-dump",
    "bytesPerRow": 16,
    "rows": [
      {
        "offset": 0,
        "offsetHex": "00000000",
        "hex": "52 49 46 46 24 08 00 00 57 41 56 45 66 6D 74 20",
        "ascii": "RIFF$...WAVEfmt "
      }
    ]
  },
  "content": {
    "state": "included",
    "encoding": "base64",
    "dataBase64": "UklGRiQIAABXQVZF..."
  }
}
```

Example with `--binary=hex`:

```json
{
  "type": "binary",
  "preview": {
    "format": "hex-dump",
    "bytesPerRow": 16,
    "rows": [
      {
        "offset": 0,
        "offsetHex": "00000000",
        "hex": "52 49 46 46 24 08 00 00 57 41 56 45 66 6D 74 20",
        "ascii": "RIFF$...WAVEfmt "
      }
    ]
  },
  "content": {
    "state": "included",
    "encoding": "hex-dump",
    "bytesPerRow": 16,
    "rows": [
      {
        "offset": 0,
        "offsetHex": "00000000",
        "hex": "52 49 46 46 24 08 00 00 57 41 56 45 66 6D 74 20",
        "ascii": "RIFF$...WAVEfmt "
      }
    ]
  }
}
```

#### Unavailable dumps

```json
{
  "type": "unavailable",
  "message": "CF_BITMAP is handle-backed and raw dumping is not implemented in v1."
}
```

This is used for formats that are visible and worth reporting but are not directly dumpable in the current implementation.

## Clipboard handling

The implementation uses Win32 interop directly:

- `OpenClipboard`
- `CloseClipboard`
- `EnumClipboardFormats`
- `GetClipboardFormatNameW`
- `GetClipboardSequenceNumber`
- `GetClipboardOwner`
- `GetWindowThreadProcessId`
- `GetClipboardData`
- `GlobalLock`
- `GlobalUnlock`
- `GlobalSize`
- `DragQueryFileW`

### Reader policy

The public JSON stays simple, but the implementation still needs per-format readers internally.

- Text-like formats are decoded as text dumps.
- `CF_HDROP` is converted to a text dump of paths, one per line.
- `CF_DIB` and `CF_DIBV5` are treated as binary memory formats.
- Unknown `HGLOBAL` formats fall back to generic binary dumping.
- `CF_BITMAP` is reported but marked unavailable because it is handle-backed rather than directly exposed as raw bytes.

This split is important: the tool is not semantically interpreting the clipboard for output, but it still has to understand enough about each format to produce a useful text or binary dump.

## Serialization

Use `System.Text.Json` with:

- camelCase property names
- compact output
- null omission where it keeps the output lean without hiding meaning

Compact output is the default. Users can pretty-print downstream with PowerShell or `jq`.

## Project structure

```text
docs/
  design.md
src/
  cbcat/
    cbcat.csproj
    Program.cs
    Cli/
    Clipboard/
    Json/
tests/
  cbcat.Tests/
```

Responsibilities:

- `Cli`: argument parsing, help text, exit-code mapping
- `Clipboard`: Win32 interop, format enumeration, format readers, owner lookup
- `Json`: DTOs and serialization

## Versioning and release strategy

`cbcat` follows the same general model as `greenflame`.

### Single source of truth

Use `Directory.Build.props` for:

- `VersionPrefix`: semantic version, for example `0.1.0`
- `CbcatVersionTweak`: Windows-only fourth numeric component
- `Version`: human-facing product version
- `FileVersion`: `$(VersionPrefix).$(CbcatVersionTweak)`
- `InformationalVersion`: product version with prerelease suffix when applicable

### Meaning of versions

- Product version: what `--version` prints and what releases are labeled with
- File version: four-part numeric Windows executable metadata

### Release workflow

The GitHub release workflow should:

- trigger on tags matching `v<major>.<minor>.<patch>` with optional prerelease suffix
- validate the tag explicitly
- parse semver and prerelease parts
- compare the tag against `VersionPrefix`
- compute the release tweak from `CbcatVersionTweak`
- bump the stored tweak on `master` for the next release on that semver line
- publish `win-x64` `cbcat.exe` as a self-contained single-file artifact

## Testing strategy

### Unit tests

Cover:

- CLI parsing
- format name mapping
- hex dump rendering
- binary mode selection
- JSON serialization shape
- version output formatting

### Integration tests

Clipboard integration tests are Windows-only and run serially.

Cover:

- empty clipboard
- Unicode text
- HTML clipboard with parallel text formats
- `CF_HDROP`
- unknown registered binary `HGLOBAL` format
- `CF_DIB` and `CF_DIBV5`

## Risks and open questions

### 1. `CF_BITMAP` is intentionally limited in v1

The format is still reported, but it is marked unavailable rather than normalized into some other representation.

### 2. Clipboard owner is best-effort

The owner window or process can disappear while the snapshot is being built.

### 3. Multiple parallel formats are normal

A single copy action can legitimately produce `CF_TEXT`, `CF_UNICODETEXT`, `HTML Format`, `text/html`, and custom application formats all at once. `cbcat` should preserve them all.

## Recommended implementation order

1. Implement CLI parsing plus `--help` and `--version`.
2. Implement clipboard open, enumeration, and owner lookup.
3. Add text readers.
4. Add binary preview and full binary output modes.
5. Add `CF_HDROP` as a text dump.
6. Add integration tests.
7. Add release automation.
