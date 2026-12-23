---
title: "If-None-Match Wildcard — Caching"
description: "This is a sequence test — it uses the wildcard * value in If-None-Match to test whether the server recognizes that any current representation matches. Tested against RFC 9110 §13.1.2."
weight: 14
---

| | |
|---|---|
| **Test ID** | `CAP-INM-WILDCARD` |
| **Category** | Capabilities |
| **Type** | Sequence (3 steps) |
| **Scored** | No |
| **RFC** | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) |
| **RFC Level** | MUST |
| **Expected** | `304` |

## What it does

This is a **sequence test** — it first checks that the server evaluates `If-None-Match` at all, and then sends the wildcard `*`, which matches any current representation.

### Step 1: Initial GET (confirm 2xx)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
\r\n
```

Verifies the resource exists and returns a success response.

### Step 2: Control (If-None-Match alone)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: {ETag from step 1}\r\n
\r\n
```

A `304` shows that the server evaluates `If-None-Match`. Only then does step 3 say anything about how it does that. If step 1 had no `ETag`, this step sends the wildcard already.

### Step 3: Conditional GET (If-None-Match: *)

```http
GET / HTTP/1.1\r\n
Host: localhost:8080\r\n
If-None-Match: *\r\n
\r\n
```

The wildcard `*` means "match any entity-tag". Since step 1 confirmed the resource exists, the server should return `304 Not Modified`.

## What the RFC says

> "If the field value is '*', the condition is false if the origin server has a current representation for the target resource." — RFC 9110 §13.1.2

> "An origin server that evaluates an If-None-Match condition MUST NOT perform the requested method if the condition evaluates to false; instead, the origin server MUST respond with either a) the 304 (Not Modified) status code if the request method is GET or HEAD or b) the 412 (Precondition Failed) status code for all other request methods." — RFC 9110 §13.1.2

In other words, `If-None-Match: *` means "give me the resource only if it doesn't exist". Since it does exist, the condition is false, and the server should return `304`.

## Why it matters

The wildcard `If-None-Match` is primarily used for preventing the "lost update" problem in PUT requests (only create if absent). For GET, it's a useful test of whether the server has a standards-compliant conditional request implementation beyond simple ETag string matching.

## Verdicts

- **Pass** — Steps 2 and 3 both return `304 Not Modified`
- **Warn** — Step 2 returns `2xx`: the server does not evaluate `If-None-Match` at all. Also when the connection closes before the last step
- **Fail** — Step 2 returns `304` and step 3 does not: the server evaluates entity tags, but not the wildcard. Also any other status in step 2

## Sources

- [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2)
