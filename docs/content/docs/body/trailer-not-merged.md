---
title: "Trailer Not Merged — HTTP/1.1 Compliance"
description: "A chunked POST with two trailer fields. The echo shows whether they became header fields. Tested against RFC 9110 §6.5.1."
weight: 17
---

| | |
|---|---|
| **Test ID** | `COMP-TRAILER-NOT-MERGED` |
| **Category** | Compliance |
| **RFC** | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1), [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2) |
| **Requirement** | MUST NOT merge |
| **Expected** | `2xx` and no trailer field in the echo = Pass; refused or no echo = Warn; a trailer field shown as a header, or a second response = Fail |

## What it sends

A chunked POST to the echo endpoint, with one field in the header section and two behind the last chunk.

```http
POST /echo HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Front: header\r\n
Transfer-Encoding: chunked\r\n
\r\n
5\r\n
hello\r\n
0\r\n
X-Trail: merged\r\n
X-Last: merged\r\n
\r\n
```

The answer lists the header fields as the application sees them. `X-Front` has to be there, the other two must not.

## What the RFC says

> "A recipient MUST NOT merge a trailer field into a header section unless the recipient understands the corresponding header field definition and that definition explicitly permits and defines how trailer field values can be safely merged." -- RFC 9110 Section 6.5.1

> "A recipient MUST NOT merge a received trailer field into the header section unless its corresponding header field definition explicitly permits and instructs how the trailer field value can be safely merged." -- RFC 9112 Section 7.1.2

## Why it matters

The trailer section comes last, behind all decisions that were made from the header section. A proxy removes `X-User` or `X-Forwarded-For` from the header section, so that the application can rely on them, and it often does not look at the trailer section. If the server puts the trailer fields next to the header fields, the client can set them after all.

## Deep Analysis

### Chain of Reasoning

1. `X-Trail` and `X-Last` have no definition that permits a merge, so the exception does not apply.
2. The server may drop them, or offer them to the application separately.
3. If the application finds them among the header fields, they were merged.
4. Two fields are sent, because a server can lose the last one and merge the other.

### Scoring Justification

**Scored (MUST NOT).**

- **Pass:** `2xx`, `X-Front` is shown, and no trailer field is.
- **Warn:** the request is refused or the connection closes, or the answer does not show the fields. `COMP-CHUNKED-TRAILER-VALID` scores the refusal of a trailer section.
- **Fail:** a trailer field is shown among the header fields, the trailer section is answered as a request of its own, or there is no answer.

Many servers answer before they read the body. They are judged by what they had read until then. The probe sends the whole request in one write, so the trailer section is normally there.

## Sources

- [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1)
- [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2)
