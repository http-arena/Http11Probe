---
title: "Head Error No Body — HTTP/1.1 Compliance"
description: "A HEAD request that gets an error answer. The answer must end behind its header section. Tested against RFC 9110 §9.3.2."
weight: 37
---

| | |
|---|---|
| **Test ID** | `COMP-HEAD-ERROR-NO-BODY` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §9.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2), [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) |
| **Requirement** | MUST NOT send content |
| **Expected** | `400` (or another error) with no body = Pass; no error to look at = Warn; any body = Fail |

## What it sends

A HEAD request with an invalid `Content-Length`, so that the answer is an error.

```http
HEAD / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: abc\r\n
\r\n
```

## What the RFC says

> "The HEAD method is identical to GET except that the server MUST NOT send content in the response." -- RFC 9110 Section 9.3.2

> "Any response to a HEAD request and any response with a 1xx (Informational), 204 (No Content), or 304 (Not Modified) status code is always terminated by the first empty line after the header fields, regardless of the header fields present in the message, and thus cannot contain a message body or trailer section." -- RFC 9112 Section 6.3

## Why it matters

Error answers often come from other code than normal ones: a fixed text that is written without a look at the method. [`COMP-HEAD-NO-BODY`](/docs/request-line/head-no-body.html) does not show this, because its request is valid. For the client the answer ends at the empty line. If the connection stays open, it takes the text behind it for the start of the next answer.

## Deep Analysis

### Chain of Reasoning

1. The rule covers every response to HEAD, whatever its status code.
2. The method can be read although the request is invalid, so the server knows that the answer must not have content.
3. `Content-Length` may still be in the answer. Only octets behind the header section are a violation.

### Scoring Justification

**Scored (MUST NOT).**

- **Pass:** an error status, and nothing behind the header section.
- **Warn:** the status is no error, or the connection closed without an answer. There is no error answer to look at; `RFC9112-6.1-CL-NON-NUMERIC` scores a server that accepts the length.
- **Fail:** any octets behind the header section, or no answer.

## Sources

- [RFC 9110 §9.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2)
- [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
