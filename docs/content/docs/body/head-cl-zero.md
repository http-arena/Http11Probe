---
title: "HEAD With Content-Length: 0 — HTTP/1.1 Compliance"
description: "A HEAD request with Content-Length: 0 and no body. Zero declares that there is no content, so the request must be accepted. Tested against RFC 9110 §8.6."
weight: 2
---

| | |
|---|---|
| **Test ID** | `COMP-HEAD-CL-ZERO` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) |
| **Requirement** | MUST accept |
| **Expected** | `2xx`; `405`/`501` = Warn |

## What it sends

A HEAD request with `Content-Length: 0` and nothing after the header section.

```http
HEAD / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 0\r\n
\r\n
```

## What the RFC says

> "Any Content-Length field value greater than or equal to zero is valid." -- RFC 9110 Section 8.6

> "If a valid Content-Length header field is present without Transfer-Encoding, its decimal value defines the expected message body length in octets." -- RFC 9112 Section 6.3

> "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification, including extensions to this specification, unless the recipient has determined (through experience or configuration) that the sender incorrectly implements what is implied by those semantics." -- RFC 9110 Section 2.4

The message body is zero octets long. This is a HEAD without content, just like one without the header.

## Why it matters

PowerShell sends this request for every `Invoke-WebRequest -Method Head`: it [adds empty content](https://github.com/PowerShell/PowerShell/blob/master/src/Microsoft.PowerShell.Commands.Utility/commands/utility/WebCmdlet/Common/WebRequestPSCmdlet.Common.cs) to requests without a body, except for a plain GET. A server that refuses the header cannot be checked with HEAD from PowerShell at all.

The cause is the same as for [`GET-CL-ZERO`](/docs/body/get-cl-zero.html): checking whether `Content-Length` is present instead of reading its value.

## Deep Analysis

### Chain of Reasoning

1. `0` matches `Content-Length = 1*DIGIT`, so the field is valid.
2. There is no `Transfer-Encoding`, so RFC 9112 §6.3 sets the message body length to zero octets. The request is complete at the end of the header section.
3. RFC 9110 §9.3.2 says that "content received in a HEAD request" might lead some implementations to reject the request. This request has no content, so that does not apply.
4. A server that answers `400` treats the presence of the field as a body. That is not what the field means.

### Scoring Justification

**Scored (MUST).** No sentence in the RFC names this exact request. The level follows from §2.4: the server MUST interpret the field according to its semantics, and those say that there is no content.

- **Pass:** `2xx`.
- **Warn:** `405` or `501`. The server does not support HEAD here with or without the header, so the answer says nothing about the header. Support for HEAD itself is scored by [`HEAD-NO-BODY`](/docs/request-line/head-no-body.html).
- **Fail:** any other status, a connection closed without a response, or no response at all, which suggests that the server is waiting for a body.

Refusing a HEAD that does carry a body is a separate question, covered by [`HEAD-CL-BODY`](/docs/smuggling/head-cl-body.html). A server can do that and still pass this test.

## Sources

- [RFC 9110 Section 8.6 -- Content-Length](https://www.rfc-editor.org/rfc/rfc9110#section-8.6)
- [RFC 9110 Section 2.4 -- Error Handling](https://www.rfc-editor.org/rfc/rfc9110#section-2.4)
- [RFC 9110 Section 9.3.2 -- HEAD](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2)
- [RFC 9112 Section 6.3 -- Message Body Length](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
