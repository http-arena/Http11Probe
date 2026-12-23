---
title: "Expect 100 CL Desync — Request Smuggling"
description: "A POST with Expect: 100-continue and immediate body bytes, followed by a second GET on the same connection. Tested against RFC 9110 §10.1.1."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-EXPECT-100-CL-DESYNC` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) |
| **Requirement** | Unscored |
| **Expected** | `417`/`400`/close preferred; body parsed as a request = Fail |

## What it sends

A `POST` with `Expect: 100-continue` and the body `hello\r\n` right behind it, followed by a second `GET` on the same connection.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 7\r\n
Expect: 100-continue\r\n
\r\n
hello\r\n

GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

The body ends in CRLF on purpose. If the server leaves it unread, `hello` is then a request-line of its own, and an invalid one. Without the CRLF it would merge with the follow-up into `helloGET / HTTP/1.1`, an unknown method that many servers answer with `200`, and nobody would notice.

## What the RFC says

> "The 100 (Continue) interim response indicates that the initial part of a request has been received and has not yet been rejected by the server." -- RFC 9110 Section 10.1.1

This test checks whether servers that accept this flow keep connection framing safe for the next request.

## Partial Coverage Note

Existing test `SMUG-EXPECT-100-CL` checks one request. This desync variant verifies the post-response connection state using a second request.

## Why it matters

Desync risk appears when a server issues a final response without fully consuming the declared body.

## Verdicts

- **Pass** — the first request gets a `400` or `417`, the connection is closed, or the follow-up gets a normal `2xx`.
- **Warn** — any other answer to either request, or none.
- **Fail** — the body was parsed as a request: a second answer comes right behind the first one, or the follow-up gets a `400`. This counts whatever the first answer was, because a server that refuses a request can leave its body unread as well. RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its response".

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
- [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1)
