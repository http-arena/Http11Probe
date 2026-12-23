---
title: "Expect 100 No Wait — HTTP/1.1 Compliance"
description: "A POST with Expect: 100-continue whose body is withheld. The server must answer without waiting for the body. Tested against RFC 9110 §10.1.1."
weight: 9
---

| | |
|---|---|
| **Test ID** | `COMP-EXPECT-100-NO-WAIT` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) |
| **Requirement** | MUST send 100 or a final status; MUST NOT wait for the content |
| **Expected** | `100 Continue` or a final status, before the body is sent; `408` = Fail |

## What it sends

The header section of a `POST` with `Expect: 100-continue`, and nothing else. The 5-byte body is never sent.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
Expect: 100-continue\r\n
\r\n
```

## What the RFC says

> "Upon receiving an HTTP/1.1 (or later) request that has a method, target URI, and complete header section that contains a 100-continue expectation and an indication that request content will follow, an origin server MUST send either:" -- RFC 9110 Section 10.1.1

> "an immediate response with a final status code, if that status can be determined by examining just the method, target URI, and header fields, or" -- RFC 9110 Section 10.1.1

> "an immediate 100 (Continue) response to encourage the client to send the request content." -- RFC 9110 Section 10.1.1

> "The origin server MUST NOT wait for the content before sending the 100 (Continue) response." -- RFC 9110 Section 10.1.1

## Why it matters

`Expect: 100-continue` lets a client ask whether the server will accept a request before it sends a large body. A server that waits for the body makes every such client stall until its own timeout. curl, for example, waits one second before sending the body anyway. Clients that wait longer, or do not send the body until they get an answer, hang.

The existing Expect tests ([`EXPECT-100-CL`](/docs/smuggling/expect-100-cl.html) and its desync variant) send the body straight away, so they never observe whether the server waits.

## Deep Analysis

### Chain of Reasoning

1. The request has a complete header section, `Content-Length: 5`, and `Expect: 100-continue`.
2. RFC 9110 §10.1.1 requires the origin server to answer right away, with `100 (Continue)` or with a final status it can decide from the headers.
3. The body is never sent, so a server that waits for it sends nothing, or a `408 (Request Timeout)` when its own patience ends.
4. A timeout or a `408` therefore shows that the server waited for the content, which the RFC forbids.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `100 Continue`, or any other final status than `408`, received while the body is withheld.
- **Fail:** `408`, no response before the read timeout, or the connection closed with no response.

## Sources

- [RFC 9110 Section 10.1.1 -- Expect](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1)
- [RFC 9110 Section 15.2.1 -- 100 Continue](https://www.rfc-editor.org/rfc/rfc9110#section-15.2.1)
