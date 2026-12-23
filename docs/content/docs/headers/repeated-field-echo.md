---
title: "Repeated Field Echo — HTTP/1.1 Compliance"
description: "Two Accept lines with one value each. The echo shows what the application got. Tested against RFC 9110 §5.2."
weight: 23
---

| | |
|---|---|
| **Test ID** | `COMP-REPEATED-FIELD-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §5.2](https://www.rfc-editor.org/rfc/rfc9110#section-5.2), [RFC 9110 §12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1) |
| **Requirement** | MUST keep all values of the field |
| **Expected** | `2xx` with both values in order, as a list = Pass; `Accept` not shown or no echo = Warn; a value lost or a refusal = Fail |

## What it sends

A GET to the echo endpoint with `Accept` on two lines.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
Accept: text/html\r\n
Accept: text/plain\r\n
\r\n
```

The answer lists the header fields as the application sees them. One line with `text/html, text/plain` is as good as two lines.

## What the RFC says

> "When a field name is repeated within a section, its combined field value consists of the list of corresponding field line values within that section, concatenated in order, with each field line value separated by a comma." -- RFC 9110 Section 5.2

> "Accept = #( media-range [ weight ] )" -- RFC 9110 Section 12.5.1

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

## Why it matters

A client or a proxy may write a list on one line or on several, and both have to mean the same. A server that keeps only the last line gives the application half of the list. That matters most for fields such as `X-Forwarded-For` and `Cache-Control`, where a proxy adds a line of its own.

## Deep Analysis

### Chain of Reasoning

1. `Accept` is defined as a list, so a sender may repeat the field line.
2. The value of the field is the list of all lines in their order: `text/html, text/plain`.
3. An application that sees one of the two values did not get the value of the field.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx`, and both values are shown, `text/html` first, on two lines or with a comma between them.
- **Warn:** the answer does not show `Accept`.
- **Fail:** one value is missing, the order is reversed, there is no comma between the values, the request is refused, or there is no answer.

## Sources

- [RFC 9110 §5.2](https://www.rfc-editor.org/rfc/rfc9110#section-5.2)
- [RFC 9110 §12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1)
- [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
