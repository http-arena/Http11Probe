---
title: "Date On 400 — HTTP/1.1 Compliance"
description: "A request with an invalid Content-Length. The 400 answer must have a Date field. Tested against RFC 9110 §6.6.1."
weight: 27
---

| | |
|---|---|
| **Test ID** | `COMP-DATE-ON-400` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1) |
| **Requirement** | MUST generate Date |
| **Expected** | `400` (or another `4xx`) with `Date` = Pass; no `4xx` to look at = Warn; `4xx` without `Date` = Fail |

## What it sends

A POST that servers have to refuse. `Content-Length: abc` is one of the faulty requests that most servers answer with a `400`.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: abc\r\n
\r\n
```

## What the RFC says

> "An origin server with a clock (as defined in Section 5.6.7) MUST generate a Date header field in all 2xx (Successful), 3xx (Redirection), and 4xx (Client Error) responses, and MAY generate a Date header field in 1xx (Informational) and 5xx (Server Error) responses." -- RFC 9110 Section 6.6.1

## Why it matters

[`COMP-DATE-HEADER`](/docs/headers/date-header.html) looks at a normal answer. The answer to a faulty request often comes from other code: the parser writes a fixed text to the socket, and the part that adds `Date` never runs. `Date` tells caches and logs when an answer was made, and caches may keep some `4xx` answers.

## Deep Analysis

### Chain of Reasoning

1. A `4xx` is named in the sentence, so the rule is the same as for a `2xx`.
2. The rule is for servers that have a clock. The servers tested here run on machines that have one.
3. If the server does not answer with a `4xx`, there is nothing to look at.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `4xx` with a `Date` field.
- **Warn:** another status, or a close without an answer. `RFC9112-6.1-CL-NON-NUMERIC` scores the refusal itself.
- **Fail:** `4xx` without `Date`, or no answer.

## Sources

- [RFC 9110 §6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1)
