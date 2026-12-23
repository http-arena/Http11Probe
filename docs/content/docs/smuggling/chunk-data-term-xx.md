---
title: "Chunk Data Terminator XX — Request Smuggling"
description: "Two letters stand where the CRLF behind the chunk data belongs. Tested against RFC 9112 §7.1."
weight: 65
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-DATA-TERM-XX` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) |
| **Requirement** | No RFC keyword; rejecting is the defensive choice |
| **Expected** | `400` or close |

## What it sends

A chunk with 5 octets of data, then `XX` where CRLF belongs, then the last chunk.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
5\r\n
helloXX0\r\n
\r\n
```

## What the RFC says

> "chunk = chunk-size [ chunk-ext ] CRLF chunk-data CRLF" -- RFC 9112 Section 7.1

## Why it matters

Some parsers read the data and then skip two octets without looking at them. That is dangerous next to a parser that accepts a bare LF at this place: it takes one octet, and the other one takes the first digit of the next chunk size as well. The two then read different sizes, and data can become a request.

The other tests for this place, [`SMUG-CHUNK-SPILL`](/docs/smuggling/chunk-spill.html), [`SMUG-CHUNK-LF-TERM`](/docs/smuggling/chunk-lf-term.html) and [`SMUG-CHUNK-MISSING-TRAILING-CRLF`](/docs/smuggling/chunk-missing-trailing-crlf.html), have another number of octets here. A parser that skips two octets then loses its place and refuses the request for that reason. Only with exactly two octets does the missing check show. A server that fails here and passes those three does not look at the two octets. One that fails those too has another fault.

## Deep Analysis

### Chain of Reasoning

1. The grammar has a CRLF behind `chunk-data`, and `XX` is something else. The body is not a valid chunked body.
2. RFC 9112 has no sentence with a keyword for this fault, so the level is N/A.
3. Nobody sends this by accident. Refusing it costs nothing and closes the gap between two parsers.

### Scoring Justification

**Scored (N/A).** As for the other faults in the chunk framing.

- **Pass:** `400`, or a close without an answer.
- **Fail:** `2xx` or any other status, or no answer.

## Sources

- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
