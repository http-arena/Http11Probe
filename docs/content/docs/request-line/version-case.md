---
title: "Version Case — HTTP/1.1 Compliance"
description: "A GET request with lowercase http/1.1 instead of HTTP/1.1. Tested against RFC 9112 §2.3."
weight: 30
---

| | |
|---|---|
| **Test ID** | `COMP-VERSION-CASE` |
| **Category** | Compliance |
| **Scored** | Yes |
| **RFC** | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) |
| **RFC Level** | SHOULD |
| **Expected** | `400` or connection close; `505` = Warn; `301` = Pass; `2xx` = Warn |

## What it sends

A GET request with lowercase `http/1.1` instead of `HTTP/1.1`.

```http
GET / http/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "HTTP-version is case-sensitive." — RFC 9112 §2.3

> "HTTP-version = HTTP-name '/' DIGIT '.' DIGIT" — RFC 9112 §2.3

> "HTTP-name = %x48.54.54.50 ; 'HTTP'" — RFC 9112 §2.3

The ABNF specifies the exact octets `H`, `T`, `T`, `P` — only uppercase matches.

## Why it matters

A server that accepts `http/1.1` as valid is performing case-insensitive comparison on the HTTP version, which violates the protocol specification. While unlikely to cause security issues on its own, lenient parsing of protocol-level tokens can mask deeper parsing inconsistencies that smuggling attacks exploit.

## Verdicts

- **Pass** — Server rejects with `400` or closes the connection
- **Pass** — Server answers `301` with the request-target properly encoded, the RFC's other recommended answer
- **Warn** — Server accepts the request: RFC 9112 §3.2 asks recipients to reject an invalid request-line at SHOULD level ("A recipient SHOULD NOT attempt to autocorrect and then process the request without a redirect"), so accepting it is a deviation rather than a violation

### Other rejection codes

A server that answers `505 (HTTP Version Not Supported)` has rejected the request too, just with a different code from the `400` that RFC 9112 asks for: "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." A `505` scores **Warn**, not Fail.

### Requirement level

The request-line here does not match the RFC 9112 grammar, which makes it an invalid request-line. RFC 9112 §3.2 asks for a 400 at SHOULD level: "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." No rule raises that to a MUST, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. The test is labelled SHOULD; its verdicts are unchanged.

## Sources

- [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3)
