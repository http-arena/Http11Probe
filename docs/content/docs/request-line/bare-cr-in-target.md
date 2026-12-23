---
title: "Bare CR In Target — HTTP/1.1 Compliance"
description: "A request-target with a CR in the middle that no LF follows. Tested against RFC 9112 §2.2."
weight: 36
---

| | |
|---|---|
| **Test ID** | `COMP-BARE-CR-IN-TARGET` |
| **Category** | Compliance |
| **Type** | Sequence (2 steps) |
| **RFC** | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2), [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) |
| **Requirement** | MUST reject, or replace the CR with SP |
| **Expected** | `400` or `301` = Pass; any other refusal, or no telling = Warn; CR deleted, or kept where a space is refused = Fail |

## What it does

### Step 1: control, a space in the middle of the path

```http
GET /ec ho HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
\r\n
```

### Step 2: a CR in its place and no LF behind it, on a new connection

```http
GET /ec\rho HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: echo-marker-5f1c\r\n
\r\n
```

The server has `/echo`, which copies the request headers into its answer. The marker comes back only if the server deleted the CR and took the rest for the path `/echo`.

## What the RFC says

> "A recipient of such a bare CR MUST consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." -- RFC 9112 Section 2.2

> "Recipients of an invalid request-line SHOULD respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded. A recipient SHOULD NOT attempt to autocorrect and then process the request without a redirect, since the invalid request-line might be deliberately crafted to bypass security filters along the request chain." -- RFC 9112 Section 3.2

## Why it matters

A filter in front that looks for the path `/admin` does not find it in `/ad<CR>min`. If the server behind it deletes the CR, the filter is bypassed.

## Deep Analysis

### Chain of Reasoning

1. The CR is not followed by LF, so it is a bare CR, and the request-line contains it.
2. The server MUST take the request-line as invalid, or replace the CR with SP. To delete it is neither, and to keep it as a part of the path is neither.
3. With SP in its place the request-line is that of step 1. It is invalid too, so the recommended answers are the same: `400`, or a `301` with the encoded target.
4. A server that replaces the CR therefore treats both steps alike. If it refuses the space and accepts the CR, it has kept the CR.
5. A server that goes on with the SP can also come to `404` (no such path) or `505` (it takes `ho` for the version). These answers fit the rule, though not the recommendation.

### Scoring Justification

**Scored (MUST).**

- **Pass:** `400` or `301`.
- **Warn:** any other `3xx` or `4xx`, `501`, `505`, or a close without an answer. Also `404` or a `2xx` that does not come from `/echo`, if the server accepts the space in step 1 as well: then the answer does not show whether the CR was replaced or kept.
- **Fail:** `2xx` from `/echo` (the CR was deleted), `404` or `2xx` although step 1 was refused (the CR was kept), another `5xx`, or no answer.

## Sources

- [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2)
- [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2)
