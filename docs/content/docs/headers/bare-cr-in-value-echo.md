---
title: "Bare CR in Value Echo — HTTP/1.1 Compliance"
description: "A bare CR inside a header value, sent to /echo, to see whether an accepting server replaces it with SP as RFC 9112 §2.2 requires."
weight: 13
---

| | |
|---|---|
| **Test ID** | `COMP-BARE-CR-IN-VALUE-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2), [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) |
| **Requirement** | MUST treat as invalid, or replace the CR with SP |
| **Expected** | `400` or close = Pass, replaced with SP = Warn, CR passed through = Fail |

## What it sends

A `GET` to `/echo` with a CR (`0x0D`) that is not followed by LF, inside a header value.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
X-Cr: a\rb\r\n
\r\n
```

## What the RFC says

> "A sender MUST NOT generate a bare CR (a CR character not immediately followed by LF) within any protocol elements other than the content. A recipient of such a bare CR MUST consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." -- RFC 9112 Section 2.2

> "Field values containing CR, LF, or NUL characters are invalid and dangerous, due to the varying ways that implementations might parse and interpret those characters; a recipient of CR, LF, or NUL within a field value MUST either reject the message or replace each of those characters with SP before further processing or forwarding of that message." -- RFC 9110 Section 5.5

## Why it matters

Some parsers treat a bare CR as a line break and others treat it as data. A value that one component reads as `a` followed by a new line `b`, and another reads as `a\rb`, is how header injection and response splitting start. [`SMUG-BARE-CR-HEADER-VALUE`](/docs/smuggling/bare-cr-header-value.html) sends a bare CR and can only see the status code. This test shows what an accepting server handed to the application.

## Deep Analysis

### Chain of Reasoning

1. `a\rb` contains a CR that is not followed by LF.
2. RFC 9112 §2.2 requires the recipient to treat the element as invalid, or replace the CR with SP before processing it.
3. A server that replaces it hands the application `a b`, and the echo shows exactly that.
4. An echo of `a\rb` (passed through), `ab` (stripped), or `a` (CR treated as a line break) means the server did neither.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400` or connection close.
- **Warn:** `2xx` with `X-Cr: a b` in the echo, the permitted replacement. Also Warn for a static body, or when the echo shows the value nowhere.
- **Fail:** `2xx` where the echo shows the CR (under any name), its removal, or a split value; any other status; or a timeout.

## Sources

- [RFC 9112 Section 2.2 -- Message Parsing](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
- [RFC 9110 Section 5.5 -- Field Values](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [SMUG-BARE-CR-HEADER-VALUE](/docs/smuggling/bare-cr-header-value.html) -- the status-only variant of this test
