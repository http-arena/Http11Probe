---
title: "Chunk Size Trailing OWS — Request Smuggling"
description: "A chunked request with trailing whitespace after the chunk-size token. Tested against RFC 9112 §7.1."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-SIZE-TRAILING-OWS` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) |
| **Requirement** | No RFC keyword; rejecting is the defensive choice |
| **Expected** | `400` or close |

## What it sends

A chunked request with trailing whitespace after the chunk-size token.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
5 \r\n
hello\r\n
0\r\n
\r\n
```

## What the RFC says

> "chunk-size = 1*HEXDIG" -- RFC 9112 Section 7.1

Whitespace is not part of `HEXDIG`; trailing OWS in chunk-size is invalid.

## Why it matters

Some parsers trim this value while others reject it. Differential behavior can create request boundary disagreements.

### Requirement level

RFC 9112 §7.1 defines the chunked grammar, but no rule says what a recipient must do with a chunk that breaks it, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. Rejecting is still the defensive choice: a parser that recovers can disagree with another parser about where the chunk ends, which is how chunked request smuggling works. The test is labelled N/A (no RFC keyword), like the other defensive tests; its verdicts are unchanged.

## Sources

- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
