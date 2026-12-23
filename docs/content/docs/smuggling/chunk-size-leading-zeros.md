---
title: "Chunk Size Leading Zeros — Request Smuggling"
description: "A chunk size with a zero in front: 030 is 48 octets. The chunk data is a request. Tested against RFC 9112 §7.1."
weight: 67
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-SIZE-LEADING-ZEROS` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) |
| **Requirement** | MUST decode the chunk |
| **Expected** | `2xx` with the chunk data = Pass; `400` or close = Warn; a second response or another body = Fail |

## What it sends

A valid chunked POST. The chunk size is written with a zero in front: `030` is hex for 48.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
030\r\n
GET /echo HTTP/1.1\r\n
Host: a\r\n
X-Smuggled: yes\r\n
\r\n
\r\n
0\r\n
\r\n
```

The data is a request to `/echo`. If the server runs it, the answer shows the field `X-Smuggled`.

## What the RFC says

> "The chunk-size field is a string of hex digits indicating the size of the chunk-data in octets." -- RFC 9112 Section 7.1

> "A recipient MUST be able to parse and decode the chunked transfer coding." -- RFC 9112 Section 7.1

> "chunk-size = 1*HEXDIG" -- RFC 9112 Section 7.1

## Why it matters

A parser that looks only at the first digit takes `030` for the last chunk, and the body ends there for it. What follows is chunk data for every other parser, and a request for this one. An attacker can hide a request in a body that a proxy forwards as data.

## Deep Analysis

### Chain of Reasoning

1. The grammar allows any number of digits, so the zero in front is valid.
2. The size is 48, and the chunk has 48 octets.
3. A parser that stops at the `0` goes on with the data, and the data is a complete request.

### Scoring Justification

**Scored (MUST).** As in `SMUG-CL-LEADING-ZEROS`, a refusal is strict but harmless.

- **Pass:** one `2xx` with the chunk data, or a static `2xx`.
- **Warn:** `400`, or a close without an answer. Also two refusals and a close: the data was parsed as a request, but nothing ran.
- **Fail:** any other second response, a `2xx` with another body, any other status, or no answer.

## Sources

- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
