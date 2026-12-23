---
title: "Multi Header — Cookie Handling"
description: "Two separate Cookie headers — RFC 6265 §5.4 forbids clients to send them. Part of Http11Probe's cookie parsing resilience suite (RFC 6265)."
weight: 8
---

| | |
|---|---|
| **Test ID** | `COOK-MULTI-HEADER` |
| **Category** | Cookies |
| **Scored** | No |
| **RFC Level** | N/A |
| **Expected** | `2xx with both cookies` |

## What it sends

Two separate Cookie headers, which RFC 6265 §5.4 forbids clients to send.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
Cookie: a=1\r\n
Cookie: b=2\r\n
\r\n
```

## What the RFC says

> "When the user agent generates an HTTP request, the user agent MUST NOT attach more than one Cookie header field." — RFC 6265 §5.4

That is a rule for clients. RFC 6265 does not say what a server does with two fields.

## Why it matters

Clients and proxies that break this rule exist. A server that reads only one of the two fields loses cookies without telling anyone, for example the one that holds the session.

## Verdicts

- **Pass** — 2xx with both a=1 and b=2 in body
- **Warn** — Only one cookie echoed, or 400
- **Fail** — 500 (crash)

## Sources

- [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) — Cookie header
