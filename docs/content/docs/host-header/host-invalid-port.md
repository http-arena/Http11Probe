---
title: "Host Invalid Port — HTTP/1.1 Compliance"
description: "A GET request whose Host field has letters where the port belongs. Tested against RFC 9112 §3.2."
weight: 10
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-INVALID-PORT` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2), [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2), [RFC 3986 §3.2.3](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.3) |
| **Requirement** | MUST respond with 400 |
| **Expected** | `400` |

## What it sends

A GET request whose `Host` field has letters where the port belongs.

```http
GET / HTTP/1.1\r\n
Host: localhost:abc\r\n
\r\n
```

## What the RFC says

> "A server MUST respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." -- RFC 9112 Section 3.2

> "Host = uri-host [ ":" port ] ; Section 4" -- RFC 9110 Section 7.2

> "port = *DIGIT" -- RFC 3986 Section 3.2.3

## Why it matters

The value goes into routing tables, cache keys, redirects and links. Code that reads the port later throws an exception, and the client gets a `500` for its own mistake, or the application works with the host name `localhost:abc`. A proxy that cuts the value at the colon and a server that does not cut it see two different hosts.

## Deep Analysis

### Chain of Reasoning

1. A port consists of digits only, so `abc` is no port.
2. The value is not valid as a whole either: a `reg-name` cannot contain a colon.
3. The field value is therefore invalid, and the sentence above demands a `400` for that.

### Scoring Justification

**Scored (MUST).** The RFC names the status code, so a close is not enough.

- **Pass:** `400`.
- **Fail:** any other status, a close without an answer, or no answer.

## Sources

- [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
- [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2)
- [RFC 3986 §3.2.3](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.3)
