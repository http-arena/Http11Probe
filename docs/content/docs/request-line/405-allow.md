---
title: "405 Allow — HTTP/1.1 Compliance"
description: "A TRACE request to the root path. If the answer is a 405, it must have an Allow header. Tested against RFC 9110 §15.5.6."
weight: 17
---

| | |
|---|---|
| **Test ID** | `COMP-405-ALLOW` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §15.5.6](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.6), [RFC 9110 §10.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.1) |
| **Requirement** | MUST generate Allow |
| **Expected** | `405` with `Allow` = Pass; no `405` to look at = Warn; `405` without `Allow` = Fail |

## What it sends

A TRACE request to the root path. Many servers switch TRACE off, and the usual answer is then a `405`.

```http
TRACE / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "The origin server MUST generate an Allow header field in a 405 response containing a list of the target resource's currently supported methods." -- RFC 9110 Section 15.5.6

> "An origin server MUST generate an Allow header field in a 405 (Method Not Allowed) response and MAY do so in any other response." -- RFC 9110 Section 10.2.1

## Why it matters

`405` says "not with this method". `Allow` says which methods work. Without it a client can only guess, and a person who reads the answer learns nothing.

## Deep Analysis

### Chain of Reasoning

1. A `405` without `Allow` breaks the rule, whatever the method was.
2. A server does not have to answer TRACE with a `405`. If it sends another status, there is nothing to look at.
3. An empty `Allow` is valid: RFC 9110 §10.2.1 permits it for a resource that allows no method at the moment.

### Scoring Justification

**Scored (MUST).** Of the methods we tried on `/`, `TRACE` gets a `405` from the most servers.

- **Pass:** `405` with an `Allow` field.
- **Warn:** another status, or a close without an answer. `COMP-METHOD-TRACE` looks at these.
- **Fail:** `405` without `Allow`, or no answer.

## Sources

- [RFC 9110 §15.5.6](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.6)
- [RFC 9110 §10.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.1)
