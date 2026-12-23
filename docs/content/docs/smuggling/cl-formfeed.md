---
title: "CL Form Feed — Request Smuggling"
description: "Content-Length: <FF>5 — a form feed before the digits. Tested against RFC 9110 §8.6."
weight: 64
---

| | |
|---|---|
| **Test ID** | `SMUG-CL-FORMFEED` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6), [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) |
| **Requirement** | MUST respond with 400 |
| **Expected** | `400` or close |

## What it sends

A POST with a form feed (`0x0C`) before the length.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: \x0c5\r\n
\r\n
hello
```

## What the RFC says

> "Content-Length = 1*DIGIT" -- RFC 9110 Section 8.6

> "OWS = *( SP / HTAB )" -- RFC 9110 Section 5.6.3

> "If a message is received without Transfer-Encoding and with an invalid Content-Length header field, then the message framing is invalid and the recipient MUST treat it as an unrecoverable error, unless the field value can be successfully parsed as a comma-separated list (Section 5.6.1 of [HTTP]), all values in the list are valid, and all values in the list are the same (in which case, the message is processed with that single value used as the Content-Length field value). If the unrecoverable error is in a request message, the server MUST respond with a 400 (Bad Request) status code and then close the connection." -- RFC 9112 Section 6.3

## Why it matters

The functions that turn text into a number skip whitespace in many languages, and they count the form feed as whitespace. Such a server reads a length of 5. A proxy in front that finds no valid length may treat the request as one without a body, and `hello` becomes the start of the next request.

## Deep Analysis

### Chain of Reasoning

1. A length consists of digits only.
2. The whitespace that may stand in front of a value is SP and HTAB, so the form feed is a part of the value.
3. The value is invalid, and the framing with it. RFC 9112 §6.3 demands a `400` and a close.

### Scoring Justification

**Scored (MUST).** As for the other invalid lengths in this suite.

- **Pass:** `400`, or a close without an answer.
- **Fail:** `2xx` or any other status, or no answer.

## Sources

- [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
- [RFC 9110 §5.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.3)
