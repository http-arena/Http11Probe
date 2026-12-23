---
title: "Echo — Cookie Handling"
description: "Basic Cookie header echoed back by /echo endpoint. Part of Http11Probe's cookie parsing resilience suite (RFC 6265)."
weight: 1
---

| | |
|---|---|
| **Test ID** | `COOK-ECHO` |
| **Category** | Cookies |
| **Scored** | No |
| **RFC Level** | N/A |
| **Expected** | `2xx` with `foo=bar` in the body; `2xx` without it = Warn |

## What it sends

Basic Cookie header echoed back by /echo endpoint.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
Cookie: foo=bar\r\n
\r\n
```

## Why it matters

Baseline test: shows whether the echo endpoint reflects the `Cookie` field. The other tests that send a cookie to `/echo` can only judge what they see there. The `COOK-PARSED-*` tests ask `/cookie` for the parsed cookies instead.

## Verdicts

- **Pass** — 2xx and the body contains `foo=bar`
- **Warn** — 2xx without the cookie. Some frameworks keep cookies apart from the other fields, so the echo does not show them; that is not a fault of the server. Also a close without an answer
- **Fail** — Any other status, or no response

## Sources

- [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) — Cookie header
