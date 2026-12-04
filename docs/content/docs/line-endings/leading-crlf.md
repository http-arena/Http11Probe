---
title: "Leading CRLF — HTTP/1.1 Compliance"
description: "Two leading CRLF sequences before the request-line. Tested against RFC 9112 Section 2.2."
weight: 4
---

| | |
|---|---|
| **Test ID** | `COMP-LEADING-CRLF` |
| **Category** | Compliance |
| **RFC** | [RFC 9112 Section 2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) |
| **Requirement** | SHOULD ignore |
| **Expected** | `2xx` = Pass; `400` or close = Warn |

## What it sends

One empty line (CRLF) before the request-line.

```http
\r\n
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Exactly one CRLF precedes the request-line, the case the RFC's SHOULD covers. (The test used to send two. A server that ignores one and then rejects the second is still within "at least one", so a `400` to two CRLFs could not be scored as a deviation.)


## What the RFC says

> "In the interest of robustness, a server that is expecting to receive and parse a request-line SHOULD ignore at least one empty line (CRLF) received prior to the request-line." — RFC 9112 Section 2.2

This is a SHOULD, not a MUST: ignoring the empty line is the recommended behavior, and rejecting it is a deviation from the recommendation, not a violation.

## Pass / Warn explanation

| Response | Verdict | Reasoning |
|---|---|---|
| `2xx` | Pass | The server ignored the empty line, as the RFC recommends |
| `400` or close | Warn | The server rejected a request the RFC says it should accept |
| Anything else, or no response | Fail | The request is complete, so waiting answers nothing |

## Why it matters

Leading CRLFs can appear on persistent connections due to extra bytes after a previous response. The RFC encourages tolerance as a robustness measure. Both strict and tolerant behaviors are acceptable, which is why both produce non-failing verdicts.

## Deep Analysis

### ABNF grammar for line endings

The HTTP message grammar from RFC 9112 Section 2.1:

```
HTTP-message = start-line CRLF
               *( field-line CRLF )
               CRLF
               [ message-body ]
```

From RFC 5234 Appendix B.1:

```
CRLF = CR LF        ; Internet standard newline
CR   = %x0D          ; carriage return
LF   = %x0A          ; linefeed
```

The `HTTP-message` grammar starts with `start-line` --- there is no provision for leading whitespace or empty lines before the start-line. Any CRLF sequences before the request-line are extra-grammatical; they do not appear in the ABNF.

### RFC evidence

**Quote 1 --- The robustness recommendation:**

> "In the interest of robustness, a server that is expecting to receive and parse a request-line SHOULD ignore at least one empty line (CRLF) received prior to the request-line." --- RFC 9112 Section 2.2

The keyword is SHOULD (RFC 2119): the server is recommended to ignore leading CRLFs but is not required to. The phrase "at least one" indicates that ignoring multiple leading CRLFs is also within scope of the recommendation.

**Quote 2 --- The whitespace-before-header prohibition (by contrast):**

> "A sender MUST NOT send whitespace between the start-line and the first header field." --- RFC 9112 Section 2.2

> "A recipient that receives whitespace between the start-line and the first header field MUST either reject the message as invalid or consume each whitespace-preceded line without further processing." --- RFC 9112 Section 2.2

These two sentences are relevant by contrast. The RFC is strict about whitespace **after** the start-line (MUST reject or consume) but lenient about empty lines **before** the start-line (SHOULD ignore). This asymmetry is deliberate: leading CRLFs on persistent connections are a known artifact, while whitespace after the start-line is an attack vector for response splitting.

**Quote 3 --- The smuggling context:**

> "Lenient parsing can result in request smuggling security vulnerabilities if there are multiple recipients of the message and each has its own unique interpretation of robustness." --- RFC 9112 Section 3

Even though the RFC recommends tolerance for leading CRLFs, the broader security context warns that any lenient parsing can create inconsistencies. If one parser in a chain ignores leading CRLFs and another treats them as the start of an empty request, the resulting disagreement could be exploitable --- though this is a lower-risk scenario compared to bare LF or bare CR.

### Chain of reasoning

1. **The payload:** The test sends `\r\nGET / HTTP/1.1\r\nHost: localhost:8080\r\n\r\n`. One CRLF precedes the actual request-line.
2. **The ABNF mismatch:** The `HTTP-message` grammar starts with `start-line`. Leading CRLFs are not part of the grammar, so a strict parser would not expect them.
3. **The SHOULD recommendation:** RFC 9112 Section 2.2 says the server SHOULD ignore "at least one empty line (CRLF) received prior to the request-line." This payload has exactly one leading CRLF, the case the recommendation covers.
4. **Why tolerance exists:** On persistent (keep-alive) connections, extra bytes after a previous response can manifest as leading CRLFs before the next request. The RFC accounts for this real-world artifact with the SHOULD recommendation.
5. **Why rejection is also valid:** SHOULD is not MUST. A server that rejects with `400` is non-conforming to the recommendation but not violating a requirement. Some security-focused servers may reject to avoid any ambiguity about message boundaries.
6. **Conclusion:** Ignoring the empty line and processing the request (`2xx`) is the recommended behavior. Rejecting with `400` is an acceptable deviation. Neither is a failure.

### Scored / Unscored justification

This test is scored at the SHOULD level.

- **Pass** for `2xx`: the server ignored the empty line, which is what RFC 9112 §2.2 recommends.
- **Warn** for `400` or connection close: SHOULD is not MUST, so rejecting is a deviation from the recommendation rather than a violation.
- **Fail** for any other status, or when the server sends nothing and keeps the connection open: the request is complete, so waiting answers nothing.

## Sources

- [RFC 9112 Section 2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
