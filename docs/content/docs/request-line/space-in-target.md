---
title: "Space In Target — HTTP/1.1 Compliance"
description: "A GET request with an unencoded space inside the request-target. Tested against RFC 9112 §3.2."
weight: 32
---

| | |
|---|---|
| **Test ID** | `COMP-SPACE-IN-TARGET` |
| **Category** | Compliance |
| **Scored** | Yes |
| **RFC** | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) |
| **RFC Level** | SHOULD |
| **Expected** | `400` or connection close; `505` = Warn; `301` = Pass; `2xx` or `404` = Warn |

## What it sends

A GET request with an unencoded space inside the request-target.

```http
GET /pa th HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

The request-target `/pa th` contains a bare space character (0x20) which is not a valid URI character.

## What the RFC says

> "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." — RFC 9112 §3.2

> "request-target = origin-form / absolute-form / authority-form / asterisk-form" — RFC 9112 §3.2

The space character is the delimiter between the method, request-target, and HTTP-version in the request-line. An unencoded space in the target makes the request-line ambiguous — the parser sees `GET /pa th HTTP/1.1` as having four tokens instead of three.

## Why it matters

A server that accepts a bare space in the request-target must be performing heuristic parsing to guess where the target ends. This ambiguity is a classic source of request smuggling and cache poisoning vulnerabilities, where different parsers in a chain disagree on the boundaries of the request-line.

## Verdicts

- **Pass** — Server rejects with `400` or closes the connection
- **Pass** — Server answers `301` with the request-target properly encoded, the RFC's other recommended answer
- **Warn** — Server accepts the request, whether it answers `2xx` or `404` for the resource: RFC 9112 §3.2 asks recipients to reject an invalid request-line at SHOULD level ("A recipient SHOULD NOT attempt to autocorrect and then process the request without a redirect"), so accepting it is a deviation rather than a violation

### Other rejection codes

A server that answers `505 (HTTP Version Not Supported)` has rejected the request too, just with a different code from the `400` that RFC 9112 asks for: "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." A `505` scores **Warn**, not Fail.

### Requirement level

The request-line here does not match the RFC 9112 grammar, which makes it an invalid request-line. RFC 9112 §3.2 asks for a 400 at SHOULD level: "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." No rule raises that to a MUST, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. The test is labelled SHOULD; its verdicts are unchanged.

## Sources

- [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
