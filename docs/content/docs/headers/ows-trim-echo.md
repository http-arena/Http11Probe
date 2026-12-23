---
title: "OWS Trim Echo — HTTP/1.1 Compliance"
description: "A field value with spaces and tabs on both sides. The echo shows what the application got. Tested against RFC 9110 §5.5."
weight: 24
---

| | |
|---|---|
| **Test ID** | `COMP-OWS-TRIM-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5), [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1) |
| **Requirement** | MUST exclude the whitespace |
| **Expected** | `2xx` with the bare value = Pass; `X-Ows` not shown or no echo = Warn; whitespace kept or a refusal = Fail |

## What it sends

A GET to the echo endpoint. The value `v1` has two spaces, a tab and a space in front of it, and a space, a tab and a space behind it.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
X-Ows:  \t v1 \t \r\n
X-After: kept\r\n
\r\n
```

The answer lists the header fields as the application sees them.

## What the RFC says

> "A field value does not include leading or trailing whitespace. When a specific version of HTTP allows such whitespace to appear in a message, a field parsing implementation MUST exclude such whitespace prior to evaluating the field value." -- RFC 9110 Section 5.5

> "OWS occurring before the first non-whitespace octet of the field line value, or after the last non-whitespace octet of the field line value, is excluded by parsers when extracting the field line value from a field line." -- RFC 9112 Section 5.1

> "OWS = *( SP / HTAB )" -- RFC 9110 Section 5.6.3

## Why it matters

The application compares the value with something: a token, a role, a host name. `v1` and `v1<TAB>` are then two values, while the proxy in front saw one. Some parsers remove only spaces and forget the tab, others remove the whitespace on one side only.

## Deep Analysis

### Chain of Reasoning

1. HTTP/1.1 allows whitespace on both sides of the value, so the request is valid.
2. Whitespace is SP and HTAB, any number of them. All of it has to go before the value is used.
3. The one space that the echo writes behind the colon belongs to the echo and is not counted.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx`, and the value is `v1`.
- **Warn:** the answer does not show `X-Ows`.
- **Fail:** a space or a tab is left in the value, the request is refused, or there is no answer.

## Sources

- [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1)
- [RFC 9110 §5.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.3)
