---
title: "If-Range Mismatch — Caching"
description: "A range request, then the same with an If-Range that does not match. The second must get the whole content. Tested against RFC 9110 §13.1.5."
weight: 20
---

| | |
|---|---|
| **Test ID** | `CAP-IF-RANGE-MISMATCH` |
| **Category** | Capabilities |
| **Type** | Sequence (2 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.5](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.5) |
| **RFC Level** | MUST |
| **Expected** | `206`, then `200` = Pass; no range support = Warn; `206` twice = Fail |

## What it does

### Step 1: control, a range request

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Range: bytes=0-0\r\n
\r\n
```

A `206` shows that the server supports ranges here.

### Step 2: the same with an entity tag that does not exist

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Range: bytes=0-0\r\n
If-Range: "no-such-tag"\r\n
\r\n
```

## What the RFC says

> "A recipient of an If-Range header field MUST ignore the Range header field if the If-Range condition evaluates to false." -- RFC 9110 Section 13.1.5

## Why it matters

A client uses `If-Range` to continue a download: "send me the rest if the file is still the same, and all of it if not". A server that ignores the condition sends the rest of the new file, and the client joins it to the start of the old one. The result is a broken file without any error message.

## Verdicts

- **Pass:** `206`, then `200`: the server ignored `Range`.
- **Warn:** the first answer is another `2xx`, or a `416`. There is no range to look at: the server does not support ranges here, and it may ignore them. A close before the second request is a Warn too.
- **Fail:** `206` for the second request, any other status, or no answer.

## Sources

- [RFC 9110 §13.1.5](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.5)
