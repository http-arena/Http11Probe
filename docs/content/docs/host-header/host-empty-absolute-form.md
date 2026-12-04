---
title: "Host Empty with Absolute-Form — HTTP/1.1 Compliance"
description: "An absolute-form request whose Host value is empty. The target URI has an authority, so the server must use it and ignore Host. Tested against RFC 9112 §3.2.2."
weight: 7
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-EMPTY-ABSOLUTE-FORM` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) |
| **Requirement** | MUST ignore the received Host and use the target's authority |
| **Expected** | `2xx` = Pass, `400` or close = Warn |

## What it sends

An absolute-form request that carries the authority in the request-target, with an empty `Host`.

```http
GET http://localhost:8080/ HTTP/1.1\r\n
Host: \r\n
\r\n
```

## Why this is the counterpart of HOST-EMPTY-VALUE

An empty `Host` is only legitimate when the target URI has no authority ([`HOST-EMPTY-VALUE`](/docs/host-header/host-empty-value.html)). Here the target URI is `http://localhost:8080/`, which has one. The two tests check that a server tells the cases apart instead of treating every empty `Host` the same way.

## What the RFC says

The client broke a rule:

> "If the target URI includes an authority component, then a client MUST send a field value for Host that is identical to that authority component, excluding any userinfo subcomponent and its "@" delimiter (Section 4.2 of [HTTP])." -- RFC 9112 Section 3.2

The server's rule for absolute-form does not depend on the `Host` value:

> "When an origin server receives a request with an absolute-form of request-target, the origin server MUST ignore the received Host header field (if any) and instead use the host information of the request-target. Note that if the request-target does not have an authority component, an empty Host header field will be sent in this case." -- RFC 9112 Section 3.2.2

> "A server MUST accept the absolute-form in requests even though most HTTP/1.1 clients will only send the absolute-form to a proxy." -- RFC 9112 Section 3.2.2

The empty value also matches the `Host` grammar (`reg-name` can be empty), so the MUST-400 rule for an invalid `Host` value does not apply.

## Why it matters

A server that ignores `Host` for absolute-form requests uses one authority, the one in the request line, for routing. A server that rejects or routes on the empty `Host` instead shows that its routing decision depends on a field the RFC tells it to disregard. That is the same split that makes a `Host` that disagrees with the request-target dangerous behind a proxy ([`SMUG-ABSOLUTE-URI-HOST-MISMATCH`](/docs/smuggling/absolute-uri-host-mismatch.html)).

## Deep Analysis

### Chain of Reasoning

1. The request-target `http://localhost:8080/` is absolute-form and includes an authority.
2. RFC 9112 §3.3 takes the target URI from the request-target itself when it is in absolute-form; `Host` plays no part.
3. RFC 9112 §3.2.2 requires an origin server to ignore the received `Host` and use the request-target's host information.
4. The server should therefore answer as it would for `http://localhost:8080/`.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `2xx`. The server took the authority from the request-target.
- **Warn:** `400` or connection close. Rejecting a request whose `Host` breaks the client rule above is conservative, but it is not what RFC 9112 §3.2.2 asks for.
- **Fail:** anything else, or a timeout. A server that does not accept absolute-form at all (for example `404`) also fails [`ABSOLUTE-FORM`](/docs/request-line/absolute-form.html).

## Sources

- [RFC 9112 Section 3.2 -- Request Target](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
- [RFC 9112 Section 3.2.2 -- absolute-form](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2)
- [RFC 9112 Section 3.3 -- Reconstructing the Target URI](https://www.rfc-editor.org/rfc/rfc9112#section-3.3)
- [Issue #165 -- Review - COMP-HOST-EMPTY-VALUE](https://github.com/MDA2AV/Http11Probe/issues/165)
