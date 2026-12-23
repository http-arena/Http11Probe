---
title: "Host With Userinfo — HTTP/1.1 Compliance"
description: "A request with Host: user@hostname:port. Tested against RFC 9112 Section 3.2."
weight: 4
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-WITH-USERINFO` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 Section 3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) |
| **Requirement** | MUST respond with 400 |
| **Expected** | `400` |

## What it sends

A request with `Host: user@hostname:port`.

```http
GET / HTTP/1.1\r\n
Host: user@localhost:8080\r\n
\r\n
```

The `Host` header contains a `user@` userinfo prefix.


## What the RFC says

> "A server MUST respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." -- RFC 9112 Section 3.2

The Host header grammar is defined as:

> "Host = uri-host [ ':' port ]" -- RFC 9110 Section 7.2

No userinfo component (`user@`) is permitted in the Host grammar. A value like `user@localhost:8080` does not match `uri-host [ ":" port ]` and is therefore an invalid field value.

## Why it matters

The userinfo component (`user@`) is not part of the Host grammar. A server that accepts it may be tricked into routing requests incorrectly.

## Deep Analysis

### Relevant ABNF Grammar

```
Host     = uri-host [ ":" port ]
uri-host = <host, see [URI], Section 3.2.2>
port     = <port, see [URI], Section 3.2.3>
```

The Host header grammar is `uri-host [ ":" port ]`. Notably absent from this grammar is the `userinfo "@"` component that appears in the broader URI `authority` production:

```
; From RFC 3986:
authority = [ userinfo "@" ] host [ ":" port ]
userinfo  = *( unreserved / pct-encoded / sub-delims / ":" )
```

The Host header uses only `uri-host` and optionally `port`, deliberately excluding the `userinfo` subcomponent.

### RFC Evidence

**RFC 9110 Section 7.2** defines the Host grammar without userinfo:

> "Host = uri-host [ ':' port ]" -- RFC 9110 Section 7.2

**RFC 9112 Section 3.2** mandates rejection of invalid Host values:

> "A server MUST respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." -- RFC 9112 Section 3.2

**RFC 9110 Section 4.2.4** prohibits userinfo in field values:

> "A sender MUST NOT generate the userinfo subcomponent (and its "@" delimiter) when an "http" or "https" URI reference is generated within a message as a target URI or field value." -- RFC 9110 Section 4.2.4

### Chain of Reasoning

1. The test sends `Host: user@localhost:8080`. The `user@` prefix is a userinfo component.
2. The Host header grammar is `uri-host [ ":" port ]`. There is no `userinfo "@"` element in this production.
3. The `@` character is not part of `uri-host` syntax. When a parser encounters `user@localhost:8080`, the value does not match `uri-host [ ":" port ]`.
4. Since the value does not match the Host grammar, it is an "invalid field value" per RFC 9112 Section 3.2, triggering the MUST-400 requirement.
5. A server that strips the userinfo and uses only the host:port portion is performing normalization that the RFC does not authorize. The RFC says "invalid field value" triggers 400, not "normalize and proceed."

### Scoring Justification

**Scored (MUST).** The Host value `user@localhost:8080` is an invalid field value because it does not match the `Host = uri-host [ ":" port ]` grammar. RFC 9112 Section 3.2 mandates 400 for invalid Host values and names no alternative, so closing the connection without an answer is not enough. The same holds for a missing or a duplicate Host.

## Sources

- [RFC 9112 Section 3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
- [RFC 3986 Section 3.2.1](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.1)
