---
title: "GET CL Body Desync — Request Smuggling"
description: "A GET with Content-Length: 5 and body hello, followed by a second GET on the same socket. Tested against RFC 9110 §9.3.1."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-GET-CL-BODY-DESYNC` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1) |
| **Requirement** | Unscored |
| **Expected** | `400`/close/pass-through; body parsed as a request = Fail |

## What it sends

A `GET` with `Content-Length: 7` and body `hello\r\n`, followed by a second `GET` on the same socket.

```http
GET / HTTP/1.1\r\n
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

> "Content received in a GET request has no generally defined semantics... and might lead some implementations to reject the request and close the connection because of its potential as a request smuggling attack." -- RFC 9110 Section 9.3.1

This test extends the GET-with-body case into a sequence to detect unread-body desynchronization.

## Partial Coverage Note

Existing test `COMP-GET-WITH-CL-BODY` already checks single-request behavior. This test adds a follow-up request to detect connection poisoning.

## Why it matters

Single-request `2xx` is not enough to prove safety. The second request reveals whether body bytes were consumed or leaked into the next parse.

## Verdicts

- **Pass** — the first request gets a `400`, the connection is closed, or the follow-up gets a normal `2xx`.
- **Warn** — any other answer to the follow-up, or none.
- **Fail** — the body was parsed as a request: a second answer comes right behind the first one, or the follow-up gets a `400`. This counts whatever the first answer was, because a server that refuses a request can leave its body unread as well. RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its response". Also Fail if the first request gets any other status, or no response.

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
- [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1)
