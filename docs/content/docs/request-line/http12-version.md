---
title: "HTTP/1.2 Version — HTTP/1.1 Compliance"
description: "A request using HTTP version 1.2, which does not exist but has a higher minor version than 1.1. Tested against RFC 9112 §2.3."
weight: 19
---

| | |
|---|---|
| **Test ID** | `COMP-HTTP12-VERSION` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) |
| **Requirement** | SHOULD process as HTTP/1.1; MUST NOT reply as HTTP/1.2 |
| **Expected** | `2xx` answered as HTTP/1.1 = Pass; `400`, `426`, `505` or close = Warn; a reply that claims `HTTP/1.2` = Fail |

## What it sends

A request using HTTP version 1.2, which does not exist but has a higher minor version than 1.1.

```http
GET / HTTP/1.2\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "A recipient that receives a message with a major version number that it implements and a minor version number higher than what it implements SHOULD process the message as if it were in the highest minor version within that major version to which the recipient is conformant." — RFC 9110 Section 6.2

> "The 505 (HTTP Version Not Supported) status code indicates that the server does not support, or refuses to support, the major version of HTTP that was used in the request message." — RFC 9110 Section 15.6.6

A server implementing HTTP/1.1 that receives `HTTP/1.2` should treat it as HTTP/1.1 and process normally. The server may also respond with `505 HTTP Version Not Supported` if it chooses not to handle unrecognized minor versions.

> "A server SHOULD send a response version equal to the highest version to which the server is conformant that has a major version less than or equal to the one received in the request. A server MUST NOT send a version to which it is not conformant." — RFC 9110 Section 6.2

**Pass:** `2xx` with an `HTTP/1.1` status line. The server processed the request as HTTP/1.1, as recommended, and answered in a version it implements.
**Warn:** `400`, `426`, `505`, or closing the connection. The server refused a request it should have processed.
**Fail:** a status line that claims `HTTP/1.2`. HTTP/1.2 does not exist, so echoing the request's version breaks the MUST NOT above.

## Scoring

This test is scored at the SHOULD level. Processing the request as HTTP/1.1 is the recommended behavior, and a refusal is a deviation from it rather than a violation. The one MUST-level rule in play is the response version: a server must not claim a version it does not implement.

## Why it matters

Forward compatibility is a core design principle of HTTP versioning. Minor version increments within the same major version should not break communication. A server that rejects `HTTP/1.2` with a `400` instead of processing it as `HTTP/1.1` or returning `505` has an overly strict version parser that may break when clients or proxies use future HTTP/1.x versions.

## Deep Analysis

### Relevant ABNF Grammar

```
HTTP-version = HTTP-name "/" DIGIT "." DIGIT
HTTP-name    = %s"HTTP"
```

The `HTTP-version` production accepts any single digit for both major and minor version numbers. `HTTP/1.2` is syntactically valid -- it matches `HTTP-name "/" DIGIT "." DIGIT` where major=1 and minor=2. The question is not syntax but semantics: how should a server handle a recognized major version with an unrecognized minor version?

### RFC Evidence

**RFC 9110 Section 6.2** provides the forward-compatibility guidance:

> "A recipient that receives a message with a major version number that it implements and a minor version number higher than what it implements SHOULD process the message as if it were in the highest minor version within that major version to which the recipient is conformant." -- RFC 9110 Section 6.2

**RFC 9110 Section 6.2** also permits version refusal:

> "A server can send a 505 (HTTP Version Not Supported) response if it wishes, for any reason, to refuse service of the client's major protocol version." -- RFC 9110 Section 6.2

**RFC 9110 Section 15.6.6** defines the 505 status code:

> "The 505 (HTTP Version Not Supported) status code indicates that the server does not support, or refuses to support, the major version of HTTP that was used in the request message." -- RFC 9110 Section 15.6.6

### Chain of Reasoning

1. `HTTP/1.2` is syntactically valid per the `HTTP-version` ABNF. The major version (1) matches what the server implements; only the minor version (2) is unrecognized.
2. The RFC uses SHOULD for the forward-compatibility behavior: the server SHOULD treat `HTTP/1.2` as `HTTP/1.1` and process the message normally. This is the ideal behavior for forward compatibility.
3. The server can alternatively respond with `505`. RFC 9110 Section 6.2 allows it "for any reason", although 505 refuses the client's *major* version, and this request's major version is one the server implements.
4. A server that returns `400` is being overly strict -- the version string is syntactically valid and the major version matches. This indicates a brittle version parser.
5. The response must not claim `HTTP/1.2`: "A server MUST NOT send a version to which it is not conformant."

### Scoring Justification

**Scored (SHOULD).** Processing as HTTP/1.1 is the RFC's recommendation, so a `2xx` answered as HTTP/1.1 is Pass. `400`, `426`, `505` and a bare close refuse a request the server could have processed: Warn. A reply whose status line says `HTTP/1.2` breaks the MUST NOT on response versions: Fail.

### The response version

RFC 9110 §6.2 also constrains the answer: "A server SHOULD send a response version equal to the highest version to which the server is conformant that has a major version less than or equal to the one received in the request. A server MUST NOT send a version to which it is not conformant." HTTP/1.2 does not exist, so a reply whose status line says `HTTP/1.2` breaks that MUST NOT and scores **Fail**. A `400` is an overly strict refusal, not a violation, and scores Warn like `505`.

### Edge Cases

- **HTTP/1.0:** A server implementing HTTP/1.1 that receives `HTTP/1.0` should process it under HTTP/1.0 semantics. This is a downgrade, not an upgrade, and is well-defined behavior.
- **HTTP/2.0 in HTTP/1.1 syntax:** `GET / HTTP/2.0\r\n` -- major version 2 is a different protocol. The server should respond with `505` since it does not implement HTTP/2 over this wire format (HTTP/2 uses a different framing mechanism).
- **HTTP/1.9:** Same situation as HTTP/1.2. The server should treat it as HTTP/1.1. The single-digit minor version means the highest possible is HTTP/1.9.
- **Intermediary version forwarding:** RFC 9112 Section 2.3 states intermediaries "MUST send their own HTTP-version in forwarded messages." A proxy should not forward `HTTP/1.2` -- it should downgrade to `HTTP/1.1`.

## Sources

- [RFC 9112 §2.3 -- HTTP Version](https://www.rfc-editor.org/rfc/rfc9112#section-2.3)
- [RFC 9110 Section 6.2 -- Control Data](https://www.rfc-editor.org/rfc/rfc9110#section-6.2)
- [RFC 9110 Section 15.6.6 -- 505 HTTP Version Not Supported](https://www.rfc-editor.org/rfc/rfc9110#section-15.6.6)
