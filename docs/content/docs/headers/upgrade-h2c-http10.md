---
title: "Upgrade H2C HTTP/1.0 — HTTP/1.1 Compliance"
description: "An HTTP/1.0 request that offers an upgrade to h2c. The server must ignore the offer. Tested against RFC 9110 §7.8."
weight: 29
---

| | |
|---|---|
| **Test ID** | `COMP-UPGRADE-H2C-HTTP10` |
| **Category** | Compliance |
| **Type** | Sequence (2 steps) |
| **RFC** | [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) |
| **Requirement** | MUST ignore the field |
| **Expected** | `2xx` = Pass; HTTP/1.0 refused also without the offer = Warn; `101`, or refused because of the offer = Fail |

## What it does

### Step 1: control, a request of version 1.0 without an offer

```http
GET / HTTP/1.0\r\n
Host: localhost:8080\r\n
\r\n
```

### Step 2: the same with a complete offer to switch to HTTP/2, on a new connection

```http
GET / HTTP/1.0\r\n
Host: localhost:8080\r\n
Connection: Upgrade, HTTP2-Settings\r\n
Upgrade: h2c\r\n
HTTP2-Settings: AAMAAABkAAQAoAAAAAIAAAAA\r\n
\r\n
```

## What the RFC says

> "A server that receives an Upgrade header field in an HTTP/1.0 request MUST ignore that Upgrade field." -- RFC 9110 Section 7.8

## Why it matters

An HTTP/1.0 client or proxy does not know `101`. If a proxy passes on the field without understanding it and the server switches, the proxy goes on reading HTTP/1 where the server speaks another protocol, and requests can pass it unseen. [`WS-UPGRADE-HTTP10`](/docs/websockets/upgrade-http10.html) checks the same rule with a WebSocket offer, which needs a WebSocket endpoint; h2c needs none.

## Deep Analysis

### Chain of Reasoning

1. The version of the request is 1.0, so the server MUST act as if `Upgrade` were not there.
2. What is left is the request of step 1, so it should be served in the same way.
3. A `101` switches the protocol, which is what the rule forbids. A refusal that step 1 did not get is about the offer, so the server did not ignore it.
4. A server may refuse HTTP/1.0 altogether. Then both steps are refused, and the offer plays no part.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx`.
- **Warn:** no `2xx` in either step. The server refuses HTTP/1.0 as such, which `COMP-HTTP10-DEFAULT-CLOSE` looks at.
- **Fail:** `101`, or any other answer than a `2xx` (also a close or no answer) although step 1 got a `2xx`.

## Sources

- [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8)
