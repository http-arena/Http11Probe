---
title: "Connection Close Pipelined — HTTP/1.1 Compliance"
description: "A request with Connection: close followed by a pipelined request on the same connection. The server must not process the second one. Tested against RFC 9112 §9.6."
weight: 17
---

| | |
|---|---|
| **Test ID** | `COMP-CONNECTION-CLOSE-PIPELINED` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6) |
| **Requirement** | MUST NOT process further requests; MUST close |
| **Expected** | One `2xx` response, then close |

## What it sends

Two requests in a single write. The first carries `Connection: close`; the second is pipelined behind it.

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Connection: close\r\n
\r\n
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
X-After-Close: 1\r\n
\r\n
```

## What the RFC says

> "A server that receives a "close" connection option MUST initiate closure of the connection (see below) after it sends the final response to the request that contained the "close" connection option. The server SHOULD send a "close" connection option in its final response on that connection. The server MUST NOT process any further requests received on that connection." -- RFC 9112 Section 9.6

## Why it matters

[`CONNECTION-CLOSE`](/docs/headers/connection-close.html) checks that the server closes after a single request. It does not check what happens to bytes that already arrived behind that request. A server that has the second request in its read buffer and processes it anyway breaks the connection-close contract. An intermediary that relied on the close to delimit the exchange now has an extra response it never asked for, which is the same kind of response-queue desync that request smuggling exploits.

## Deep Analysis

### Chain of Reasoning

1. The first request carries the `close` connection option.
2. The server sends its response to that request and then MUST initiate closure.
3. The second request arrived on that connection, so the server MUST NOT process it.
4. Two status lines in the read buffer mean the second request was processed.

A server that closes the socket while the second request is still unread can make its TCP stack send a reset, which can erase the response before the client reads it. RFC 9112 §9.6 describes this and recommends closing in stages. The test treats a reset with no readable response as Warn, because it is not the violation this test checks.

### Scoring Justification

**Scored (MUST).**

- **Pass:** exactly one `2xx` response, then the connection closes.
- **Warn:** the connection closed before any response could be read.
- **Fail:** a second response, or the connection stays open after the first response, or a non-`2xx` first response, or a timeout.

## Sources

- [RFC 9112 Section 9.6 -- Tear-down](https://www.rfc-editor.org/rfc/rfc9112#section-9.6)
- [RFC 9112 Section 9.3.2 -- Pipelining](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2)
- [CONNECTION-CLOSE](/docs/headers/connection-close.html) -- the single-request variant
