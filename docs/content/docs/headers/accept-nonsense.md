---
title: "Accept Nonsense — HTTP/1.1 Compliance"
description: "A GET request with an Accept header requesting a non-existent media type. Tested against RFC 9110 §12.5.1."
weight: 21
---

| | |
|---|---|
| **Test ID** | `COMP-ACCEPT-NONSENSE` |
| **Category** | Compliance |
| **Scored** | No |
| **RFC** | [RFC 9110 §12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1) |
| **RFC Level** | SHOULD |
| **Expected** | `406` preferred, `2xx` acceptable |

## What it sends

A GET request with an `Accept` header requesting a non-existent media type.

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Accept: application/x-nonsense\r\n
\r\n
```

## What the RFC says

> "For each of the content negotiation fields, a request that does not contain the field implies that the sender has no preference on that dimension of negotiation." — RFC 9110 §12.4.1

> "If a content negotiation header field is present in a request and none of the available representations for the response can be considered acceptable according to it, the origin server can either honor the header field by sending a 406 (Not Acceptable) response or disregard the header field by treating the response as if it is not subject to content negotiation for that request header field." — RFC 9110 §12.4.1

## Why it matters

Content negotiation allows servers to serve different representations of a resource based on client capabilities. A server that returns `406 Not Acceptable` for unrecognized media types actively enforces content negotiation. A server that ignores the `Accept` header and serves a default representation is also compliant — the RFC explicitly allows both behaviors.

## Verdicts

- **Pass** — Server returns `406 Not Acceptable` (enforces content negotiation)
- **Warn** — Server returns `2xx` (ignores Accept, serves default representation)
- **Fail** — Server returns an unexpected error status

## Sources

- [RFC 9110 §12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1)
