---
title: "HEAD Content-Length Matches GET — HTTP/1.1 Compliance"
description: "A GET and a HEAD for the same resource on one connection. Any Content-Length in the HEAD response must equal the GET content length. Tested against RFC 9110 §8.6."
weight: 4
---

| | |
|---|---|
| **Test ID** | `COMP-HEAD-CL-MATCHES-GET` |
| **Category** | Compliance |
| **Type** | Sequence (2 steps) |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) |
| **Requirement** | MUST NOT (send a mismatched Content-Length) |
| **Expected** | HEAD `Content-Length` absent, or equal to the GET content length |

## What it does

This is a **sequence test**: two requests on one connection.

### Step 1: GET

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Records the content length of the response: its `Content-Length`, or the decoded length of a chunked body.

### Step 2: HEAD

```http
HEAD / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

If the response carries `Content-Length`, it must equal the length from step 1.

## What the RFC says

> "A server MAY send a Content-Length header field in a response to a HEAD request (Section 9.3.2); a server MUST NOT send Content-Length in such a response unless its field value equals the decimal number of octets that would have been sent in the content of a response if the same request had used the GET method." -- RFC 9110 Section 8.6

> "The HEAD method is identical to GET except that the server MUST NOT send content in the response." -- RFC 9110 Section 9.3.2

## Why it matters

Clients and caches use HEAD to learn the size of a resource without downloading it. A server that drops the body for HEAD and then reports `Content-Length: 0`, or the length of a different body, gives them a wrong answer. A cache that updates a stored response from it ends up with a length that does not match the content it holds.

## Deep Analysis

### Chain of Reasoning

1. Step 1 establishes how many octets of content `GET /` produces.
2. RFC 9110 §8.6 lets the server omit `Content-Length` from the HEAD response.
3. If it sends one, the value must equal the step 1 length.
4. A different value violates the MUST NOT, whatever the reason. A common one is computing the length after the body has been removed.

### Scoring Justification

**Scored (MUST NOT).**

- **Pass:** the HEAD response has no `Content-Length`, or one equal to the GET content length.
- **Warn:** nothing to compare. The connection closed after the GET, the HEAD was not answered with `2xx`, or the GET length could not be determined. Support for HEAD itself is scored by [`HEAD-NO-BODY`](/docs/request-line/head-no-body.html).
- **Fail:** the GET did not succeed, or the HEAD `Content-Length` differs from the GET content length.

## Sources

- [RFC 9110 Section 8.6 -- Content-Length](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9110 Section 9.3.2 -- HEAD](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2)
