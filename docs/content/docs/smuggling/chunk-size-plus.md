---
title: "Chunk Size Plus — Request Smuggling"
description: "A chunked request where chunk-size is prefixed by +. Tested against RFC 9112 §7.1."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-CHUNK-SIZE-PLUS` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) |
| **Requirement** | No RFC keyword; rejecting is the defensive choice |
| **Expected** | `400` or close |

## What it sends

A chunked request where chunk-size is prefixed by `+`.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\r\n
\r\n
+5\r\n
hello\r\n
0\r\n
\r\n
```

## What the RFC says

> "chunk-size = 1*HEXDIG" -- RFC 9112 Section 7.1

The plus sign is not a hexadecimal digit. The chunk-size token is invalid.

## Why it matters

Lenient numeric parsing (`+5`) in one component and strict parsing in another creates parser disagreement and desync opportunities.

### Requirement level

RFC 9112 §7.1 defines the chunked grammar, but no rule says what a recipient must do with a chunk that breaks it, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. Rejecting is still the defensive choice: a parser that recovers can disagree with another parser about where the chunk ends, which is how chunked request smuggling works. The test is labelled N/A (no RFC keyword), like the other defensive tests; its verdicts are unchanged.

## Sources

- [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1)
