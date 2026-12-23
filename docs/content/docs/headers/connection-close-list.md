---
title: "Connection Close List — HTTP/1.1 Compliance"
description: "A GET request with Connection: TE, close. The server must close the connection after its answer. Tested against RFC 9112 §9.6."
weight: 26
---

| | |
|---|---|
| **Test ID** | `COMP-CONNECTION-CLOSE-LIST` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6), [RFC 9110 §7.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-7.6.1) |
| **Requirement** | MUST close the connection |
| **Expected** | `2xx` that says `Connection: close`, then closed = Pass; closed without saying so = Warn |

## What it sends

A GET request with two connection options. Perl's `LWP::UserAgent` sends these fields by default.

```http
GET / HTTP/1.1\r\n
TE: deflate,gzip;q=0.3\r\n
Connection: TE, close\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "A server that receives a "close" connection option MUST initiate closure of the connection (see below) after it sends the final response to the request that contained the "close" connection option." -- RFC 9112 Section 9.6

> "The server SHOULD send a "close" connection option in its final response on that connection." -- RFC 9112 Section 9.6

> "Connection = #connection-option" -- RFC 9110 Section 7.6.1

> "A sender of TE MUST also send a "TE" connection option within the Connection header field (Section 7.6.1) to inform intermediaries not to forward this field." -- RFC 9110 Section 10.1.4

## Why it matters

The client says that it will not send another request, and some clients read until the server closes. If the server compares the whole field value with `close`, it does not find it here and keeps the connection open until a timeout. Each such request then holds a connection that nobody uses.

## Deep Analysis

### Chain of Reasoning

1. `Connection` is a list of options, and a client that sends `TE` has to add the option `TE` to it.
2. `close` is one of the options, so the server received it.
3. The server MUST close the connection after its answer, as in `COMP-CONNECTION-CLOSE`.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx` with `Connection: close`, and the server closes the connection.
- **Warn:** the server closes, but its response does not say so. The close is a MUST, the announcement a SHOULD, as in `COMP-CONNECTION-CLOSE`.
- **Fail:** the connection stays open, the request is refused, or there is no answer.

## Sources

- [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6)
- [RFC 9110 §7.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-7.6.1)
- [RFC 9110 §10.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.4)
