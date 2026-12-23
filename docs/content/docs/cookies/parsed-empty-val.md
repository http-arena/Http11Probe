---
title: "Parsed Empty Val — Cookie Handling"
description: "Cookie with empty value parsed without crash. Part of Http11Probe's cookie parsing resilience suite (RFC 6265)."
weight: 11
---

| | |
|---|---|
| **Test ID** | `COOK-PARSED-EMPTY-VAL` |
| **Category** | Cookies |
| **Scored** | No |
| **RFC Level** | N/A |
| **Expected** | `2xx` that shows `foo`; `2xx` without it, or `400` = Warn |

## What it sends

Cookie with empty value parsed without crash.

```http
GET /cookie HTTP/1.1\r\n
Host: localhost:8080\r\n
Cookie: foo=\r\n
\r\n
```

## What the RFC says

> `cookie-value = *cookie-octet / ( DQUOTE *cookie-octet DQUOTE )` — RFC 6265 §4.1.1

The `*` allows zero octets, so `foo=` is a valid cookie.

## Why it matters

Cookies with empty values (`foo=`) are valid per RFC 6265 but can crash parsers that assume a non-empty value after the `=` sign.

## Verdicts

- **Pass** — 2xx, and the parsed cookies contain `foo`
- **Warn** — 2xx without `foo`: the framework dropped a valid cookie, so the application cannot tell an empty value from a missing one. Also 400, and 404 (endpoint not available)
- **Fail** — 500 (crash)

## Sources

- [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) — cookie-value grammar
- [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) — Cookie header
