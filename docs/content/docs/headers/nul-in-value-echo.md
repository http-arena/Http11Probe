---
title: "NUL in Value Echo — HTTP/1.1 Compliance"
description: "A NUL octet inside a header value, sent to /echo, to see whether an accepting server replaces it with SP as RFC 9110 §5.5 requires."
weight: 12
---

| | |
|---|---|
| **Test ID** | `COMP-NUL-IN-VALUE-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) |
| **Requirement** | MUST reject, or replace the NUL with SP |
| **Expected** | `400` or close = Pass, replaced with SP = Warn, NUL passed through = Fail |

## What it sends

A `GET` to `/echo` with a `0x00` octet between `a` and `b` in a header value.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
X-Nul: a\0b\r\n
\r\n
```

## What the RFC says

> "Field values containing CR, LF, or NUL characters are invalid and dangerous, due to the varying ways that implementations might parse and interpret those characters; a recipient of CR, LF, or NUL within a field value MUST either reject the message or replace each of those characters with SP before further processing or forwarding of that message." -- RFC 9110 Section 5.5

## Why it matters

Many languages and libraries treat NUL as a string terminator. If the NUL reaches the application, one component can read the value as `a` while another reads `a\0b`, and code that strips the NUL instead sees `ab`, which can join two tokens into one. [`MAL-NUL-IN-HEADER-VALUE`](/docs/malformed-input/nul-in-header-value.html) sends a NUL to `/` and can only see the status code. This test shows what an accepting server handed to the application.

## Deep Analysis

### Chain of Reasoning

1. `a\0b` contains a NUL inside a field value, which RFC 9110 §5.5 calls invalid.
2. The recipient MUST reject the message, or replace the NUL with SP before any further processing.
3. A server that replaces it hands the application `a b`, and the echo shows exactly that.
4. An echo of `a\0b` (passed through) or `ab` (stripped) means the server did neither.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400` or connection close.
- **Warn:** `2xx` with `X-Nul: a b` in the echo, the permitted replacement. Also Warn when the server returns a static body, so the value cannot be seen, or when the echo shows the value nowhere. In both cases the NUL did not visibly reach the application.
- **Fail:** `2xx` where the echo shows the NUL (under any name), or shows it removed instead of replaced; any other status; or a timeout.

## Sources

- [RFC 9110 Section 5.5 -- Field Values](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [MAL-NUL-IN-HEADER-VALUE](/docs/malformed-input/nul-in-header-value.html) -- the status-only variant of this test
