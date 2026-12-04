---
title: "Whitespace Before Headers Echo — HTTP/1.1 Compliance"
description: "A whitespace-preceded line between the request-line and the first header, sent to /echo, to see whether the server processes it. Tested against RFC 9112 §2.2."
weight: 7
---

| | |
|---|---|
| **Test ID** | `COMP-WHITESPACE-BEFORE-HEADERS-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) |
| **Requirement** | MUST reject, or ignore the line without processing it |
| **Expected** | `400` or close = Pass, line ignored = Warn, line processed = Fail |

## What it sends

A `GET` to `/echo` whose first line after the request-line starts with a space and looks like a header field.

```http
GET /echo HTTP/1.1\r\n
 X-Injected: yes\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
\r\n
```

## What the RFC says

> "A recipient that receives whitespace between the start-line and the first header field MUST either reject the message as invalid or consume each whitespace-preceded line without further processing of it (i.e., ignore the entire line, along with any subsequent lines preceded by whitespace, until a properly formed header field is received or the header section is terminated)." -- RFC 9112 Section 2.2

> "Rejection or removal of invalid whitespace-preceded lines is necessary to prevent their misinterpretation by downstream recipients that might be vulnerable to request smuggling (Section 11.2) or response splitting (Section 11.1) attacks." -- RFC 9112 Section 2.2

Both rejecting and ignoring are compliant. Processing ` X-Injected: yes` as a header field is not.

## Why it matters

[`WHITESPACE-BEFORE-HEADERS`](/docs/headers/whitespace-before-headers.html) sends a line with only whitespace to `/`, so a `2xx` there cannot show whether the server ignored the line or processed it. Here the line carries a field. If `X-Injected` reaches the application, the server treated a line that one parser ignores as a real header. That is a way to hide a field from a front end and deliver it to a back end.

## Deep Analysis

### Chain of Reasoning

1. The line ` X-Injected: yes` sits between the start-line and the first header field, and begins with whitespace.
2. RFC 9112 §2.2 requires the recipient to reject the message, or to ignore that line and any following whitespace-preceded lines.
3. The next line, `Host: localhost:8080`, is a properly formed field, so a server that ignores the injected line still sees a valid request.
4. If the echo contains `X-Injected`, the server processed the line, which neither option allows.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400` or connection close. The RFC says "reject the message as invalid" and names no status code.
- **Warn:** `2xx` and the echo has no `X-Injected`. The line was ignored, the permitted alternative. A static body also lands here, because acceptance alone does not show a violation.
- **Fail:** `2xx` with `X-Injected` in the echo, any other status, or a timeout.

## Sources

- [RFC 9112 Section 2.2 -- Message Parsing](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
- [WHITESPACE-BEFORE-HEADERS](/docs/headers/whitespace-before-headers.html) -- the status-only variant of this test
