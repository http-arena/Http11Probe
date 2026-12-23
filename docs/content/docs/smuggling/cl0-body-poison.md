---
title: "CL0 Body Poison — Request Smuggling"
description: "A two-step sequence: first a POST with Content-Length: 0 plus one extra byte, then a clean GET on the same connection. Tested against RFC 9112 §6.2."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-CL0-BODY-POISON` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) |
| **Requirement** | Unscored |
| **Expected** | `2xx` for the first request = Pass; `400` or close instead = Warn |

## What it sends

A two-step sequence: first a `POST` with `Content-Length: 0` plus one extra byte, then a clean `GET` on the same connection.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 0\r\n
\r\n
X

GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "If a valid Content-Length header field is present without Transfer-Encoding, its decimal value defines the expected message body length in octets." -- RFC 9112 Section 6.2

`Content-Length: 0` means no body bytes are part of the first request. The first request is complete and valid, so the server should answer it. The `X` belongs to the next message, which then starts with `XGET / HTTP/1.1`.

## Why it matters

`0.CL`-style desync chains rely on parser disagreement about where the first request ends. This test shows whether a server with `Content-Length: 0` in hand still looks at the byte behind it.

## Verdicts

- **Pass** — the first request gets its `2xx`. What happens to the second one does not count: `XGET` is a method the server does not know, so refusing it and treating it like any other method are both reasonable.
- **Warn** — `400` or a close instead of the answer to the first request. The error for the next message took the place of the answer to a valid one.
- **Fail** — any other status, or no response.

## Sources

- [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2)
