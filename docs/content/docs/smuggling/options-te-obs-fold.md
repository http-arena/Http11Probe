---
title: "OPTIONS TE Obs Fold — Request Smuggling"
description: "A two-step sequence: OPTIONS with folded Transfer-Encoding plus Content-Length, then a follow-up GET. Tested against RFC 9112 §5.2."
weight: 1
---

| | |
|---|---|
| **Test ID** | `SMUG-OPTIONS-TE-OBS-FOLD` |
| **Category** | Smuggling |
| **RFC** | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) |
| **Requirement** | MUST |
| **Expected** | `400`/`405` or close, or `2xx` and then close = Pass; `2xx` with the connection kept open = Fail |

## What it sends

A two-step sequence: `OPTIONS` with folded `Transfer-Encoding` plus `Content-Length`, then a follow-up `GET`.

```http
OPTIONS / HTTP/1.1\r\n
Host: localhost:8080\r\n
Transfer-Encoding:\r\n
 chunked\r\n
Content-Length: 23\r\n
\r\n
D\r\n
hello-bananas\r\n
0\r\n
\r\n

GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "A server that receives an obs-fold in a request message ... MUST either reject the message by sending a 400 (Bad Request) ... or replace each received obs-fold with one or more SP octets." -- RFC 9112 Section 5.2

If unfolded to `Transfer-Encoding: chunked` while `Content-Length` is also present, connection safety rules still apply.

## Partial Coverage Note

Existing test `SMUG-TE-OBS-FOLD` already covers this grammar issue in a single request. This variant exercises the `OPTIONS` method path and verifies follow-up connection handling.

## Why it matters

Method-specific parser branches can bypass generic TE validation. This is the class highlighted by recent OPTIONS+obs-fold smuggling disclosures.

### A body valid under both framings

The body is `D\r\nhello-bananas\r\n0\r\n\r\n` with `Content-Length: 23`, which is complete under both framings, so a server that unfolds the header and frames the body as chunked answers straight away instead of waiting for more data. What decides the verdict is whether the connection closes after that response.

> "A server MAY reject a request that contains both Content-Length and Transfer-Encoding or process such a request in accordance with the Transfer-Encoding alone. Regardless, the server MUST close the connection after responding to such a request to avoid the potential attacks." -- RFC 9112 Section 6.1

## Sources

- [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2)
