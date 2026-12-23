---
title: "TE Null — Request Smuggling"
description: "Transfer-Encoding: chunked<NUL> with Content-Length present. Tested against RFC 9110 §5.5."
weight: 54
---

| | |
|---|---|
| **Test ID** | `SMUG-TE-NULL` |
| **Category** | Smuggling |
| **RFC** | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5), [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) |
| **Requirement** | MUST reject malformed field value |
| **Expected** | `400` or close |

## What it sends

`Transfer-Encoding: chunked<NUL>` with `Content-Length` present.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding: chunked\x00\r\n
Content-Length: 23\r\n
\r\n
D\r\n
hello-bananas\r\n
0\r\n
\r\n
```

The body is a complete message under both framings: `hello-bananas` when the chunks are decoded, or 23 raw octets by Content-Length. The echo shows which framing the server used. With a body that only fits Content-Length, a server that wrongly accepted the coding would fail to read it and answer `400`, exactly like a server that rejected it.

## Why it matters

NUL handling differences (truncate vs reject) are a classic parser differential that can destabilize message framing.

## Sources

- [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5)
- [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1)
