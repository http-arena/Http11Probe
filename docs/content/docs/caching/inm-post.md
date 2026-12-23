---
title: "If-None-Match on POST — Caching"
description: "A POST with If-None-Match: *. If the server evaluates it, the answer is 412 and not 304. Tested against RFC 9110 §13.1.2."
weight: 19
---

| | |
|---|---|
| **Test ID** | `CAP-INM-POST` |
| **Category** | Capabilities |
| **Type** | Sequence (1 step) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) |
| **RFC Level** | MUST |
| **Expected** | `412` = Pass; any other answer that is not `304` = Warn; `304` = Fail |

## What it does

### Step 1: POST with a condition that is false

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
If-None-Match: *\r\n
\r\n
hello
```

The resource `/` exists, so `*` matches it, and the condition is false.

## What the RFC says

> "If the field value is "*", the condition is false if the origin server has a current representation for the target resource." -- RFC 9110 Section 13.1.2

> "the origin server MUST respond with either a) the 304 (Not Modified) status code if the request method is GET or HEAD or b) the 412 (Precondition Failed) status code for all other request methods." -- RFC 9110 Section 13.1.2

> "A server MUST ignore all received preconditions if its response to the same request without those conditions, prior to processing the request content, would have been a status code other than a 2xx (Successful) or 412 (Precondition Failed)." -- RFC 9110 Section 13.2.1

## Why it matters

`304` means "use the copy that you have". For a POST there is no copy, and the client learns neither that its request was refused nor why. The usual cause is code for static files or caching that looks at `If-None-Match` and not at the method.

## Verdicts

- **Pass:** `412`. The server evaluates the condition and gives the right answer for a POST.
- **Warn:** `2xx`: the server runs the POST without a look at the condition. Or a redirect, a refusal or a close: the server does not accept the POST here, and then it has to ignore the condition.
- **Fail:** `304`, or no answer.

## Sources

- [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2)
- [RFC 9110 §13.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-13.2.1)
