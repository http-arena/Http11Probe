---
title: "Expect Case — HTTP/1.1 Compliance"
description: "A POST with Expect: 100-Continue, written with a capital C, and no body yet. Tested against RFC 9110 §10.1.1."
weight: 25
---

| | |
|---|---|
| **Test ID** | `COMP-EXPECT-CASE` |
| **Category** | Compliance |
| **Type** | Sequence (2 steps) |
| **RFC** | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) |
| **Requirement** | MUST NOT wait for the content |
| **Expected** | `100` or a final status before the body is sent = Pass; no answer, `408`, or `417` for this spelling only = Fail |

## What it does

The header section of a POST whose client waits for permission to send the body. The body is never sent.

### Step 1: control, the usual spelling

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
Expect: 100-continue\r\n
\r\n
```

[`COMP-EXPECT-100-NO-WAIT`](/docs/headers/expect-100-no-wait.html) sends the same and scores the answer.

### Step 2: a capital C, on a new connection

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
Expect: 100-Continue\r\n
\r\n
```

## What the RFC says

> "The Expect field value is case-insensitive." -- RFC 9110 Section 10.1.1

> "The origin server MUST NOT wait for the content before sending the 100 (Continue) response." -- RFC 9110 Section 10.1.1

> "A server that receives an Expect field value containing a member other than 100-continue MAY respond with a 417 (Expectation Failed) status code to indicate that the unexpected expectation cannot be met." -- RFC 9110 Section 10.1.1

## Why it matters

Java's own `HttpClient` writes `100-Continue`. If the server compares the text letter by letter, it does not know the expectation and waits for the body, while the client waits for the `100`. The request then stands still until one side gives up, usually for a second or more, on every upload.

## Deep Analysis

### Chain of Reasoning

1. The value is case-insensitive, so `100-Continue` is the 100-continue expectation.
2. The server MUST NOT wait for the content before it answers.
3. The probe never sends the content. A server that waits for it does not answer at all, or answers `408` when its patience ends.
4. A `417` is for an expectation that the server does not know. If it answers the usual spelling with `100`, it knows this one and has only compared the letters.

### Scoring Justification

**Scored (MUST NOT).**

- **Pass:** `100`, or a final status before the body. A `417` in both steps passes as well: such a server supports no expectation at all, and it answers without waiting.
- **Fail:** no answer while the body is missing, a `408`, or a `417` although step 1 got a `100`.

A server that waits in step 1 too fails here and in `COMP-EXPECT-100-NO-WAIT`. One that waits only in step 2 compares the value letter by letter.

## Sources

- [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1)
