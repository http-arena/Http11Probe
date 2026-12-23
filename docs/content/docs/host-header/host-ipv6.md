---
title: "Host IPv6 — HTTP/1.1 Compliance"
description: "A GET request whose Host field is an IPv6 address in square brackets. Tested against RFC 9110 §7.2."
weight: 8
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-IPV6` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2), [RFC 3986 §3.2.2](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.2) |
| **Requirement** | MUST accept a valid field value |
| **Expected** | `2xx` = Pass; `3xx`, `404` or `421` = Warn; any other refusal = Fail |

## What it sends

A GET request whose `Host` field has an IPv6 address in square brackets. Every client sends this for a URL such as `http://[::1]:8080/`.

```http
GET / HTTP/1.1\r\n
Host: [::1]:8080\r\n
\r\n
```

## What the RFC says

> "Host = uri-host [ ":" port ] ; Section 4" -- RFC 9110 Section 7.2

> "IP-literal = "[" ( IPv6address / IPvFuture ) "]"" -- RFC 3986 Section 3.2.2

> "If the target URI includes an authority component, then a client MUST send a field value for Host that is identical to that authority component, excluding any userinfo subcomponent and its "@" delimiter" -- RFC 9112 Section 3.2

## Why it matters

The client has no choice here: it has to send the authority of the URL as it is. A server that refuses this value cannot be reached by its IPv6 address. The usual cause is code that splits the value at the first colon, or that compares it with the characters of a DNS name.

## Deep Analysis

### Chain of Reasoning

1. `uri-host` is the `host` rule of RFC 3986, and an address in square brackets (`IP-literal`) is one of its three forms.
2. `[::1]` is the host and `8080` the port, so the field value is valid. The rule that demands a `400` for an invalid `Host` value does not apply.
3. A valid element has to be read with the meaning it has: "A recipient MUST interpret a received protocol element according to the semantics defined for it by this specification" (RFC 9110 §2.4).
4. A server may still be configured for other hosts only. It then answers `421`, `404` or a redirect. Such an answer shows that it understood the value.

### Scoring Justification

**Scored (MUST).** The request is valid.

- **Pass:** `2xx`.
- **Warn:** `3xx`, `404` or `421`. The server understood the value, but does not serve this host.
- **Fail:** any other status, a close, or no answer.

## Sources

- [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2)
- [RFC 3986 §3.2.2](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.2)
- [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
