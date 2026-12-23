---
title: "GET CL Prefix Desync — Request Smuggling"
description: "Step 1 sends a GET whose Content-Length body is the start of another request. If the server leaves that body unread, the follow-up GET completes it, and the echo shows it."
weight: 62
---

| | |
|---|---|
| **Test ID** | `SMUG-GET-CL-PREFIX-DESYNC` |
| **Category** | Smuggling |
| **Type** | Sequence (2 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1) |
| **RFC Level** | MAY |
| **Expected** | `400`, close, or a normal follow-up = Pass; follow-up refused = Warn; body parsed as a request = Fail |

## What it does

Step 1 sends a `GET` whose `Content-Length` body is the **start of another request**: the request-line of a `GET /echo` and a field name without its value. Step 2 sends a normal `GET /`.

If the server leaves the body unread, it parses it as the next request. The request-line of step 2 then becomes the value of the open field, `X-Swallowed: GET / HTTP/1.1`, and `/echo` sends it back. This is how a real attack captures the request of another user.

## What it sends

Step 1:

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length: 33\r\n
\r\n
GET /echo HTTP/1.1\r\n
X-Swallowed: 
```

Step 2:

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## Why it matters

RFC 9110 notes that content in a GET request "might lead some implementations to reject the request and close the connection because of its potential as a request smuggling attack." Even if a server chooses to accept such a request, it must ensure it stays synchronized by consuming or discarding the body bytes.

This test is unscored because GET-with-body handling is not uniformly defined across deployments, but a desync signal is still valuable telemetry.

## Verdicts

- **Pass**: The server rejects step 1 with `400`, closes the connection, or answers both requests normally.
- **Warn**: Step 1 or step 2 gets any other answer, or none.
- **Fail**: The answer to step 2 contains `X-Swallowed`: the body was parsed as a request. RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its response".

## Sources

- [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3)
- [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1)
