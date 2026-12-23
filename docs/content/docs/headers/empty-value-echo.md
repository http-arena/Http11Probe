---
title: "Empty Value Echo — HTTP/1.1 Compliance"
description: "A header field without a value, and another field behind it. The echo shows what the application got. Tested against RFC 9110 §5.5."
weight: 22
---

| | |
|---|---|
| **Test ID** | `COMP-EMPTY-VALUE-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5), [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) |
| **Requirement** | MUST accept an empty field value |
| **Expected** | `2xx` with both fields = Pass; `X-Empty` not shown or no echo = Warn; `X-After` lost or a refusal = Fail |

## What it sends

A GET to the echo endpoint with an empty field in front of another one.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
X-Empty:\r\n
X-After: kept\r\n
\r\n
```

The answer lists the header fields as the application sees them.

## What the RFC says

> "field-value = *field-content" -- RFC 9110 Section 5.5

> "Each field line consists of a case-insensitive field name followed by a colon (":"), optional leading whitespace, the field line value, and optional trailing whitespace." -- RFC 9112 Section 5

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

## Why it matters

A parser that skips whitespace behind the colon and counts CR and LF as whitespace runs into the next line. It then takes `X-After: kept` for the value of `X-Empty`. If the lost field carries a permission or a client address, the application decides without it, while a proxy in front has seen it.

## Deep Analysis

### Chain of Reasoning

1. `*field-content` includes the empty value, so `X-Empty:` is a valid field line.
2. The CRLF behind the colon ends the line. OWS is SP and HTAB only.
3. The next line is a field of its own, and the application has to get it with its own name and value.

### Scoring Justification

**Scored (MUST).** The request is valid, and its fields have to arrive as they are.

- **Pass:** `2xx`, `X-Empty` is empty and `X-After` is `kept`.
- **Warn:** `X-After` is right, but `X-Empty` is not shown, or the answer does not show the fields at all.
- **Fail:** `X-After` is missing or changed, `X-Empty` has a value, the request is refused, or there is no answer.

## Sources

- [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5)
- [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
