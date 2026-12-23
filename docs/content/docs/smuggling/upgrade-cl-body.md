---
title: "Upgrade With Body — Request Smuggling"
description: "A POST that offers an upgrade to h2c and has a body. The body is a request. Tested against RFC 9112 §9.3."
weight: 72
---

| | |
|---|---|
| **Test ID** | `SMUG-UPGRADE-CL-BODY` |
| **Category** | Smuggling |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3), [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) |
| **Requirement** | MUST read the body or close |
| **Expected** | One `2xx` with the whole body, or `101` = Pass; a refusal, a close or another body = Warn; a second response = Fail |

## What it does

### Step 1: header section first, body 300 ms later

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Connection: Upgrade, HTTP2-Settings\r\n
Upgrade: h2c\r\n
HTTP2-Settings: AAMAAABkAAQAoAAAAAIAAAAA\r\n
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

`curl --http2` sends these fields for a POST to an `http://` URL. The data is a request to `/echo`. If the server runs it, the answer shows the field `X-Smuggled`.

## What the RFC says

> "A server MUST read the entire request message body or close the connection after sending its response; otherwise, the remaining data on a persistent connection would be misinterpreted as the next request." -- RFC 9112 Section 9.3

> "A server MAY ignore a received Upgrade header field if it wishes to continue using the current protocol on that connection. Upgrade cannot be used to insist on a protocol change." -- RFC 9110 Section 7.8

## Why it matters

A server hands an upgrade request to other code than a normal one. If that code decides against the upgrade and returns the connection, it may have forgotten that a body follows. The body is then read as the next request. Unlike most smuggling attacks this one needs no faulty octet at all.

## Deep Analysis

### Chain of Reasoning

1. The offer is optional for the server. A server that ignores it treats the request as a normal POST.
2. The POST has a body of 48 octets, and the server MUST read it or close.
3. A server that accepts the offer answers `101` and goes on with HTTP/2. That is right as well.
4. A server that refuses the request and does not run the body keeps this rule. But the request is valid, and a refusal breaks a common client.

### Scoring Justification

**Scored (MUST).**

- **Pass:** one `2xx` with all 48 octets, a static `2xx`, or `101` with `Upgrade: h2c`.
- **Warn:** one refusal, a close without an answer, or a `2xx` with another body. The body did not run, but the client did not get what it asked for. Also two refusals and a close.
- **Fail:** any other second response, a `2xx` that comes from `/echo`, a `101` for another protocol, a `3xx`, or no answer.

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
- [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8)
