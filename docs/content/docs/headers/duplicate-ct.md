---
title: "Duplicate Content-Type — HTTP/1.1 Compliance"
description: "A POST request with two Content-Type headers that have conflicting values. Tested against RFC 9110 §5.3."
weight: 20
---

| | |
|---|---|
| **Test ID** | `COMP-DUPLICATE-CT` |
| **Category** | Compliance |
| **Scored** | Yes |
| **RFC** | [RFC 9110 §5.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.3) |
| **RFC Level** | N/A |
| **Expected** | `400` preferred, `2xx` acceptable |

## What it sends

A POST request with two `Content-Type` headers that have conflicting values.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 5\r\n
Content-Type: text/plain\r\n
Content-Type: text/html\r\n
\r\n
hello
```

## What the RFC says

> "This means that, aside from the well-known exception noted below, a sender MUST NOT generate multiple field lines with the same name in a message (whether in the headers or trailers) or append a field line when a field line of the same name already exists in the message, unless that field's definition allows multiple field line values to be recombined as a comma-separated list (i.e., at least one alternative of the field's definition allows a comma-separated list, such as an ABNF rule of #(values) defined in Section 5.6.1)." -- RFC 9110 Section 5.3

> "A recipient MAY combine multiple field lines within a field section that have the same field name into one field line, without changing the semantics of the message, by appending each subsequent field line value to the initial field line value in order, separated by a comma (",") and optional whitespace (OWS, defined in Section 5.6.3)." -- RFC 9110 Section 5.3

`Content-Type` is not a list-based header — it has a single value. Duplicate `Content-Type` headers with different values create ambiguity about which value the server uses.

The rule above binds the sender. For the recipient, RFC 9110 has no requirement, only a warning:

> "Recipients often attempt to handle this error by using the last syntactically valid member of the list, leading to potential interoperability and security issues if different implementations have different error handling behaviors." -- RFC 9110 Section 8.3

## Why it matters

When a proxy and origin server disagree on which `Content-Type` to use, it can lead to content-type confusion attacks. An attacker could craft a request that a proxy interprets as `text/plain` while the origin processes as `text/html`, enabling XSS or other injection attacks.

## Verdicts

- **Pass** — Server rejects with `400` or closes the connection
- **Warn** — Server accepts with `2xx` (silently picks one value)
- **Fail** — Server returns an unexpected error status

## Sources

- [RFC 9110 §5.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.3)
- [RFC 9110 §8.3](https://www.rfc-editor.org/rfc/rfc9110#section-8.3)
