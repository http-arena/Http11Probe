---
title: "304 Content-Length — HTTP/1.1 Compliance"
description: "A GET request, then a conditional one. A Content-Length in the 304 must be that of the 200. Tested against RFC 9110 §8.6."
weight: 9
---

| | |
|---|---|
| **Test ID** | `COMP-304-CONTENT-LENGTH` |
| **Category** | Compliance |
| **Type** | Sequence (2 steps) |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6), [RFC 9110 §15.4.5](https://www.rfc-editor.org/rfc/rfc9110#section-15.4.5) |
| **Requirement** | MUST NOT send another value |
| **Expected** | `304` without `Content-Length`, or with that of the `200` = Pass; no `304` = Warn; another value = Fail |

## What it does

### Step 1: a normal GET

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

### Step 2: the same with a condition

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: *\r\n
\r\n
```

If the first answer has an `ETag`, the probe sends that value in place of `*`.

## What the RFC says

> "A server MAY send a Content-Length header field in a 304 (Not Modified) response to a conditional GET request (Section 15.4.5); a server MUST NOT send Content-Length in such a response unless its field value equals the decimal number of octets that would have been sent in the content of a 200 (OK) response to the same request." -- RFC 9110 Section 8.6

## Why it matters

A `304` has no content, so code that writes `Content-Length: 0` for an empty answer looks right. For a `304` the field describes the `200` that was not sent. A cache updates its stored answer with the fields of the `304`. RFC 9111 §3.2 tells it to leave out `Content-Length`, but the older RFC 7234 did not. A cache built after that one then has a length of 0 for content that is not empty.

## Deep Analysis

### Chain of Reasoning

1. The first answer shows how many octets a `200` has.
2. The field is optional in the `304`. If it is there, it must have this number.
3. `Content-Length: 0` is only right if the content of the `200` is empty.

### Scoring Justification

**Scored (MUST NOT).** Conditional requests are optional, so a server without them gets a Warn.

- **Pass:** `304` without `Content-Length`, or with the length of the `200`.
- **Warn:** the second answer is no `304`, the connection closes before it, or the length of the first answer is unknown.
- **Fail:** `304` with another or an invalid length, the first answer is no `2xx`, or no answer on an open connection.

## Sources

- [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9110 §15.4.5](https://www.rfc-editor.org/rfc/rfc9110#section-15.4.5)
