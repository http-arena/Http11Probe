---
title: "Obs-fold Echo — HTTP/1.1 Compliance"
description: "A folded header line sent to /echo, to see whether a server that accepts obs-fold replaces it with SP as RFC 9112 §5.2 requires."
weight: 3
---

| | |
|---|---|
| **Test ID** | `COMP-OBS-FOLD-ECHO` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) |
| **Requirement** | MUST reject with 400, or replace each obs-fold with SP |
| **Expected** | `400` = Pass, unfolded to `first second` = Warn, anything else = Fail |

## What it sends

A `GET` to `/echo` with a header value folded onto a second line, the obsolete `obs-fold` syntax.

```http
GET /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
X-Folded: first\r\n
 second\r\n
\r\n
```

The second line starts with a space, which makes it a continuation of `X-Folded`. The `/echo` endpoint returns the headers the application received, so the test can see what the server did with the fold.

## What the RFC says

> "A server that receives an obs-fold in a request message that is not within a "message/http" container MUST either reject the message by sending a 400 (Bad Request), preferably with a representation explaining that obsolete line folding is unacceptable, or replace each received obs-fold with one or more SP octets prior to interpreting the field value or forwarding the message downstream." -- RFC 9112 Section 5.2

The server has exactly two compliant options: reject with `400`, or unfold. Unfolding means the application sees `X-Folded: first second`.

## Why it matters

[`OBS-FOLD`](/docs/headers/obs-fold.html) sends a folded header to `/` and can only see the status code, so a `2xx` there cannot show whether the server unfolded correctly. This test makes the outcome visible. A server that keeps the continuation as a separate field, drops it, or passes the raw CRLF to the application has handed it a value the client never sent. That is the same disagreement between parsers that request smuggling relies on.

## Deep Analysis

### Relevant ABNF Grammar

```
obs-fold     = OWS CRLF RWS
             ; obsolete line folding
field-line   = field-name ":" OWS field-value OWS
```

### Chain of Reasoning

1. `X-Folded: first` is followed by a line that begins with SP, which matches `obs-fold`.
2. RFC 9112 §5.2 gives the server two options: reject with `400`, or replace the fold with one or more SP before interpreting the value.
3. After unfolding, the field value is `first second`. The echo shows it.
4. Any other echo, such as `first` alone, `second` as its own line, or a value still containing CRLF, means the server did neither.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400`. The strict option.
- **Warn:** `2xx` with `X-Folded: first second` in the echo. The permitted alternative. Also Warn when the server returns a static body, so the fold handling cannot be seen, or when the echo omits `X-Folded`.
- **Fail:** `2xx` where the echo shows the fold handled some other way, any other status, or no response. The RFC requires a `400` to reject, so close without a response does not count as one.

## Sources

- [RFC 9112 Section 5.2 -- Obsolete Line Folding](https://www.rfc-editor.org/rfc/rfc9112#section-5.2)
- [OBS-FOLD](/docs/headers/obs-fold.html) -- the status-only variant of this test
