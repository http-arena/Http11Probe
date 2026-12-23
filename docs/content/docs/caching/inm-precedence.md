---
title: "If-None-Match Precedence — Caching"
description: "This is a sequence test — it sends a conditional GET with both If-None-Match (matching ETag) and If-Modified-Since (epoch timestamp, guaranteed stale) to verify that the server correctly gives…"
weight: 13
---

| | |
|---|---|
| **Test ID** | `CAP-INM-PRECEDENCE` |
| **Category** | Capabilities |
| **Type** | Sequence (3 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) |
| **RFC Level** | MUST |
| **Expected** | `304` for `If-None-Match`, and `304` again with a stale `If-Modified-Since` next to it |

## What it does

This is a **sequence test** — it first checks that the server answers a matching `If-None-Match` with `304`, and then repeats the request with an `If-Modified-Since` far in the past next to it, which the server must ignore.

### Step 1: Initial GET (capture ETag)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Captures the `ETag` header from the response.

### Step 2: Control (If-None-Match alone)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: {ETag from step 1}\r\n
\r\n
```

A `304` shows that the server evaluates `If-None-Match`. Only then does step 3 say anything about how it does that. If step 1 had no `ETag`, this step sends `If-None-Match: *`, which matches any current representation.

### Step 3: If-None-Match + stale If-Modified-Since

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: {ETag from step 1}\r\n
If-Modified-Since: Thu, 01 Jan 1970 00:00:00 GMT\r\n
\r\n
```

The same request as in step 2, plus `If-Modified-Since` set to the epoch. On its own, that date would produce a `200`, because the resource was modified after 1970. A server that ignores it answers `304` again.

## What the RFC says

> "A recipient MUST ignore If-Modified-Since if the request contains an If-None-Match header field; the condition in If-None-Match is considered to be a more accurate replacement for the condition in If-Modified-Since." — RFC 9110 §13.1.3

## Why it matters

This is a **MUST**-level requirement in RFC 9110 §13.1.3 for servers that support both mechanisms. If a server evaluates `If-Modified-Since` instead of (or in addition to) `If-None-Match`, clients may get unexpected `200` responses and re-download unchanged resources.

## Verdicts

- **Pass** — Steps 2 and 3 both return `304`
- **Warn** — Step 2 returns `2xx`: the server does not evaluate `If-None-Match`, so there is no precedence to check. Also when the connection closes before the last step
- **Fail** — Step 2 returns `304` and step 3 does not: `If-Modified-Since` was not ignored. Also any other status in step 2

## Sources

- [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2)
- [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3)
