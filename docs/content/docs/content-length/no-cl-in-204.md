---
title: "No CL In 204 — HTTP/1.1 Compliance"
description: "An OPTIONS request to the root path. If the answer is a 204, it must not have a Content-Length. Tested against RFC 9110 §8.6."
weight: 3
---

| | |
|---|---|
| **Test ID** | `COMP-NO-CL-IN-204` |
| **Category** | Compliance |
| **Scored** | No |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) |
| **RFC Level** | MUST NOT |
| **Expected** | `204` without `Content-Length` = Pass; no `204` to look at = Warn; `204` with `Content-Length` = Fail |

## What it sends

An OPTIONS request to the root path. Some servers answer it with `204 No Content`.

```http
OPTIONS / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "A server MUST NOT send a Content-Length header field in any response with a status code of 1xx (Informational) or 204 (No Content)." -- RFC 9110 Section 8.6

## Why it matters

A `204` never has content. A length in it is wrong or useless: `0` says nothing new, and with any other value a client that believes the field waits for octets that never come, or takes the next answer for them.

## Deep Analysis

### Chain of Reasoning

1. The rule covers every `204`, also one with `Content-Length: 0`.
2. A server may answer OPTIONS with another status, a `200` for example. Then there is nothing to look at.

### Scoring Justification

**Unscored.** Few servers answer OPTIONS with a `204`. For all others there is nothing to look at, and a Warn that says so should not count as a point.

- **Pass:** `204` without `Content-Length`.
- **Warn:** another status, or a close without an answer. `COMP-OPTIONS-ALLOW` looks at these.
- **Fail:** `204` with `Content-Length`, or no answer.

## Sources

- [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
