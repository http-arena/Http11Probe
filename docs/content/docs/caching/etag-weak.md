---
title: "ETag Weak — Caching"
description: "This is a sequence test — it captures the server's ETag and resends it with a W/ weak prefix in If-None-Match to test whether the server uses the weak comparison function for GET requests."
weight: 18
---

| | |
|---|---|
| **Test ID** | `CAP-ETAG-WEAK` |
| **Category** | Capabilities |
| **Type** | Sequence (3 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) |
| **RFC Level** | MUST |
| **Expected** | `304` for the `ETag`, and `304` again for its weak form |

## What it does

This is a **sequence test** — it captures the server's ETag and resends it with a `W/` weak prefix in `If-None-Match` to test whether the server uses the weak comparison function for GET requests.

### Step 1: Initial GET (capture ETag)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Captures the `ETag` header from the response. If the ETag is strong (e.g., `"abc123"`), step 3 will prepend `W/` to make it weak (`W/"abc123"`). If already weak, it is sent as-is.

### Step 2: Control (If-None-Match alone)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: {ETag from step 1}\r\n
\r\n
```

A `304` shows that the server evaluates `If-None-Match`. Only then does step 3 say anything about how it does that.

### Step 3: Conditional GET (If-None-Match: W/etag)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: {ETag from step 1, weak}\r\n
\r\n
```

The weak ETag should still match via the weak comparison function, which only compares the opaque-tag portion.

## What the RFC says

> "A recipient MUST use the weak comparison function when comparing entity tags for If-None-Match (Section 8.8.3.2), since weak entity tags can be used for cache validation even if there have been changes to the representation data." — RFC 9110 §13.1.2

> "An origin server that evaluates an If-None-Match condition MUST NOT perform the requested method if the condition evaluates to false; instead, the origin server MUST respond with either a) the 304 (Not Modified) status code if the request method is GET or HEAD or b) the 412 (Precondition Failed) status code for all other request methods." — RFC 9110 §13.1.2

The weak comparison function is defined as: "two entity-tags are equivalent if their opaque-tags match character-by-character, regardless of either or both being tagged as 'weak'."

## Why it matters

GET conditional requests must use weak comparison. A server that only does byte-for-byte matching of the full ETag string (including `W/` prefix) will fail to match weak ETags, causing unnecessary full responses for cacheable content.

## Verdicts

- **Pass** — Steps 2 and 3 both return `304` (weak comparison matched)
- **Warn** — No `ETag` in step 1, or step 2 returns `2xx`: the server does not evaluate `If-None-Match`. Also when the connection closes before the last step
- **Fail** — Step 2 returns `304` and step 3 does not: the server matches its own tag, but not the weak form of it. Also any other status in step 2

## Sources

- [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2)
- [RFC 9110 §8.8.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-8.8.3.2)
