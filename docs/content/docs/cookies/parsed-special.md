---
title: "Parsed Special — Cookie Handling"
description: "Cookies with spaces and = in values — tests framework parser edge cases. Part of Http11Probe's cookie parsing resilience suite (RFC 6265)."
weight: 12
---

| | |
|---|---|
| **Test ID** | `COOK-PARSED-SPECIAL` |
| **Category** | Cookies |
| **Scored** | No |
| **RFC Level** | N/A |
| **Expected** | `2xx` that shows `b=x=y`; `2xx` without it, or `400` = Warn |

## What it sends

Cookies with spaces and = in values — tests framework parser edge cases.

```http
GET /cookie HTTP/1.1\r\n
Host: localhost:8080\r\n
Cookie: a=hello world; b=x=y\r\n
\r\n
```

## What the RFC says

> `cookie-value = *cookie-octet / ( DQUOTE *cookie-octet DQUOTE )` — RFC 6265 §4.1.1

> `cookie-octet = %x21 / %x23-2B / %x2D-3A / %x3C-5B / %x5D-7E` — RFC 6265 §4.1.1

`=` is `%x3D`, so `b=x=y` is a valid cookie with the value `x=y`. A space (`%x20`) is not a cookie-octet, so parsers may read `a=hello world` in different ways. The verdict only looks at `b`.

## Why it matters

Spaces in values and `=` signs within values are common in real-world cookies (e.g., Base64-encoded tokens) and can confuse parsers that split on `=` or whitespace too aggressively.

## Verdicts

- **Pass** — 2xx, and the parsed cookies contain `b=x=y`
- **Warn** — 2xx without it: the value of a valid cookie was cut or changed. Also 400, and 404 (endpoint not available)
- **Fail** — 500 (crash)

## Sources

- [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) — cookie-value grammar
- [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) — Cookie header
