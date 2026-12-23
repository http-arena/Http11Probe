---
title: "Smuggled GET In Pipelined Body — Request Smuggling"
description: "A GET and the header section of a POST in one write, then the body of the POST. The body is a request. Tested against RFC 9112 §9.3.2."
weight: 70
---

| | |
|---|---|
| **Test ID** | `SMUG-PIPELINED-BODY-SMUGGLED-GET` |
| **Category** | Smuggling |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2), [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) |
| **Requirement** | MUST answer the requests in order |
| **Expected** | Two responses, the second to the POST, or one and close = Pass; a static second response, or a close without any = Warn; the body run as a request, or no answer to the POST = Fail |

## What it does

### Step 1: two pipelined requests, the body of the second one later

First write:

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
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

The data is a request to `/echo`. If the server runs it, the answer shows the field `X-Smuggled`.

## What the RFC says

> "A server MAY process a sequence of pipelined requests in parallel if they all have safe methods (Section 9.2.1 of [HTTP]), but it MUST send the corresponding responses in the same order that the requests were received." -- RFC 9112 Section 9.3.2

> "If a valid Content-Length header field is present without Transfer-Encoding, its decimal value defines the expected message body length in octets." -- RFC 9112 Section 6.3

## Why it matters

A proxy may pass on pipelined requests without waiting for the answers. A server that drops what it has read behind the first request then loses the header section of the second one, and takes its body for a request. The body comes from a client, so the client decides what runs, past every check of the proxy.

It only happens if the second request arrives before the first one is answered. A server with this fault reads the same requests correctly when they come one after the other.

## Deep Analysis

### Chain of Reasoning

1. Two requests arrive, a GET and a POST with 48 octets. Both are valid.
2. The server MUST answer them in this order. The second answer belongs to the POST.
3. If the second answer shows `X-Smuggled`, but not the text `GET /echo HTTP/1.1`, it is the answer to the body.
4. A server without pipelining can close after the first answer. With `Connection: close` in it the client knows that the POST was not served.

### Scoring Justification

**Scored (MUST).**

- **Pass:** two responses, and the second is the echo of the 48 octets; or one response and a close.
- **Warn:** two responses, but the second is static and does not show which request it belongs to; or a close without any response.
- **Fail:** the body ran as a request, the answers come in the wrong order, there are more than two responses, or a request stays unanswered on an open connection.

## Sources

- [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2)
- [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
