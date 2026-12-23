---
title: "Absolute Form Scheme Case — HTTP/1.1 Compliance"
description: "GET HTTP://host/echo HTTP/1.1 — an absolute-form request-target with the scheme in uppercase. Tested against RFC 9112 §3.2.2."
weight: 34
---

| | |
|---|---|
| **Test ID** | `COMP-ABSOLUTE-FORM-SCHEME-CASE` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2), [RFC 9110 §4.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.3) |
| **Requirement** | MUST accept |
| **Expected** | `2xx` from `/echo` = Pass; static `2xx` or `3xx` = Warn; `404` or any refusal = Fail |

## What it sends

The request of [`COMP-ABSOLUTE-FORM`](/docs/request-line/absolute-form.html), with `HTTP://` in place of `http://`.

```http
GET HTTP://localhost:8080/echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: absform-6b2c\r\n
\r\n
```

The echo copies the request headers into the body, so the marker shows that the server parsed the URI into its path (`/echo`).

## What the RFC says

> "A server MUST accept the absolute-form in requests even though most HTTP/1.1 clients will only send the absolute-form to a proxy." -- RFC 9112 Section 3.2.2

> "The scheme and host are case-insensitive and normally provided in lowercase; all other components are compared in a case-sensitive manner." -- RFC 9110 Section 4.2.3

> "An implementation should accept uppercase letters as equivalent to lowercase in scheme names (e.g., allow "HTTP" as well as "http") for the sake of robustness but should only produce lowercase scheme names for consistency." -- RFC 3986 Section 3.1

## Why it matters

Code that looks for the text `http://` does not find it here. It then refuses the request, or takes the whole URI for a path. If a proxy in front reads the scheme correctly, the two disagree about the path that was requested, and a rule for a path applies in one of them only.

## Deep Analysis

### Chain of Reasoning

1. The scheme is case-insensitive, so `HTTP://localhost:8080/echo` and `http://localhost:8080/echo` are the same URI.
2. The request-target is therefore a valid absolute-form, and a server MUST accept that form.
3. Accepting means that the path of the URI is used. The marker in the answer shows this.

### Scoring Justification

**Scored (MUST).** The verdicts are those of `COMP-ABSOLUTE-FORM`. A server that fails there fails here as well; one that passes only there compares the scheme letter by letter.

- **Pass:** `2xx` with the marker.
- **Warn:** `2xx` without the marker (a static or catch-all answer), or `3xx`.
- **Fail:** `404`, any other refusal, a close, or no answer.

## Sources

- [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2)
- [RFC 9110 §4.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.3)
- [RFC 3986 §3.1](https://www.rfc-editor.org/rfc/rfc3986#section-3.1)
