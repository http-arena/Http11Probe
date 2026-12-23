---
title: "POST CL Truncated EOF — HTTP/1.1 Compliance"
description: "A POST that declares 10 octets, sends 5 and ends the stream. Tested against RFC 9112 §6.3."
weight: 18
---

| | |
|---|---|
| **Test ID** | `COMP-POST-CL-TRUNCATED-EOF` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3), [RFC 9112 §8](https://www.rfc-editor.org/rfc/rfc9112#section-8) |
| **Requirement** | MUST treat the message as incomplete and close |
| **Expected** | Close, with or without an error status = Pass; `2xx` and close = Warn; error status without a close = Warn; `2xx` without a close, or with octets that were never sent = Fail |

## What it sends

A POST that declares 10 octets and sends 5. Then the probe closes its sending side, so the server reads the end of the stream. The probe can still receive.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 10\r\n
\r\n
hello
```

[`COMP-POST-CL-UNDERSEND`](/docs/body/post-cl-undersend.html) sends the same octets and leaves the stream open.

## What the RFC says

> "If the sender closes the connection or the recipient times out before the indicated number of octets are received, the recipient MUST consider the message to be incomplete and close the connection." -- RFC 9112 Section 6.3

> "A server that receives an incomplete request message, usually due to a canceled request or a triggered timeout exception, MAY send an error response prior to closing the connection." -- RFC 9112 Section 8

> "Note that a TCP connection that is half-closed by the client does not delimit a request message, nor does it imply that the client is no longer interested in a response." -- RFC 9112 Section 9.6

## Why it matters

This is what an upload looks like when the client gives up or its process ends. If the application gets the half as a complete body, it stores half a file or books half an order, and nothing tells it that the rest is missing. A server that reserves ten octets and fills five can even pass on what the memory held before.

## Deep Analysis

### Chain of Reasoning

1. The header section promises 10 octets, and the stream ends after 5. Nothing more can come.
2. Only `Content-Length` says where the body ends, and the end of the stream does not change that. The message is incomplete, and the server MUST treat it as such.
3. An error status is allowed before the close. A `2xx` says that the request was processed.
4. A server that streams its answer can have sent the `200` before the stream ended. It can then cut its own answer off, which tells the client the same.
5. A complete `2xx` does not show whose fault it is. The server can have passed the half on as a complete body. Or it has reported the missing half, and the application ignored the error: in Go, for example, reading the body then returns `io.ErrUnexpectedEOF`. From the outside both look the same, so this is a Warn.
6. An echo with more than `hello` does show it. The client never sent these octets, so the server filled up the missing half and passed the body on as complete.

### Scoring Justification

**Scored (MUST).**

- **Pass:** a close without an answer, or behind a `3xx`, `4xx` or `5xx`. Also a `2xx` that ends before its own framing says so.
- **Warn:** a complete `2xx`, then a close. Or a `3xx`, `4xx` or `5xx`, but the connection stays open.
- **Fail:** a `2xx`, and the connection stays open or the echo has octets that the client never sent. Or neither an answer nor a close.

## Sources

- [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
- [RFC 9112 §8](https://www.rfc-editor.org/rfc/rfc9112#section-8)
- [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6)
