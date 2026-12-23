---
title: "GET With Content-Length: 0 — HTTP/1.1 Compliance"
description: "A GET request with Content-Length: 0 and no body. Zero declares that there is no content, so the request must be accepted. Tested against RFC 9110 §8.6."
weight: 2
---

| | |
|---|---|
| **Test ID** | `COMP-GET-CL-ZERO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) |
| **Requirement** | MUST accept |
| **Expected** | `2xx` |

## What it sends

A GET request with `Content-Length: 0` and nothing after the header section.

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 0\r\n
\r\n
```

## What the RFC says

> "Any Content-Length field value greater than or equal to zero is valid." -- RFC 9110 Section 8.6

> "If a valid Content-Length header field is present without Transfer-Encoding, its decimal value defines the expected message body length in octets." -- RFC 9112 Section 6.3

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

The message body is zero octets long. This is a GET without content, just like one without the header.

Clients are asked not to send the header here: "A user agent SHOULD NOT send a Content-Length header field when the request message does not contain content and the method semantics do not anticipate such data" (RFC 9110 Section 8.6). That is advice to the client. It does not make the field invalid.

## Why it matters

Real clients send this request:

- Java's `HttpClient` sent `Content-Length: 0` with a simple GET until JDK 19. The [bug report](https://bugs.openjdk.org/browse/JDK-8283544) says that "Quite some services die on this header because they do not expect a body related header for a get."
- PowerShell's `Invoke-WebRequest` sends it with a GET when `-ContentType` is given.

A server that wants to refuse GET requests with a body may check whether `Content-Length` is present instead of reading its value. It then refuses these clients, although they sent no body.

## Deep Analysis

### Chain of Reasoning

1. `0` matches `Content-Length = 1*DIGIT`, so the field is valid.
2. There is no `Transfer-Encoding`, so RFC 9112 §6.3 sets the message body length to zero octets. The request is complete at the end of the header section.
3. RFC 9110 §9.3.1 says that "content received in a GET request" might lead some implementations to reject the request. This request has no content, so that does not apply.
4. A server that answers `400` treats the presence of the field as a body. That is not what the field means.

### Scoring Justification

**Scored (MUST).** No sentence in the RFC names this exact request. The level follows from §2.4: the server MUST interpret the field according to its semantics, and those say that there is no content. What remains is an ordinary GET, and "All general-purpose servers MUST support the methods GET and HEAD" (RFC 9110 Section 9.1).

- **Pass:** `2xx`.
- **Fail:** any other status, a connection closed without a response, or no response at all, which suggests that the server is waiting for a body.

Refusing a GET that does carry a body is a separate question, covered by [`GET-WITH-CL-BODY`](/docs/body/get-with-cl-body.html). A server can do that and still pass this test.

## Sources

- [RFC 9110 Section 8.6 -- Content-Length](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9110 Section 2.4 -- Error Handling](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
- [RFC 9110 Section 9.3.1 -- GET](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1)
- [RFC 9112 Section 6.3 -- Message Body Length](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
- [JDK-8283544 -- HttpClient GET method adds Content-Length: 0 header](https://bugs.openjdk.org/browse/JDK-8283544)
