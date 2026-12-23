---
title: "CL Tab Before Value — Malformed Input"
description: "Content-Length:\\t5 — a Content-Length header where a horizontal tab character separates the colon from the value, instead of a space. Tested against RFC 9110 Section 5.5."
weight: 20
---

| | |
|---|---|
| **Test ID** | `MAL-CL-TAB-BEFORE-VALUE` |
| **Category** | Malformed Input |
| **RFC** | [RFC 9110 Section 5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) |
| **Requirement** | MUST parse the value (it is valid) |
| **Expected** | `2xx` that echoes `hello` |

## What it sends

`Content-Length:\t5` — a Content-Length header where a horizontal tab character separates the colon from the value, instead of a space.

```http
POST / HTTP/1.1\r\n
Host: localhost:8080\r\n
Content-Length:\t5\r\n
\r\n
hello
```

A horizontal tab character (`\t` / `0x09`) separates the colon from the value instead of a space.


## What the RFC says

The field-line grammar explicitly includes optional whitespace between the colon and value:

> `field-line = field-name ":" OWS field-value OWS` — RFC 9112 Section 5

And OWS permits both spaces and horizontal tabs:

> `OWS = *( SP / HTAB )` — RFC 9110 Section 5.6.3

A tab character between the colon and value is technically valid per these grammars.

## Pass/Fail explanation

- **Pass:** `2xx`. The server left out the tab and read `Content-Length: 5`.
- **Fail:** a refusal. The request is valid, and a client that sends it gets an error it did nothing to deserve.

## Why it matters

While tabs are valid OWS, they are rarely used in practice. Some parsers may not handle tab characters correctly -- for example, treating the tab as part of the value rather than whitespace, resulting in a failed integer parse or a different numeric interpretation. This edge case tests parser robustness.

## Deep Analysis

### ABNF context

The field-line grammar explicitly permits HTAB in OWS:

```
field-line = field-name ":" OWS field-value OWS
OWS        = *( SP / HTAB )
RWS        = 1*( SP / HTAB )
BWS        = OWS
```

After the colon, OWS consumes the tab character (`0x09`). The remaining field-value is `5`, which matches `Content-Length = 1*DIGIT`. The request `Content-Length:\t5` is **grammatically valid** per the combined ABNF of RFC 9112 Section 5 and RFC 9110 Section 5.6.3.

### RFC evidence

> "field-line = field-name ':' OWS field-value OWS" -- RFC 9112 Section 5

> "OWS = *( SP / HTAB )" -- RFC 9110 Section 5.6.3

> "Content-Length = 1*DIGIT" -- RFC 9110 Section 8.6

> "No whitespace is allowed between the field name and colon." -- RFC 9112 Section 5

The last quote is relevant context: the RFC is strict about whitespace *before* the colon but explicitly permissive *after* it via OWS. The tab character is part of OWS and therefore valid in this position.

### Chain of reasoning

1. The server receives `Content-Length:\t5\r\n`.
2. It parses the field-name (`Content-Length`), verifies no whitespace before the colon (correct), then reads OWS after the colon.
3. The OWS production matches the HTAB character (`0x09`).
4. The remaining field-value is `5`, which matches `1*DIGIT`.
5. The Content-Length value is correctly parsed as 5.
6. The server should read 5 bytes of body (`hello`) and respond with 2xx.
7. A server that rejects this request did not exclude the whitespace before evaluating the value, which RFC 9110 Section 5.5 requires.

### Security implications

- **Parser divergence on whitespace handling**: Some parsers may only strip SP (`0x20`) before the value, not HTAB (`0x09`). Such a parser would attempt to parse `\t5` as the Content-Length value, either failing (rejecting the request) or producing an unexpected numeric result.
- **Content-Length misinterpretation**: If one parser treats `\t5` as an invalid integer (rejecting or defaulting to 0) while another correctly strips the tab and reads `5`, the two systems disagree on body length. This disagreement between a proxy and a backend is a request smuggling primitive.
- **Character encoding confusion**: In some environments, HTAB may be converted to spaces or multiple spaces during processing. If the tab is converted to, say, 8 spaces before numeric parsing, the value becomes `        5`, which is still `5` after stripping -- but the intermediate representation may cause issues in parsers that do not expect leading whitespace in numeric fields.
- **Evasion of WAF rules**: Web Application Firewalls that inspect Content-Length values may not account for HTAB as a separator, potentially allowing an attacker to bypass Content-Length-based filtering or validation rules.

### Scoring

The value is valid. `field-line = field-name ":" OWS field-value OWS`, and RFC 9110 §5.5 is explicit: "A field value does not include leading or trailing whitespace. When a specific version of HTTP allows such whitespace to appear in a message, a field parsing implementation MUST exclude such whitespace prior to evaluating the field value."

- **Pass:** `2xx` with the body `hello` echoed. The server excluded the whitespace and read `Content-Length: 5` (HTAB is OWS).
- **Fail:** everything else, including `400` and a close. The request is valid, so there is nothing to refuse, and a `2xx` that does not echo `hello` read another length out of the field.

## Sources

- [RFC 9112 Section 5](https://www.rfc-editor.org/rfc/rfc9112#section-5) — field-line grammar with OWS
- [RFC 9110 Section 5.6.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.3) — OWS = *( SP / HTAB )
