---
title: "Pipeline Safe — Request Smuggling"
description: "This is a baseline sequence test — it sends two clean requests in one write, then a third on the same connection, to verify that the server supports normal HTTP/1.1 pipelining."
weight: 15
---

| | |
|---|---|
| **Test ID** | `SMUG-PIPELINE-SAFE` |
| **Category** | Smuggling |
| **Type** | Sequence (2 steps) |
| **Scored** | No |
| **RFC** | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2) |
| **RFC Level** | MUST |
| **Expected** | `2xx` + `2xx` + `2xx` |

## What it does

This is a **baseline sequence test** — it sends two clean, unambiguous requests in one write, then a third on the same connection, to verify that the server supports normal HTTP/1.1 pipelining.

### Step 1: Two GETs in one write

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

### Step 2: Third GET

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

All three requests are identical, clean, and unambiguous. No smuggling payload. The third one shows whether the connection is still in step: a server that dropped the second request sends two answers instead of three, and the client takes the last one for the answer to its second request.

## What the RFC says

> "A client that supports persistent connections MAY "pipeline" its requests (i.e., send multiple requests without waiting for each response). A server MAY process a sequence of pipelined requests in parallel if they all have safe methods, but it MUST send the corresponding responses in the same order that the requests were received." — RFC 9112 §9.3.2

## Why it matters

This test serves as a **control** for the other sequence tests. If a server can't handle clean GETs on one connection, the results of desync and MUST-close tests are unreliable — failures could be caused by missing pipelining support rather than smuggling vulnerabilities.

## Verdicts

- **Pass** — All three GETs return `2xx`, or both pipelined ones do and the server then closes
- **Warn** — The server closes the connection before both pipelined GETs are answered (no pipelining support; the client can repeat them)
- **Fail** — A GET is not answered while the connection stays open, or gets something other than `2xx`

## Sources

- [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2)
