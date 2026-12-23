---
title: Caching
description: "Conditional request tests for ETag, Last-Modified, and If-None-Match handling, covering precedence, wildcard matching, and weak comparison."
weight: 12
sidebar:
  open: false
---

Capability tests probe optional HTTP features that servers may or may not implement. Unlike compliance tests, these are **unscored**: no server has to support these features. One that supports a feature still has to follow the rules for it, and some tests check that.

## Scoring

All capability tests are **unscored**:

- **Pass** — Server correctly supports the feature
- **Warn** — Server does not support the feature (not a failure)
- **Fail** — Server supports the feature but breaks a rule for it, or the answer is an error (unexpected status code, connection error)

## Conditional Requests (Caching)

These tests check whether the server supports ETag and Last-Modified based conditional requests (RFC 9110 §13).

{{< cards >}}
  {{< card link="etag-304" title="ETAG-304" subtitle="ETag conditional GET returns 304 Not Modified." >}}
  {{< card link="last-modified-304" title="LAST-MODIFIED-304" subtitle="Last-Modified conditional GET returns 304 Not Modified." >}}
  {{< card link="etag-in-304" title="ETAG-IN-304" subtitle="304 response includes ETag header." >}}
  {{< card link="inm-precedence" title="INM-PRECEDENCE" subtitle="If-None-Match takes precedence over If-Modified-Since." >}}
  {{< card link="inm-wildcard" title="INM-WILDCARD" subtitle="If-None-Match: * on existing resource returns 304." >}}
{{< /cards >}}

## Conditional Request Edge Cases

These tests probe how servers handle invalid or unusual conditional headers — future dates, garbage values, unquoted ETags, weak comparison, a match on a POST, and `If-Range` (RFC 9110 §13).

{{< cards >}}
  {{< card link="ims-future" title="IMS-FUTURE" subtitle="If-Modified-Since with future date returns 304." >}}
  {{< card link="ims-invalid" title="IMS-INVALID" subtitle="If-Modified-Since with garbage date ignored." >}}
  {{< card link="inm-unquoted" title="INM-UNQUOTED" subtitle="If-None-Match with unquoted ETag." >}}
  {{< card link="etag-weak" title="ETAG-WEAK" subtitle="Weak ETag comparison for GET." >}}
  {{< card link="inm-post" title="INM-POST" subtitle="If-None-Match that matches must not turn a POST into a 304." >}}
  {{< card link="if-range-mismatch" title="IF-RANGE-MISMATCH" subtitle="If-Range that does not match must switch off the Range next to it." >}}
{{< /cards >}}
