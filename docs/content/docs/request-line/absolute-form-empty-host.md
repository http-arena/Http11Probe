---
title: "Absolute Form Empty Host — HTTP/1.1 Compliance"
description: "GET http:///echo HTTP/1.1 — an absolute-form request-target without a host. Tested against RFC 9110 §4.2.1."
weight: 35
---

| | |
|---|---|
| **Test ID** | `COMP-ABSOLUTE-FORM-EMPTY-HOST` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §4.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.1), [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) |
| **Requirement** | MUST reject, unless a configured default host applies |
| **Expected** | `400`/`421` or close = Pass; `2xx`, `3xx` or another `4xx` = Warn; anything else = Fail |

## What it sends

An absolute-form request-target in which no host stands between `//` and the path. The `Host` field is valid.

```http
GET http:///echo HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

## What the RFC says

> "A sender MUST NOT generate an "http" URI with an empty host identifier. A recipient that processes such a URI reference MUST reject it as invalid." -- RFC 9110 Section 4.2.1

> "If the target URI's authority component is empty and its URI scheme requires a non-empty authority (as is the case for "http" and "https"), the server can reject the request or determine whether a configured default applies that is consistent with the incoming connection's context." -- RFC 9112 Section 3.3

> "When an origin server receives a request with an absolute-form of request-target, the origin server MUST ignore the received Host header field (if any) and instead use the host information of the request-target." -- RFC 9112 Section 3.2.2

## Why it matters

The host of an absolute-form request comes from the request-target, and `Host` has to be ignored. Here the request-target has none, so the request does not say which site it is for. A server that takes the host from `Host` instead, or uses its default site, may serve something else than the proxy in front allowed.

## Deep Analysis

### Chain of Reasoning

1. `http:///echo` has an authority, and this authority is empty. The `http` scheme does not allow that.
2. A server that reads the request-target processes the URI, so RFC 9110 §4.2.1 tells it to reject the request.
3. RFC 9112 §3.3 says that in absolute-form the target URI is the request-target, and that a server can use a configured default if the authority of the target URI is empty. It makes no exception for absolute-form.
4. So a `2xx` can come from a server that follows RFC 9112. The answer does not show whether the server used such a default, or took the received `Host`, which it MUST ignore here. That is worth a Warn, but not a Fail. [`COMP-HOST-EMPTY-VALUE`](/docs/host-header/host-empty-value.html) treats an empty `Host` in the same way.
5. The MUST names no status code. `400` is the code for an invalid request, `421` says that the server does not answer for this authority, and closing the connection refuses the request as well.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400`, `421`, or a close without an answer.
- **Warn:** `2xx` or `3xx`. The server accepted a target that names no host, which RFC 9112 §3.3 permits if a configured default applies.
- **Warn:** another `4xx`. The request is refused, but a `404` can have another reason: a server without support for absolute-form gives it for every such target.
- **Fail:** `5xx`, or no answer.

A server without support for absolute-form refuses every such target (see [`COMP-ABSOLUTE-FORM`](/docs/request-line/absolute-form.html)). Its Pass or Warn here says nothing about the empty host.

## Sources

- [RFC 9110 §4.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.1)
- [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2)
- [RFC 9112 §3.3](https://www.rfc-editor.org/rfc/rfc9112#section-3.3)
