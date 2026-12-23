---
title: "Chunked TE Case — HTTP/1.1 Compliance"
description: "A valid chunked POST with Transfer-Encoding: Chunked, written with a capital C. Tested against RFC 9112 §7."
weight: 16
---

| | |
|---|---|
| **Test ID** | `COMP-CHUNKED-TE-CASE` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §7](https://www.rfc-editor.org/rfc/rfc9112#section-7), [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) |
| **Requirement** | MUST decode the body |
| **Expected** | `2xx` with the echo |

## What it sends

A valid chunked POST. The name of the coding starts with a capital letter.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: Chunked\r\n
\r\n
5\r\n
hello\r\n
0\r\n
\r\n
```

## What the RFC says

> "All transfer-coding names are case-insensitive and ought to be registered within the HTTP Transfer Coding registry, as defined in Section 7.3." -- RFC 9112 Section 7

> "A recipient MUST be able to parse and decode the chunked transfer coding." -- RFC 9112 Section 7.1

## Why it matters

A server that compares the name letter by letter does not see the framing. If it then ignores the field, it takes the chunks for the next request, and a proxy in front that knows the coding disagrees with it about where the request ends. [`SMUG-TE-CASE-MISMATCH`](/docs/smuggling/te-case-mismatch.html) sends the same value next to a `Content-Length`, where a refusal is allowed. Here the request is valid.

## Deep Analysis

### Chain of Reasoning

1. `Chunked` and `chunked` are the same coding.
2. It is the only coding, so the body is framed correctly and has the content `hello`.
3. A server MUST be able to decode it.

### Scoring Justification

**Scored (MUST).** The verdicts are those of `COMP-CHUNKED-BODY`. A server that fails there fails here as well; one that fails only here compares the name letter by letter.

- **Pass:** `2xx` with `hello`, or a static `2xx`.
- **Fail:** another body, any other status, a close, or no answer.

## Sources

- [RFC 9112 §7](https://www.rfc-editor.org/rfc/rfc9112#section-7)
- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
