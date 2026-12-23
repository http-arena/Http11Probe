---
title: Host Header
description: "Host header validation tests for missing, duplicate, and malformed values — the only case where RFC 9112 explicitly mandates a 400 response."
weight: 7
sidebar:
  open: false
---

The Host header is the only header where RFC 9112 **explicitly mandates a 400 response** for violations. This makes the Host header tests the strictest in the entire suite — close or timeout is NOT acceptable.

## The Rule

> "A server **MUST** respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." — RFC 9112 Section 3.2

This single sentence covers three violations:
1. Missing Host header
2. More than one Host header line (duplicate)
3. Host header with an invalid field value

An **empty** Host value is none of these. RFC 9112 §3.2 requires a client to send an empty Host when the target URI has no authority (HTTP over a UNIX socket, for example). For an origin-form request the server SHOULD reject it unless a configured default authority applies (RFC 9112 §3.3). For an absolute-form request the target carries the authority and the server MUST ignore Host (RFC 9112 §3.2.2).

## Tests

{{< cards >}}
  {{< card link="missing-host" title="MISSING-HOST" subtitle="No Host header present. MUST respond with 400." >}}
  {{< card link="duplicate-host" title="DUPLICATE-HOST" subtitle="Two Host headers with different values. MUST respond with 400." >}}
  {{< card link="duplicate-host-same" title="DUPLICATE-HOST-SAME" subtitle="Two Host headers with identical values. MUST respond with 400." >}}
  {{< card link="host-with-userinfo" title="HOST-WITH-USERINFO" subtitle="Host header with userinfo (user@host). Invalid field value." >}}
  {{< card link="host-with-path" title="HOST-WITH-PATH" subtitle="Host header with path component. Invalid field value." >}}
  {{< card link="host-ipv6" title="HOST-IPV6" subtitle="Host with an IPv6 address in square brackets. Valid, so it must be accepted." >}}
  {{< card link="host-underscore" title="HOST-UNDERSCORE" subtitle="Host name with an underscore. Allowed by URI syntax, not by the rules for DNS host names." >}}
  {{< card link="host-invalid-port" title="HOST-INVALID-PORT" subtitle="Host with a port that is not a number. Invalid field value. MUST respond with 400." >}}
  {{< card link="host-empty-value" title="HOST-EMPTY-VALUE" subtitle="Empty Host on an origin-form request: no authority. SHOULD reject unless a configured default applies." >}}
  {{< card link="host-empty-absolute-form" title="HOST-EMPTY-ABSOLUTE-FORM" subtitle="Empty Host with an absolute-form target: use the target's authority and ignore Host." >}}
{{< /cards >}}

### Unscored

{{< cards >}}
  {{< card link="http10-no-host" title="HTTP10-NO-HOST" subtitle="HTTP/1.0 request without Host. The MUST-400 rule covers HTTP/1.1 only." >}}
{{< /cards >}}
