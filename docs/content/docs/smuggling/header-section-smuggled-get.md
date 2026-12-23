---
title: "Smuggled GET In Header Section — Request Smuggling"
description: "A GET request with a second request-line among its header fields. Tested against RFC 9112 §2.2."
weight: 68
---

| | |
|---|---|
| **Test ID** | `SMUG-HEADER-SECTION-SMUGGLED-GET` |
| **Category** | Smuggling |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) |
| **Requirement** | SHOULD respond with 400 and close |
| **Expected** | `400` or close = Pass; one `2xx` = Warn; two responses = Fail |

## What it does

### Step 1: one header section with two request-lines

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
GET /echo HTTP/1.0\r\n
X-Smuggled: yes\r\n
\r\n
```

The first empty line stands at the end, so this is one header section with a line that is no field. The hidden request says HTTP/1.0, because such a request is complete without `Host`. A second `Host` would be a fault of its own, and `RFC9110-5.4-DUPLICATE-HOST` checks that one.

## What the RFC says

> "When a server listening only for HTTP request messages, or processing what appears from the start-line to be an HTTP request message, receives a sequence of octets that does not match the HTTP-message grammar aside from the robustness exceptions listed above, the server SHOULD respond with a 400 (Bad Request) response and close the connection." -- RFC 9112 Section 2.2

## Why it matters

A request ends with an empty line. If a server starts a new one at a line that looks like a request-line, it sees two requests where a proxy in front saw one with an odd header line. The second one passes the proxy unseen.

## Deep Analysis

### Chain of Reasoning

1. A field line needs a colon behind its name. `GET /echo HTTP/1.0` has none, so the message does not match the grammar.
2. The server SHOULD answer `400` and close.
3. A server that skips the line breaks the SHOULD, but still sees one request.
4. Two responses show that the server saw two requests.

### Scoring Justification

**Scored (SHOULD).**

- **Pass:** one `400`, or a close without an answer.
- **Warn:** one `2xx`: the line was ignored. Or two refusals and a close: the server saw two requests, but nothing ran.
- **Fail:** any other second response, a `2xx` that comes from `/echo`, any other status, or no answer.

## Sources

- [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
