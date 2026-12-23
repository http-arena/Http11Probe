---
title: "Smuggled GET In Rejected Body — Request Smuggling"
description: "A POST that must be rejected, with a request as its body. Tested against RFC 9112 §9.3."
weight: 71
---

| | |
|---|---|
| **Test ID** | `SMUG-REJECTED-BODY-SMUGGLED-GET` |
| **Category** | Smuggling |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3) |
| **Requirement** | MUST read the body or close |
| **Expected** | `400` or another error, or close = Pass; one `2xx`, or two refusals and close = Warn; any other second response = Fail |

## What it does

### Step 1: a POST with a space in front of a colon, the body later

First write:

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Bad : v\r\n
Content-Length: 48\r\n
\r\n
```

300 ms later, the 48 octets of the body:

```http
GET /echo HTTP/1.1\r\n
Host: a\r\n
X-Smuggled: yes\r\n
\r\n
```

The space in `X-Bad :` is an error that a server MUST answer with `400`. The data is a request to `/echo`. If the server runs it, the answer shows the field `X-Smuggled`.

## What the RFC says

> "A server MUST read the entire request message body or close the connection after sending its response; otherwise, the remaining data on a persistent connection would be misinterpreted as the next request." -- RFC 9112 Section 9.3

## Why it matters

Whoever can send a request with a body through a proxy can also add a faulty field that the proxy lets pass and the server refuses. If the server then stays on the connection and reads the body as the next request, this request was never checked by the proxy.

## Deep Analysis

### Chain of Reasoning

1. The server answers `400` for the field. Whether it also understands `Content-Length` does not matter.
2. After the answer it has two choices: read the 48 octets as the body, or close the connection.
3. A second response shows that it did neither.

### Scoring Justification

**Scored (MUST).**

- **Pass:** one error status, or a close without an answer.
- **Warn:** one `2xx`: the faulty field was accepted, which `RFC9110-5.6.2-SP-BEFORE-COLON` scores. Or two refusals and a close: the body was parsed as a request, but nothing ran.
- **Fail:** any other second response, a `3xx`, or no answer.

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
