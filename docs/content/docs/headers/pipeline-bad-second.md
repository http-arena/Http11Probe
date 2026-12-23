---
title: "Pipeline Bad Second — HTTP/1.1 Compliance"
description: "A valid POST with garbage behind its body in the same write. The POST must get its own answer first. Tested against RFC 9112 §9.3.2."
weight: 31
---

| | |
|---|---|
| **Test ID** | `COMP-PIPELINE-BAD-SECOND` |
| **Category** | Compliance |
| **Type** | Sequence (1 step) |
| **RFC** | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2), [RFC 9112 §9.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.2) |
| **Requirement** | MUST answer in order |
| **Expected** | `2xx` with the echo first = Pass; close without an answer = Warn; an error first = Fail |

## What it does

### Step 1: a valid POST, and garbage behind its body

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
\r\n
hello???\r\n
\r\n
```

The body ends behind `hello`. What follows is `???` and two line ends.

## What the RFC says

> "A server MAY process a sequence of pipelined requests in parallel if they all have safe methods (Section 9.2.1 of [HTTP]), but it MUST send the corresponding responses in the same order that the requests were received." -- RFC 9112 Section 9.3.2

> "A client that has more than one outstanding request on a connection MUST maintain a list of outstanding requests in the order sent and MUST associate each received response message on that connection to the first outstanding request that has not yet received a final (non-1xx) response." -- RFC 9112 Section 9.2

## Why it matters

A client gives the first answer to the first request. If the server reads ahead, finds the garbage and sends its `400` first, the client believes that the POST failed. The application may have run it all the same, and the client sends the order a second time.

## Deep Analysis

### Chain of Reasoning

1. `Content-Length` ends the POST behind `hello`, so the POST is complete and valid.
2. The garbage behind it is the start of another, invalid request. It gets the second answer, if any.
3. The answers have to come in this order. An error in the first place is an answer to the wrong request.

### Scoring Justification

**Scored (MUST).** What happens to the garbage is not judged: a `400`, a close or silence are all right.

- **Pass:** the first answer is a `2xx` with `hello`, or a static `2xx`.
- **Warn:** the connection closes and no answer can be read. A server that closes while data is unread resets the connection, and that can destroy the answer on its way. It may also close at any time without an answer (RFC 9112 §9.5).
- **Fail:** the first answer is an error or has another body, or there is no answer.

## Sources

- [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2)
- [RFC 9112 §9.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.2)
