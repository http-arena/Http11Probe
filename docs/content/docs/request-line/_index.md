---
title: Request Line
description: "Request-line parsing tests covering method casing, multiple spaces, missing targets, fragments, and HTTP version validation per RFC 9112 Section 3."
weight: 5
sidebar:
  open: false
---

The request-line is the first line of an HTTP request: `method SP request-target SP HTTP-version CRLF`. RFC 9112 Section 3 defines its grammar strictly. Malformed request-lines are a common vector for parser confusion.

## The Rule

> "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect with the request-target properly encoded." — RFC 9112 Section 3.2

Note this is a SHOULD, not a MUST: the RFC recommends 400 (or a 301 redirect) but does not mandate it. Http11Probe also counts closing the connection as a rejection.

## Tests

{{< cards >}}
  {{< card link="multi-sp-request-line" title="MULTI-SP-REQUEST-LINE" subtitle="Multiple spaces between method, target, and version." >}}
  {{< card link="missing-target" title="MISSING-TARGET" subtitle="Request-line with no request-target." >}}
  {{< card link="fragment-in-target" title="FRAGMENT-IN-TARGET" subtitle="Fragment identifier (#) in request-target." >}}
  {{< card link="invalid-version" title="INVALID-VERSION" subtitle="Unrecognized HTTP version string." >}}
  {{< card link="http09-request" title="HTTP09-REQUEST" subtitle="HTTP/0.9 style request with no version." >}}
  {{< card link="asterisk-with-get" title="ASTERISK-WITH-GET" subtitle="Asterisk-form (*) with non-OPTIONS method." >}}
  {{< card link="options-star" title="OPTIONS-STAR" subtitle="OPTIONS * — valid asterisk-form request." >}}
  {{< card link="unknown-te-501" title="UNKNOWN-TE-501" subtitle="Unknown Transfer-Encoding without CL." >}}
  {{< card link="te-gzip-chunked" title="TE-GZIP-CHUNKED" subtitle="Transfer-Encoding: gzip, chunked. A server without gzip SHOULD answer 501." >}}
  {{< card link="method-connect" title="METHOD-CONNECT" subtitle="CONNECT to an origin server. A refusal passes; a 2xx must not carry Content-Length or Transfer-Encoding." >}}
  {{< card link="head-no-body" title="HEAD-NO-BODY" subtitle="HEAD response must not contain a message body." >}}
  {{< card link="head-error-no-body" title="HEAD-ERROR-NO-BODY" subtitle="An error response to HEAD must not contain a body." >}}
  {{< card link="unknown-method" title="UNKNOWN-METHOD" subtitle="Unrecognized method should be rejected with 501 or 405." >}}
  {{< card link="options-allow" title="OPTIONS-ALLOW" subtitle="OPTIONS response should include Allow header." >}}
  {{< card link="405-allow" title="405-ALLOW" subtitle="A 405 response must have an Allow header." >}}
  {{< card link="absolute-form" title="ABSOLUTE-FORM" subtitle="Absolute-form request-target (http://host/). MUST be accepted." >}}
  {{< card link="absolute-form-scheme-case" title="ABSOLUTE-FORM-SCHEME-CASE" subtitle="Absolute-form request-target with the scheme in uppercase. Servers MUST accept it." >}}
  {{< card link="absolute-form-empty-host" title="ABSOLUTE-FORM-EMPTY-HOST" subtitle="Absolute-form request-target without a host. MUST be rejected, unless a configured default applies." >}}
  {{< card link="bare-cr-in-target" title="BARE-CR-IN-TARGET" subtitle="Bare CR in the middle of the request-target. MUST be rejected or replaced with SP." >}}
{{< /cards >}}

### Unscored

{{< cards >}}
  {{< card link="method-case" title="METHOD-CASE" subtitle="Lowercase method 'get'. Methods are case-sensitive." >}}
  {{< card link="method-trace" title="METHOD-TRACE" subtitle="TRACE request — should be disabled in production." >}}
{{< /cards >}}
