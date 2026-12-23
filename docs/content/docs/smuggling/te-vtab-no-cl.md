---
title: "TE Vertical-Tab Without CL — Request Smuggling"
description: "Transfer-Encoding: <VTAB>chunked without a Content-Length next to it. Tested against RFC 9112 §6.3."
weight: 63
---

| | |
|---|---|
| **Test ID** | `SMUG-TE-VTAB-NO-CL` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3), [RFC 9110 §5.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.3) |
| **Requirement** | MUST respond with 400, then close |
| **Expected** | `400` or close = Pass; `501` = Warn; anything else, including waiting, = Fail |

## What it sends

`Transfer-Encoding: <VTAB>chunked` and a chunked body, without `Content-Length`.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: \x0bchunked\r\n
\r\n
D\r\n
hello-bananas\r\n
0\r\n
\r\n
```

## What the RFC says

> "If a Transfer-Encoding header field is present in a request and the chunked transfer coding is not the final encoding, the message body length cannot be determined reliably; the server MUST respond with the 400 (Bad Request) status code and then close the connection." -- RFC 9112 Section 6.3

> "OWS = *( SP / HTAB )" -- RFC 9110 Section 5.6.3

## Why it matters

[`SMUG-TE-VTAB`](/docs/smuggling/te-vtab.html) sends the same value next to a `Content-Length`. Many servers refuse every request with both fields, and the reason hides how they read the value. Alone, it shows: a server that takes the vertical tab for whitespace decodes the body, while a proxy in front sees an unknown coding. This difference is the base of a smuggling attack.

## Deep Analysis

### Chain of Reasoning

1. The whitespace that may stand in front of a value is SP and HTAB. A vertical tab (`0x0B`) is a part of the value.
2. The value is therefore not `chunked`, and nothing else in the request says where the body ends.
3. The server MUST answer `400` and close. A close without an answer refuses the request as well.
4. Library functions such as C's `isspace` count the vertical tab as whitespace. Code that trims with them turns the value into `chunked`.

### Scoring Justification

**Scored (MUST).** The verdicts are those of `SMUG-TE-VTAB`.

- **Pass:** `400`, or a close without an answer.
- **Warn:** `501`, which RFC 9112 §6.1 recommends for a coding that the server does not understand.
- **Fail:** `2xx` or any other status, or no answer.

## Sources

- [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3)
- [RFC 9110 §5.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.3)
