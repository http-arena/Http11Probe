---
title: "URL Overlong UTF-8 — Malformed Input"
description: "A GET request whose path hides a percent-encoded overlong UTF-8 slash (%C0%AF) after a dot segment: /x/..%C0%AFecho. Part of Http11Probe's malformed input robustness suite."
weight: 22
---

| | |
|---|---|
| **Test ID** | `MAL-URL-OVERLONG-UTF8` |
| **Category** | Malformed Input |
| **Expected** | `4xx` or close = Pass; static `2xx` or `3xx` = Warn; reaching `/echo` = Fail |

## What it sends

A GET request whose path contains `%C0%AF`, the percent-encoded overlong UTF-8 form of `/`, right after a dot segment. A marker header shows whether the request reached the echo handler.

```http
GET /x/..%C0%AFecho HTTP/1.1\r\n
Host: localhost:8080\r\n
X-Probe-Marker: overlong-c0af-7d1e\r\n
\r\n
```

`0xC0 0xAF` uses the two-byte pattern `110xxxxx 10xxxxxx` to carry the value `0x2F`, which is `/`. A decoder that accepts it turns `/x/..%C0%AFecho` into `/x/../echo`; removing the dot segment then gives `/echo`. A server that answers with the echo (the marker in the body) decoded the overlong sequence and let it act as a path separator.

The test used to send the two raw octets `0xC0 0xAF`. Those are not valid in a request-target at all, so that payload measured the same thing as `MAL-NON-ASCII-URL` (39 of 42 servers got the same verdict on both). CVE-2000-0884 was about the percent-encoded form, which is valid URI syntax, so this payload tests the decoding itself ([#110](https://github.com/http-arena/Http11Probe/issues/110)).

## What the RFC says

Percent-encoded octets are valid in a path segment:

> `pchar = unreserved / pct-encoded / sub-delims / ":" / "@"` — RFC 3986 Section 3.3

What a server must not do is decode an overlong sequence into the character it imitates:

> "Implementations of the decoding algorithm above MUST protect against decoding invalid sequences." — RFC 3629 Section 3

`0xC0 0xAF` is an overlong encoding of `U+002F` (forward slash), which must be encoded as the single byte `0x2F`.

## Why it matters

Overlong UTF-8 sequences encode characters using more bytes than necessary. If a server decodes `0xC0 0xAF` as `/` during path resolution, it can bypass path traversal filters (e.g., `..%c0%af..` becomes `../../`). This was the basis of the infamous IIS Unicode directory traversal exploit (CVE-2000-0884).

## Deep Analysis

### Relevant ABNF

```
request-line   = method SP request-target SP HTTP-version
origin-form    = absolute-path [ "?" query ]
segment        = *pchar
pchar          = unreserved / pct-encoded / sub-delims / ":" / "@"
unreserved     = ALPHA / DIGIT / "-" / "." / "_" / "~"
```

### RFC Evidence

> `pchar = unreserved / pct-encoded / sub-delims / ":" / "@"`
> -- RFC 3986 Section 3.3

> "Implementations of the decoding algorithm above MUST protect against decoding invalid sequences."
> -- RFC 3629 Section 3

> "The security threat is very real. [...] a widespread virus attacking Web servers in 2001 relied on the mishandling of overlong UTF-8 sequences to compromise vulnerable systems."
> -- RFC 3629 Section 10

### Chain of Reasoning

1. **The request-target is syntactically valid.** `%C0` and `%AF` are `pct-encoded`, so `/x/..%C0%AFecho` matches the `segment = *pchar` grammar. A server may accept the request.
2. **The decoded octets are an overlong encoding of `/`.** In UTF-8, `U+002F` is the single byte `0x2F`. The two-byte form `0xC0 0xAF` is not shortest form, so it is invalid UTF-8.
3. **Decoding it as `/` is the vulnerability.** RFC 3629 Section 3 requires decoders to "protect against decoding invalid sequences". A server that decodes `%C0%AF` to `/` and then resolves `..` reaches a path the request never named: `/echo` here, files outside the web root in CVE-2000-0884.
4. **The marker makes the outcome visible.** Only the echo handler copies request headers into the body, so the marker appears only if the traversal resolved to `/echo`.

### Scoring

- **Pass:** a `4xx` (the path was refused, or did not resolve to `/echo`), or the connection is closed.
- **Warn:** a `2xx` without the marker (a static or catch-all response, so the decoding cannot be seen), or a `3xx`.
- **Fail:** a `2xx` with the marker (the overlong sequence was decoded into a path separator), or any other status.

## Sources

- [RFC 3986 Section 3.3](https://www.rfc-editor.org/rfc/rfc3986#section-3.3) — URI path and pchar grammar
- [RFC 3629 Section 3](https://www.rfc-editor.org/rfc/rfc3629#section-3) — UTF-8 decoding requirements
- [RFC 3629 Section 10](https://www.rfc-editor.org/rfc/rfc3629#section-10) — UTF-8 security considerations
- [CVE-2000-0884](https://nvd.nist.gov/vuln/detail/CVE-2000-0884) — IIS Unicode directory traversal
