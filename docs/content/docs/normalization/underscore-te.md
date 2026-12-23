---
title: "Underscore TE — Header Normalization"
description: "A POST request to /echo with a valid Content-Length: 11 for body framing, plus a malformed Transfer_Encoding: chunked header using an underscore instead of a hyphen."
weight: 5
---

| | |
|---|---|
| **Test ID** | `NORM-UNDERSCORE-TE` |
| **Category** | Normalization |
| **Requirement** | SHOULD ignore an unknown field |
| **Expected** | `2xx` with the name kept or dropped (pass), normalize (fail), `400` or close (warn) |

## What it sends

A POST request to `/echo` with a valid `Content-Length: 11` for body framing, plus a `Transfer_Encoding: chunked` header using an underscore instead of a hyphen.

```http
POST /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 11\r\n
Transfer_Encoding: chunked\r\n
\r\n
hello world
```

## What the RFC says

Like `Content_Length`, the name `Transfer_Encoding` is a valid token per the `tchar` production but is not the standard `Transfer-Encoding` header. RFC 9110 Section 5.1 says about fields a server does not know: "Other recipients SHOULD ignore unrecognized header and trailer fields." The security concern is whether the server maps the underscore variant to the real Transfer-Encoding header.

## Pass / Fail / Warn

**Pass:** Server leaves the field alone: the echo shows `Transfer_Encoding: chunked` under its own name, or does not show it.
**Fail:** Server normalizes `Transfer_Encoding` to `Transfer-Encoding` — this creates a CL/TE conflict.
**Warn:** Server refuses the request (`400` or close), although the name is valid. Also Warn: a `2xx` without an echo, which cannot be judged.

## Why it matters

This is the Transfer-Encoding counterpart to `NORM-UNDERSCORE-CL` and closely related to `SMUG-TRANSFER_ENCODING`. If a proxy passes `Transfer_Encoding: chunked` through without recognizing it, but the back-end normalizes it to `Transfer-Encoding: chunked`, the back-end will use chunked framing while the proxy used Content-Length. This is a textbook CL.TE smuggling vector.

The existing `SMUG-TRANSFER_ENCODING` test checks if the server *processes* the underscore form. This normalization test additionally checks whether the *name itself* appears normalized in the echo output, regardless of whether the server acted on the value.
