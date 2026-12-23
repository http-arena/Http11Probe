---
title: "OPTIONS CL Body Desync — Request Smuggling"
description: "An OPTIONS request with Content-Length: 5 and body hello, followed by a second GET on the same connection. Tested against RFC 9110 §9.3.7."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-OPTIONS-CL-BODY-DESYNC` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §9.3.7](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.7) |
| **Requirement** | Unscored |
| **Expected** | `400`/close/pass-through; body parsed as a request = Fail |

## What it sends

An `OPTIONS` request with `Content-Length: 7` and body `hello\r\n`, followed by a second `GET` on the same connection.

```http
OPTIONS / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 7\r\n
\r\n
hello\r\n

GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

The body ends in CRLF on purpose. If the server leaves it unread, `hello` is then a request-line of its own, and an invalid one. Without the CRLF it would merge with the follow-up into `helloGET / HTTP/1.1`, an unknown method that many servers answer with `200`, and nobody would notice.

## What the RFC says

> "A client that generates an OPTIONS request containing content MUST send a valid Content-Type header field describing the representation media type." -- RFC 9110 Section 9.3.7

While server behavior differs across frameworks, this sequence checks whether body handling leaves the connection in a desynchronized state.

## Partial Coverage Note

Existing test `SMUG-OPTIONS-CL-BODY` checks a single request. This variant adds a follow-up request to detect unread-body poisoning.

## Why it matters

OPTIONS is common in CORS workflows. If a server responds before consuming bytes, those bytes can corrupt the next request boundary.

## Verdicts

- **Pass** — the first request gets a `400` or `405`, the connection is closed, or the follow-up gets a normal `2xx`.
- **Warn** — any other answer to the follow-up, or none.
- **Fail** — the body was parsed as a request: a second answer comes right behind the first one, or the follow-up gets a `400`. This counts whatever the first answer was, because a server that refuses a request can leave its body unread as well. RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its response". Also Fail if the first request gets any other status, or no response.

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
- [RFC 9110 §9.3.7](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.7)
