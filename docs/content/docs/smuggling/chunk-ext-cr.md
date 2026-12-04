---
title: "Chunk Ext CR — Request Smuggling"
description: "A chunk-size line where a bare CR appears inside the extension area, not as a valid CRLF terminator. Tested against RFC 9112 §7.1.1."
weight: 51
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-EXT-CR` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1), [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) |
| **Requirement** | MUST reject malformed chunk line |
| **Expected** | `400` or close = Pass; `2xx` echoing `hello` = Warn; any other body, or waiting = Fail |

## What it sends

A chunk-size line where a bare CR appears inside the extension area, not as a valid `CRLF` terminator.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
5;a\rX\r\n
hello\r\n
0\r\n
\r\n
```

## Why it matters

Differential handling of bare CR in framing metadata can produce parser disagreement across hops and create desync risk.

## Scoring

No sentence in RFC 9112 §7.1.1 requires rejecting a malformed chunk line. The rules that apply are "A recipient MUST ignore unrecognized chunk extensions" (RFC 9112 §7.1.1) and "Unless noted otherwise, a recipient MAY attempt to recover a usable protocol element from an invalid construct" (RFC 9110 §2.4). Recovering is only safe if the chunk boundary stays where the sender put it, and the echo shows whether it did:

- **Pass:** `400`, or the connection is closed.
- **Warn:** `2xx` echoing exactly `hello`. The server recovered, and the five octets of chunk data were read where the sender put them. Also Warn for a static body, and for an empty `2xx` on a closed connection: Go's net/http refuses the chunk line while the handler reads the body, and the echo app ignores the error.
- **Fail:** `2xx` with any other body (the line was read differently, so the message boundary moved), any other status, or no response on an open connection (the message is complete).

## Sources

- [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
- [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1)
