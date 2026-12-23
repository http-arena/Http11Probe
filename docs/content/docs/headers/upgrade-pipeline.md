---
title: "Upgrade Pipeline — HTTP/1.1 Compliance"
description: "Two pipelined requests, the first of which offers an upgrade that no server knows. Both must be answered. Tested against RFC 9112 §9.3.2."
weight: 30
---

| | |
|---|---|
| **Test ID** | `COMP-UPGRADE-PIPELINE` |
| **Category** | Compliance |
| **Type** | Sequence (3 steps) |
| **RFC** | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2), [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8), [RFC 9931 §3](https://www.rfc-editor.org/rfc/rfc9931#section-3) |
| **Requirement** | MUST answer every request in order |
| **Expected** | All requests answered in order = Pass; close, no pipelining at all, or too slow = Warn; a request skipped = Fail |

## What it does

### Step 1: control, two requests in one write

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Seq: control-second\r\n
\r\n
```

### Step 2: the same, but the first request offers an upgrade

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Connection: Upgrade\r\n
Upgrade: made-up/1.0\r\n
\r\n
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Seq: behind-offer\r\n
\r\n
```

### Step 3: one more request on the same connection

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Seq: last-one\r\n
\r\n
```

The echo copies `X-Seq` into the answer, so the values show which requests were served, and in which order. The step in which an answer arrives does not matter, and behind the last request the probe gives slow answers another half a second.

## What the RFC says

> "A server MAY ignore a received Upgrade header field if it wishes to continue using the current protocol on that connection. Upgrade cannot be used to insist on a protocol change." -- RFC 9110 Section 7.8

> "A server MAY process a sequence of pipelined requests in parallel if they all have safe methods (Section 9.2.1 of [HTTP]), but it MUST send the corresponding responses in the same order that the requests were received." -- RFC 9112 Section 9.3.2

> "After rejecting a request, the server will continue to interpret bytes received on that connection in accordance with HTTP/1.1." -- RFC 9931 Section 3

> "There is no general requirement to close the connection in response to a rejected transition, and keeping the connection open has performance advantages if additional HTTP requests to this server are likely." -- RFC 9931 Section 5

## Why it matters

A server that hands the connection over to the code for upgrades has often read more than the first request. If no handler wants the upgrade and the connection comes back, the octets behind the first request can be gone. The client then waits for an answer that never comes, or takes the next answer for the wrong request.

## Deep Analysis

### Chain of Reasoning

1. No server knows the protocol `made-up`, so the offer is ignored or refused, and the connection stays HTTP/1.1. Any final status counts as an answer to it.
2. The request behind it was received, so it MUST be answered in its turn.
3. A server that closes the connection tells the client that the rest was not served, and the client can send it again.
4. The control shows whether the server handles pipelined requests at all. If it does not, the offer is not the reason.

### Scoring Justification

**Scored (MUST).**

- **Pass:** all five requests are answered in order, or both pairs are and then the connection closes.
- **Warn:** the connection closes earlier, the control loses its second request too, the request behind the offer gets an error, or the answers come too late to judge.
- **Fail:** the request behind the offer is skipped and the next one is answered, the answers come in the wrong order, or an open connection stays silent.

## Sources

- [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2)
- [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8)
- [RFC 9931 §3](https://www.rfc-editor.org/rfc/rfc9931#section-3)
- [RFC 9931 §5](https://www.rfc-editor.org/rfc/rfc9931#section-5)
