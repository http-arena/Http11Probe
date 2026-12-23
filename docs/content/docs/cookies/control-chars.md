---
title: "Control Chars — Cookie Handling"
description: "Control characters (0x01-0x03) in cookie value — dangerous if preserved. Part of Http11Probe's cookie parsing resilience suite (RFC 6265)."
weight: 5
---

| | |
|---|---|
| **Test ID** | `COOK-CONTROL-CHARS` |
| **Category** | Cookies |
| **Scored** | No |
| **RFC Level** | N/A |
| **Expected** | `400`, or `2xx` with the cookie but without control chars; `2xx` that does not show the cookie = Warn |

## What it sends

Control characters (0x01-0x03) in cookie value — dangerous if preserved.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
Cookie: foo=\x01\x02\x03\r\n
\r\n
```

## Why it matters

Control characters in cookie values violate RFC 6265's cookie-octet grammar and can enable response splitting or log injection if passed through to output.

## Verdicts

- **Pass** — 400 rejected, or 2xx with control chars stripped
- **Warn** — 2xx, but the echo does not show the cookie. Some frameworks keep cookies apart from the other fields, so the answer does not tell what happened to the control characters
- **Fail** — 2xx with control chars preserved (dangerous), or 500

## Sources

- [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) — Cookie header
