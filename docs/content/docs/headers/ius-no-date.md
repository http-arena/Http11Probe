---
title: "IUS No Date — HTTP/1.1 Compliance"
description: "A GET request with If-Unmodified-Since for a resource that has no modification date. Tested against RFC 9110 §13.1.4."
weight: 28
---

| | |
|---|---|
| **Test ID** | `COMP-IUS-NO-DATE` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §13.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.4) |
| **Requirement** | MUST ignore the field |
| **Expected** | `2xx` |

## What it sends

A GET request with a condition and a date far in the future.

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-Unmodified-Since: Thu, 31 Dec 2099 23:59:59 GMT\r\n
\r\n
```

## What the RFC says

> "A recipient MUST ignore the If-Unmodified-Since header field if the resource does not have a modification date available." -- RFC 9110 Section 13.1.4

## Why it matters

Generated content usually has no modification date. A server that takes the missing date for "modified" answers `412`, and the client cannot get or change the resource although nothing is wrong.

## Deep Analysis

### Chain of Reasoning

1. Without a modification date the field has to be ignored, so the answer is that of a normal GET.
2. With a modification date the condition is true, because no resource was modified after 2099. The answer is the same.
3. Only `2xx` is right in both cases, so the test does not need to know whether the server has a date.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx`.
- **Fail:** `412` or any other status, a close, or no answer.

## Sources

- [RFC 9110 §13.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.4)
