---
title: "Split Header Section — HTTP/1.1 Compliance"
description: "A valid GET request that arrives in two TCP segments, split between CR and LF. Tested against RFC 9110 §2.4 and RFC 9112 §9."
weight: 5
---

| | |
|---|---|
| **Test ID** | `COMP-SPLIT-HEADER-SECTION` |
| **Category** | Compliance |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4), [RFC 9112 §9](https://www.rfc-editor.org/rfc/rfc9112#section-9), [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) |
| **Requirement** | MUST accept a valid request |
| **Expected** | `2xx` |

## What it does

### Step 1: one GET request in two writes

First write:

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r
```

100 ms later:

```http
\n
\r\n
```

Together this is the plainest valid request.

## What the RFC says

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

> "A recipient MUST parse an HTTP message as a sequence of octets in an encoding that is a superset of US-ASCII [USASCII]." -- RFC 9112 Section 2.2

> "The mapping of HTTP request and response structures onto the data units of an underlying transport protocol is outside the scope of this specification." -- RFC 9112 Section 9

## Why it matters

TCP carries a stream. Where one segment ends depends on the network, on proxies and on the size of the header section. A parser that expects every read to end with a complete line works in all tests on one machine, and fails now and then in production, on valid requests.

## Deep Analysis

### Chain of Reasoning

1. The octets of the request are the same as in `COMP-BASELINE`, in the same order.
2. The message is the sequence of octets. How many reads they need has no meaning in HTTP.
3. A CR at the end of the first read is not a bare CR: the next octet decides, and it is LF.

### Scoring Justification

**Scored (MUST).** The request is valid.

- **Pass:** exactly one answer, a `2xx`.
- **Fail:** any other status, two answers, a close, or no answer.

## Sources

- [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
- [RFC 9112 §9](https://www.rfc-editor.org/rfc/rfc9112#section-9)
- [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
