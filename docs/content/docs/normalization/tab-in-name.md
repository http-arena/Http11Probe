---
title: "Tab In Name — Header Normalization"
description: "A POST request to /echo with a valid Content-Length: 11 for body framing, plus a header containing a tab character in the name: Content\\tLength: 99."
weight: 3
---

| | |
|---|---|
| **Test ID** | `NORM-TAB-IN-NAME` |
| **Category** | Normalization |
| **Requirement** | SHOULD reject (RFC 9112 §2.2); no MUST applies |
| **Expected** | `400` or close (pass), normalize (fail), drop or preserve (warn) |

## What it sends

A POST request to `/echo` with a valid `Content-Length: 11` for body framing, plus a header containing a tab character in the name: `Content\tLength: 99`.

```http
POST /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 11\r\n
Content[TAB]Length: 99\r\n
\r\n
hello world
```

## What the RFC says

RFC 9110 Section 5.1 defines field names using the `token` production:

> `token = 1*tchar`
> `tchar = "!" / "#" / "$" / "%" / "&" / "'" / "*" / "+" / "-" / "." / "^" / "_" / "`" / "|" / "~" / DIGIT / ALPHA`

The horizontal tab character (0x09) is not a valid `tchar`, so `Content\tLength` is not a valid header name.

## Pass / Fail / Warn

**Pass:** Server rejects the request (`400` or close).
**Fail:** Server normalizes `Content\tLength` to `Content-Length` — the echo shows `Content-Length: 99`.
**Warn:** Server accepts the request, whether it drops the field or keeps the name with the tab. `RFC9112-5-INVALID-HEADER-NAME` and `MAL-NON-ASCII-HEADER-NAME` score a `2xx` for an invalid name the same way.

## Why it matters

A server that converts a tab to a hyphen (or strips it) silently transforms an invalid header name into a real Content-Length header. Proxies that pass the tab-containing name through without recognizing it create a smuggling vector when the back-end normalizes.

### Requirement level

The field line does not match the RFC 9112 grammar. RFC 9112 §2.2 covers that at SHOULD level: "When a server listening only for HTTP request messages, or processing what appears from the start-line to be an HTTP request message, receives a sequence of octets that does not match the HTTP-message grammar aside from the robustness exceptions listed above, the server SHOULD respond with a 400 (Bad Request) response and close the connection." No rule raises that to a MUST, and RFC 9110 §2.4 lets a recipient recover from an invalid construct unless noted otherwise. The test is labelled SHOULD; its verdicts are unchanged.
