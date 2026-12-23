---
title: Cookie Handling
sidebar:
  open: false
---

These tests send `Cookie` fields that are valid, malformed or very large, and check what arrives: the raw field at `/echo`, and at `/cookie` the values that the framework's own parser reads. RFC 6265 defines cookies. No test is scored, because parsing them is up to the framework.

## Tests

{{< cards >}}
  {{< card link="echo" title="ECHO" subtitle="A simple Cookie field, as the application gets it." >}}
  {{< card link="multi-header" title="MULTI-HEADER" subtitle="Two Cookie fields. RFC 6265 forbids clients to send them." >}}
  {{< card link="empty" title="EMPTY" subtitle="Cookie field with an empty value." >}}
  {{< card link="malformed" title="MALFORMED" subtitle="Cookie field ===;;; without a name or a value." >}}
  {{< card link="many-pairs" title="MANY-PAIRS" subtitle="1000 cookies in one field." >}}
  {{< card link="oversized" title="OVERSIZED" subtitle="Cookie field of 64 KB." >}}
  {{< card link="control-chars" title="CONTROL-CHARS" subtitle="Control characters (0x01-0x03) in a cookie value." >}}
  {{< card link="null" title="NUL" subtitle="NUL in a cookie value." >}}
  {{< card link="parsed-basic" title="PARSED-BASIC" subtitle="One cookie, read by the framework's parser." >}}
  {{< card link="parsed-multi" title="PARSED-MULTI" subtitle="Three cookies, read by the framework's parser." >}}
  {{< card link="parsed-empty-val" title="PARSED-EMPTY-VAL" subtitle="Cookie without a value, read by the framework's parser." >}}
  {{< card link="parsed-special" title="PARSED-SPECIAL" subtitle="Spaces and = in cookie values, read by the framework's parser." >}}
{{< /cards >}}
