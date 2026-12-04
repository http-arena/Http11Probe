---
title: "HTTP/1.0 No Chunked Response — HTTP/1.1 Compliance"
description: "An HTTP/1.0 POST, to check that the response does not use Transfer-Encoding. Tested against RFC 9112 §6.1."
weight: 15
---

| | |
|---|---|
| **Test ID** | `COMP-HTTP10-NO-CHUNKED-RESPONSE` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) |
| **Requirement** | MUST NOT |
| **Expected** | Response without `Transfer-Encoding` |

## What it sends

A valid HTTP/1.0 `POST` with a small body.

```http
POST / HTTP/1.0\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
\r\n
hello
```

## What the RFC says

> "A server MUST NOT send a response containing Transfer-Encoding unless the corresponding request indicates HTTP/1.1 (or later minor revisions)." -- RFC 9112 Section 6.1

> "Transfer-Encoding was added in HTTP/1.1. It is generally assumed that implementations advertising only HTTP/1.0 support will not understand how to process transfer-encoded content, and that an HTTP/1.0 message received with a Transfer-Encoding is likely to have been forwarded without proper handling of the chunked transfer coding in transit." -- RFC 9112 Section 6.1

## Why it matters

An HTTP/1.0 client does not understand chunked framing. It reads the chunk sizes and the final `0\r\n\r\n` as part of the body, so it gets corrupted content. If the client is an intermediary, the chunk framing reaches whatever is behind it. The server should send `Content-Length`, or end the body by closing the connection.

Servers usually pick chunked encoding when the application writes a response without a known length. That is the echo endpoint's normal case, so a server that applies the rule only on some code paths shows up here.

## Deep Analysis

### Chain of Reasoning

1. The request line says `HTTP/1.0`.
2. RFC 9112 §6.1 forbids `Transfer-Encoding` in a response unless the request indicated HTTP/1.1 or later.
3. The response must therefore be delimited by `Content-Length` or by closing the connection.
4. A `Transfer-Encoding` header in the response, whatever its value and status code, violates the MUST NOT.

### Scoring Justification

**Scored (MUST NOT).**

- **Pass:** any response without `Transfer-Encoding`.
- **Warn:** connection closed with no response. The server declined the HTTP/1.0 request, so there is nothing to check.
- **Fail:** a response with `Transfer-Encoding`, or a timeout.

## Sources

- [RFC 9112 Section 6.1 -- Transfer-Encoding](https://www.rfc-editor.org/rfc/rfc9112#section-6.1)
- [RFC 9112 Section 6.3 -- Message Body Length](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
