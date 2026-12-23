---
title: "Case TE — Header Normalization"
description: "A POST request with TRANSFER-ENCODING: chunked in capitals and a valid chunked body. Field names are case-insensitive, so it must work like Transfer-Encoding. Tested against RFC 9110 §5.1."
weight: 4
---

| | |
|---|---|
| **Test ID** | `NORM-CASE-TE` |
| **Category** | Normalization |
| **Scored** | No |
| **RFC** | [RFC 9110 §5.1](https://www.rfc-editor.org/rfc/rfc9110#section-5.1) |
| **Expected** | `2xx` with the body echoed |

## What it sends

A POST request with a valid chunked body, framed by `TRANSFER-ENCODING` in capitals.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
TRANSFER-ENCODING: chunked\r\n
\r\n
5\r\n
hello\r\n
0\r\n
\r\n
```

## What the RFC says

RFC 9110 Section 5.1:

> "Field names are case-insensitive and ought to be registered within the "Hypertext Transfer Protocol (HTTP) Field Name Registry"; see Section 16.3.1."

`TRANSFER-ENCODING` and `Transfer-Encoding` are the same field, so the server has to decode the body as chunks.

## Pass / Fail

**Pass:** Server answers `2xx` and echoes `hello`. A static `2xx` response also passes, because it does not show the body.
**Fail:** Any other answer. The usual sign of a server that does not recognize the name is an empty echo: it sees a request without a body.

A server that cannot read a chunked body at all fails here too. `COMP-CHUNKED-BODY` sends the same body under the usual name, so compare the two before blaming the capitals.

## Why it matters

A server that misses the field sees no body and reads the chunks as the next request on the connection. If a proxy in front of it does know the field, the two disagree about where the request ends, which is how request smuggling starts.

Until December 2026 this test sent the field next to a valid `Content-Length` and failed servers that showed its name in another casing. That is allowed, so the test now checks what the RFC requires. It stays **unscored**.
