---
title: "CL No Space — Request Smuggling"
description: "Content-Length:15 — a valid length without a space behind the colon. Tested against RFC 9112 §5.1."
weight: 66
---

| | |
|---|---|
| **Test ID** | `SMUG-CL-NO-SPACE` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1), [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) |
| **Requirement** | MUST read the length as it is |
| **Expected** | `2xx` with all 15 octets, or a static `2xx` = Pass; anything else = Fail |

## What it sends

A valid POST with a body of 15 octets. No space stands behind the colon.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length:15\r\n
\r\n
helloworld12345
```

## What the RFC says

> "A field line value might be preceded and/or followed by optional whitespace (OWS); a single SP preceding the field line value is preferred for consistent readability by humans." -- RFC 9112 Section 5.1

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

## Why it matters

A parser that skips the octet behind the colon without looking at it takes `1` for the space and reads a length of 5. The application then gets `hello`, and the server takes `world12345` for the next request. A proxy in front has forwarded 15 octets as one body, so an attacker can put a request into them that the proxy never sees.

## Deep Analysis

### Chain of Reasoning

1. The whitespace is optional, so the field line is valid.
2. The value is `15`, and the body has 15 octets. Nothing here can be read in two ways.
3. With one digit the fault would look like a missing length. Two digits show whether the first one gets lost.

### Scoring Justification

**Scored (MUST).** The request is plain and valid, so a refusal fails as well.

- **Pass:** one `2xx` with all 15 octets, or a static `2xx`.
- **Fail:** a shorter body, a second response, a refusal, a close, or no answer.

## Sources

- [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1)
- [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
