---
title: "Host Empty Value — HTTP/1.1 Compliance"
description: "An origin-form request with an empty Host value, so the target URI has no authority. Tested against RFC 9112 §3.2 and §3.3."
weight: 6
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-EMPTY-VALUE` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §3.3](https://www.rfc-editor.org/rfc/rfc9112#section-3.3), [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) |
| **Requirement** | SHOULD reject, unless a configured default authority applies |
| **Expected** | `400`/`421` or close = Pass, `2xx` = Warn |

## What it sends

An origin-form request whose single `Host` header has an empty value.

```http
GET / HTTP/1.1\r\n
Host: \r\n
\r\n
```

## When an empty Host is legitimate

RFC 9112 allows an empty `Host` in exactly one situation: the target URI has no authority.

> "If the authority component is missing or undefined for the target URI, then a client MUST send a Host header field with an empty field value." -- RFC 9112 Section 3.2

HTTP over a UNIX domain socket is the common case: there is no host or port, so clients such as [excon](https://github.com/excon/excon) send `GET / HTTP/1.1` with an empty `Host`.

This test is built so that condition holds. With an origin-form target, the server reconstructs the target URI's authority from the `Host` field alone:

> "If the request-target is in authority-form, the target URI's authority component is the request-target. Otherwise, the target URI's authority component is the field value of the Host header field. If there is no Host header field or if its field value is empty or invalid, the target URI's authority component is empty." -- RFC 9112 Section 3.3

The request is HTTP/1.1, has one `Host` line, and uses origin-form, so the only source of authority is the empty field. The target URI therefore has no authority.

The opposite case, where the target URI *does* carry an authority, is tested by [`HOST-EMPTY-ABSOLUTE-FORM`](/docs/host-header/host-empty-absolute-form.html).

## What the RFC says the server does

> "If the target URI's authority component is empty and its URI scheme requires a non-empty authority (as is the case for "http" and "https"), the server can reject the request or determine whether a configured default applies that is consistent with the incoming connection's context." -- RFC 9112 Section 3.3

> "Supplying a default name for authority within the context of a secured connection is inherently unsafe if there is any chance that the user agent's intended authority might differ from the default. A server that can uniquely identify an authority from the request context MAY use that identity as a default without this risk." -- RFC 9112 Section 3.3

Rejecting is the safe default. Serving the request is acceptable when the server has a configured default authority that fits the connection, for example a single-site server listening on a UNIX socket.

## Why it matters

Rejecting every empty `Host` breaks correct clients. Puma added a strict empty-Host rejection in 8.1.0 and it broke UNIX-socket clients ([puma/puma#4152](https://github.com/puma/puma/issues/4152)).

Accepting every empty `Host` has its own risk: a multi-tenant server that falls back to a default virtual host serves that host's content to any client that omits the authority.

## Deep Analysis

### Relevant ABNF Grammar

```
Host     = uri-host [ ":" port ]
uri-host = <host, see [URI], Section 3.2.2>
host     = IP-literal / IPv4address / reg-name
reg-name = *( unreserved / pct-encoded / sub-delims )
```

`reg-name` is `*( ... )`, so it matches the empty string. An empty `Host` value is grammatically valid, so it is not the "invalid field value" that triggers the MUST-400 rule:

> "A server MUST respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." -- RFC 9112 Section 3.2

### RFC 9110 §4.2.1

> "A sender MUST NOT generate an "http" URI with an empty host identifier. A recipient that processes such a URI reference MUST reject it as invalid." -- RFC 9110 Section 4.2.1

This does not turn the empty `Host` into a MUST-400. The client generated no URI with an empty host; it sent an origin-form target and an empty `Host`, as RFC 9112 §3.2 requires. A server that applies a default replaces the empty authority before processing the request:

> "An empty authority is replaced with the configured default before further processing of the request." -- RFC 9112 Section 3.3

### Scoring Justification

**Scored (SHOULD).** Rejecting is the recommended behavior; applying a configured default is the permitted alternative.

- **Pass:** `400`, `421 (Misdirected Request)`, or connection close. The server declined to pick an authority.
- **Warn:** `2xx`. The server applied a default authority, which RFC 9112 §3.3 permits.
- **Fail:** anything else, such as `500`. The server neither rejected the request cleanly nor served it.

This test scored `2xx` as a MUST failure until [#165](https://github.com/MDA2AV/Http11Probe/issues/165) pointed out the §3.2 client requirement and the §3.3 server choice.

## Sources

- [RFC 9112 Section 3.2 -- Request Target](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
- [RFC 9112 Section 3.3 -- Reconstructing the Target URI](https://www.rfc-editor.org/rfc/rfc9112#section-3.3)
- [RFC 9110 Section 4.2.1 -- http URI Scheme](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.1)
- [Issue #165 -- Review - COMP-HOST-EMPTY-VALUE](https://github.com/MDA2AV/Http11Probe/issues/165)
