---
title: "Host Underscore — HTTP/1.1 Compliance"
description: "A GET request whose Host name contains an underscore, as service names in container networks often do. Tested against RFC 3986 §3.2.2."
weight: 9
---

| | |
|---|---|
| **Test ID** | `COMP-HOST-UNDERSCORE` |
| **Category** | Compliance |
| **RFC** | [RFC 3986 §3.2.2](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.2), [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2) |
| **Requirement** | No RFC keyword; URI syntax allows the name |
| **Expected** | `2xx` = Pass; `400`, `3xx`, `404` or `421` = Warn; any other refusal = Fail |

## What it sends

A GET request with a host name that contains an underscore. Clients send this for a service that is named `my_service` in a container network.

```http
GET / HTTP/1.1\r\n
Host: my_service:8080\r\n
\r\n
```

## What the RFC says

> "reg-name = *( unreserved / pct-encoded / sub-delims )" -- RFC 3986 Section 3.2.2

> "unreserved = ALPHA / DIGIT / "-" / "." / "_" / "~"" -- RFC 3986 Section 2.3

> "A registered name intended for lookup in the DNS uses the syntax defined in Section 3.5 of [RFC1034] and Section 2.1 of [RFC1123]." -- RFC 3986 Section 3.2.2

## Why it matters

Container networks and hosts files resolve names with underscores, and clients put them into `Host` unchanged. A server that checks for the stricter syntax of DNS host names refuses requests that work with most servers.

## Deep Analysis

### Chain of Reasoning

1. `_` is one of the `unreserved` characters, so `my_service` is a valid `reg-name`, and the field value is valid.
2. RFC 3986 also says that a name for the DNS follows the stricter syntax of host names, which has no underscore. A server that only expects such names has a reason to refuse the request.
3. No sentence settles this with a keyword, so a `400` is a restriction to know about, not a violation.

### Scoring Justification

**Scored (N/A).** The RFCs have no keyword for this case.

- **Pass:** `2xx`.
- **Warn:** `400`: the server applies the rules for DNS host names. Or `3xx`, `404` or `421`: it understood the name, but does not serve this host.
- **Fail:** any other status (`500`, for example), a close, or no answer.

## Sources

- [RFC 3986 §3.2.2](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.2)
- [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2)
- [RFC 3986 §2.3](https://www.rfc-editor.org/rfc/rfc3986#section-2.3)
