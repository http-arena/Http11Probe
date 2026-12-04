---
title: "Chunk Ext Invalid Token — Request Smuggling"
description: "A chunk extension with an invalid token character in the extension name (bad[):. Tested against RFC 9112 §7.1.1."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-EXT-INVALID-TOKEN` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) |
| **Requirement** | No RFC keyword; rejecting is the defensive choice |
| **Expected** | `400` or close = Pass; `2xx` echoing `hello` = Warn; any other body, or waiting = Fail |

## What it sends

A chunk extension with an invalid token character in the extension name (`bad[`):

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
5;bad[=x\r\n
hello\r\n
0\r\n
\r\n
```

## What the RFC says

> "chunk-ext-name = token" -- RFC 9112 Section 7.1.1

`[` is not a valid token character, so the extension syntax is invalid.

## Partial Coverage Note

Existing tests already cover malformed chunk extensions (`SMUG-CHUNK-BARE-SEMICOLON`, `SMUG-CHUNK-EXT-CTRL`, `SMUG-CHUNK-EXT-CR`, `SMUG-CHUNK-EXT-LF`). This case specifically targets invalid token characters in extension names.

## Why it matters

Different extension parsers may tokenize this differently, creating front-end/back-end framing inconsistencies.

### Requirement level

RFC 9112 §7.1 defines the chunked grammar, but no rule says what a recipient must do with a chunk that breaks it, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. Rejecting is still the defensive choice: a parser that recovers can disagree with another parser about where the chunk ends, which is how chunked request smuggling works. The test is labelled N/A (no RFC keyword), like the other defensive tests.

## Scoring

No sentence in RFC 9112 §7.1.1 requires rejecting a malformed chunk line. The rules that apply are "A recipient MUST ignore unrecognized chunk extensions" (RFC 9112 §7.1.1) and "Unless noted otherwise, a recipient MAY attempt to recover a usable protocol element from an invalid construct" (RFC 9110 §2.4). Recovering is only safe if the chunk boundary stays where the sender put it, and the echo shows whether it did:

- **Pass:** `400`, or the connection is closed.
- **Warn:** `2xx` echoing exactly `hello`. The server recovered, and the five octets of chunk data were read where the sender put them. Also Warn for a static body, and for an empty `2xx` on a closed connection: Go's net/http refuses the chunk line while the handler reads the body, and the echo app ignores the error.
- **Fail:** `2xx` with any other body (the line was read differently, so the message boundary moved), any other status, or no response on an open connection (the message is complete).

## Sources

- [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1)
