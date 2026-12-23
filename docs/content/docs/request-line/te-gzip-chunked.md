---
title: "TE Gzip Chunked — HTTP/1.1 Compliance"
description: "A chunked POST whose content is also compressed with the gzip transfer coding. Tested against RFC 9112 §6.1."
weight: 38
---

| | |
|---|---|
| **Test ID** | `COMP-TE-GZIP-CHUNKED` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) |
| **Requirement** | SHOULD respond with 501 if the coding is not understood |
| **Expected** | `501` or the decoded body = Pass; `4xx`, close, compressed octets or static `2xx` = Warn; body lost or changed = Fail |

## What it sends

A POST with two transfer codings. The body is one chunk with the 25 octets (hex `19`) of `hello` compressed by gzip.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: gzip, chunked\r\n
\r\n
19\r\n
<25 octets of gzip data>\r\n
0\r\n
\r\n
```

## What the RFC says

> "A server that receives a request message with a transfer coding it does not understand SHOULD respond with 501 (Not Implemented)." -- RFC 9112 Section 6.1

> "Transfer-Encoding: gzip, chunked indicates that the content has been compressed using the gzip coding and then chunked using the chunked coding while forming the message body." -- RFC 9112 Section 6.1

> "gzip (and x-gzip)" -- RFC 9112 Section 7.2

## Why it matters

The length of this message is clear, because chunked is the last coding. The content is not: a server that only removes the chunks gives the application 25 compressed octets in place of `hello`, and nobody is told. A filter that searches the body for patterns does not see the text either.

## Deep Analysis

### Chain of Reasoning

1. `gzip` is a registered transfer coding, and a server does not have to support it.
2. A server that does not understand it SHOULD say so with `501`. A `4xx` or a close refuses the request as well, so nothing wrong reaches the application, but it is not the recommended answer.
3. [`COMP-UNKNOWN-TE-501`](/docs/request-line/unknown-te-501.html) sends `gzip` alone. There the length of the body is unknown, and a `400` is required. Here the length is clear, so only the sentence about `501` applies.
4. A server that understands both codings gives the application `hello`. The echo shows it.
5. A server that accepts the request and passes on compressed octets does what the SHOULD advises against.

### Scoring Justification

**Scored (SHOULD).**

- **Pass:** `501`, or a `2xx` with the echo `hello`.
- **Warn:** any `4xx` or a close: refused, but not with the recommended answer, as for `COMP-UNKNOWN-METHOD`. Also `2xx` with the compressed octets, or a static `2xx` that does not show what the application got.
- **Fail:** a `2xx` without the body or with something else, any other status, or no answer.

## Sources

- [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1)
- [RFC 9112 §7.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.2)
