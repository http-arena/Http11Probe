---
title: "Smuggled GET In Trailer — Request Smuggling"
description: "A chunked POST whose trailer section contains the text of a request. Tested against RFC 9112 §7.1.2."
weight: 69
---

| | |
|---|---|
| **Test ID** | `SMUG-TRAILER-SMUGGLED-GET` |
| **Category** | Smuggling |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2), [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1), [RFC 9110 §6.5](https://www.rfc-editor.org/rfc/rfc9110#section-6.5) |
| **Requirement** | MUST read the trailer section as a part of the body |
| **Expected** | One `2xx` = Pass; refused = Warn; two responses = Fail |

## What it does

### Step 1: a chunked POST with two trailer fields

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
5\r\n
hello\r\n
0\r\n
X:GET /echo HTTP/1.0\r\n
X-Smuggled: yes\r\n
\r\n
```

The trailer fields are `X`, with the value `GET /echo HTTP/1.0`, and `X-Smuggled`. The hidden request says HTTP/1.0, because such a request is complete without `Host`. `Host` is not allowed in a trailer section, and `SMUG-TRAILER-HOST` checks that.

## What the RFC says

> "A recipient that removes the chunked coding from a message MAY selectively retain or discard the received trailer fields." -- RFC 9112 Section 7.1.2

> "A recipient MUST be able to parse and decode the chunked transfer coding." -- RFC 9112 Section 7.1

> "Trailer fields ought to be processed and stored separately from the fields in the header section to avoid contradicting message semantics known at the time the header section was complete." -- RFC 9110 Section 6.5

## Why it matters

Many proxies drop the trailer section (RFC 9110 §6.5.1). One that keeps it passes these lines on as fields and sees nothing wrong with them. If the server behind it reads the section as something else, it finds a request that the proxy never saw.

## Deep Analysis

### Chain of Reasoning

1. The trailer section belongs to the body. It ends with the empty line.
2. Both lines are field lines: a name, a colon, a value.
3. The server may keep the fields or drop them. In both cases the message is one request.
4. The value of `X` starts right behind the colon, so a parser that starts at the wrong octet finds a complete request there.

### Scoring Justification

**Scored (MUST).**

- **Pass:** one `2xx`. Whether the application gets the data is checked by `COMP-CHUNKED-TRAILER-VALID`.
- **Warn:** one refusal, or a close without an answer. `COMP-CHUNKED-TRAILER-VALID` scores servers that refuse trailer fields. Also two refusals and a close: nothing ran.
- **Fail:** any other second response, a `2xx` that comes from `/echo`, a `3xx`, or no answer.

## Sources

- [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2)
- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
- [RFC 9110 §6.5](https://www.rfc-editor.org/rfc/rfc9110#section-6.5)
