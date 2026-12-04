---
title: "TE Vertical-Tab — Request Smuggling"
description: "Transfer-Encoding: <VTAB>chunked with Content-Length present. Tested against RFC 9110 §5.5."
weight: 52
---

| | |
|---|---|
| **Test ID** | `SMUG-TE-VTAB` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5), [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) |
| **Requirement** | MUST reject invalid transfer-coding token |
| **Expected** | `400` or close = Pass; `501` = Warn; anything else, including waiting, = Fail |

## What it sends

`Transfer-Encoding: <VTAB>chunked` with `Content-Length` present.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: \x0bchunked\r\n
Content-Length: 5\r\n
\r\n
hello
```

## Why it matters

Control-character obfuscation is a known TE parsing differential. One hop can reject while another normalizes and parses differently.

### 501 Not Implemented

Chunked is not the final transfer coding here, so RFC 9112 §6.3 requires a `400`: "If a Transfer-Encoding header field is present in a request and the chunked transfer coding is not the final encoding, the message body length cannot be determined reliably; the server MUST respond with the 400 (Bad Request) status code and then close the connection." Many servers answer `501` instead, which RFC 9112 §6.1 recommends for a transfer coding the server does not understand. That still rejects the request, so it scores **Warn**, not Fail.

## Sources

- [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1)
