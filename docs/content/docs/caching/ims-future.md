---
title: "If-Modified-Since Future — Caching"
description: "This is a sequence test — it sends an If-Modified-Since header with a date far in the future to check whether the server evaluates it like any other date. Tested against RFC 9110 §13.1.3."
weight: 15
---

| | |
|---|---|
| **Test ID** | `CAP-IMS-FUTURE` |
| **Category** | Capabilities |
| **Type** | Sequence (2 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) |
| **RFC Level** | SHOULD |
| **Expected** | `304`; `200` = Warn |

## What it does

This is a **sequence test** — it sends an `If-Modified-Since` header with a date far in the future to check whether the server evaluates it like any other date.

### Step 1: Initial GET (confirm 2xx)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Verifies the resource exists and returns a success response.

### Step 2: Conditional GET (If-Modified-Since: future date)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-Modified-Since: Thu, 01 Jan 2099 00:00:00 GMT\r\n
\r\n
```

Sends a future date. RFC 2616 made a date later than the server's clock invalid, so the server ignored the condition and returned the resource. RFC 9110 dropped that rule (see below).

## What the RFC says

> "A recipient MUST ignore the If-Modified-Since header field if the received field value is not a valid HTTP-date, the field value has more than one member, or if the request method is neither GET nor HEAD." — RFC 9110 §13.1.3

RFC 9110 does not treat a date in the future as invalid. That rule comes from RFC 2616, which RFC 9110 obsoletes:

> "A date which is later than the server's current time is invalid." — RFC 2616 §14.25

Under RFC 9110, a last-modification date earlier than the field value means the condition is false, so `304 Not Modified` is also a compliant answer to a future date.

## Why it matters

A client whose clock runs fast, or one that sends its own time instead of the `Last-Modified` it received, produces dates like this one. A `304` saves it the download. Servers that still follow RFC 2616 send the resource again.

## Verdicts

- **Pass** — Step 2 returns `304`: the representation has not been modified since the given date (RFC 9110 §13.1.3)
- **Warn** — Server returns `200`: it did not evaluate the condition, or has no `Last-Modified` to compare
- **Fail** — Unexpected error (non-2xx/304 response)

## Sources

- [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3)
