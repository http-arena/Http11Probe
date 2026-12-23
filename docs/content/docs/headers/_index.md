---
title: Header Syntax
description: "HTTP header field syntax tests covering obs-fold, space before colon, empty names, invalid characters, and missing colons per RFC 9112 Section 5."
weight: 6
sidebar:
  open: false
---

HTTP header fields follow a strict grammar: `field-name ":" OWS field-value OWS`. RFC 9112 Section 5 and RFC 9110 Section 5.6.2 define what constitutes a valid header. Violations can lead to parser disagreements and smuggling.

## Key Rules

**Space before colon** — the only header syntax violation with an explicit MUST-400:

> "A server **MUST** reject, with a response status code of 400 (Bad Request), any received request message that contains whitespace between a header field name and colon." — RFC 9112 Section 5

**Obs-fold** (line folding with leading whitespace):

> "A server that receives an obs-fold in a request message that is not within a message/http container **MUST** either reject the message by sending a 400 (Bad Request)... or replace each received obs-fold with one or more SP octets prior to interpreting the field value." — RFC 9112 Section 5.2

**Field name** must be a `token` = `1*tchar`, meaning at least one valid token character. Empty names, non-ASCII bytes, and special characters are all violations.

## Tests

{{< cards >}}
  {{< card link="sp-before-colon" title="SP-BEFORE-COLON" subtitle="Space between field name and colon. MUST reject with 400." >}}
  {{< card link="obs-fold" title="OBS-FOLD" subtitle="Obsolete line folding. MUST reject with 400 or replace with SP." >}}
  {{< card link="empty-header-name" title="EMPTY-HEADER-NAME" subtitle="Leading colon with no field name." >}}
  {{< card link="invalid-header-name" title="INVALID-HEADER-NAME" subtitle="Non-token characters in field name." >}}
  {{< card link="header-no-colon" title="HEADER-NO-COLON" subtitle="Header line with no colon separator." >}}
  {{< card link="whitespace-before-headers" title="WHITESPACE-BEFORE-HEADERS" subtitle="Whitespace before the first header line." >}}
  {{< card link="expect-unknown" title="EXPECT-UNKNOWN" subtitle="Unknown Expect value. Should respond with 417." >}}
  {{< card link="expect-case" title="EXPECT-CASE" subtitle="Expect: 100-Continue with a capital C. The value is case-insensitive." >}}
  {{< card link="date-header" title="DATE-HEADER" subtitle="Origin server must include Date header in responses." >}}
  {{< card link="no-1xx-http10" title="NO-1XX-HTTP10" subtitle="Server must not send 1xx to HTTP/1.0 client." >}}
  {{< card link="content-type-presence" title="CONTENT-TYPE" subtitle="Response with content should include Content-Type." >}}
  {{< card link="obs-fold-echo" title="OBS-FOLD-ECHO" subtitle="Obs-fold sent to /echo: MUST be rejected with 400 or unfolded with SP." >}}
  {{< card link="whitespace-before-headers-echo" title="WHITESPACE-BEFORE-HEADERS-ECHO" subtitle="Whitespace-preceded line sent to /echo: MUST be rejected or ignored, never processed." >}}
  {{< card link="nul-in-value-echo" title="NUL-IN-VALUE-ECHO" subtitle="NUL in a field value: MUST be rejected or replaced with SP." >}}
  {{< card link="bare-cr-in-value-echo" title="BARE-CR-IN-VALUE-ECHO" subtitle="Bare CR in a field value: MUST be rejected or replaced with SP." >}}
  {{< card link="http10-no-chunked-response" title="HTTP10-NO-CHUNKED-RESPONSE" subtitle="No Transfer-Encoding in a response to an HTTP/1.0 request." >}}
  {{< card link="connection-close-pipelined" title="CONNECTION-CLOSE-PIPELINED" subtitle="No request processed after one carrying Connection: close." >}}
  {{< card link="expect-100-no-wait" title="EXPECT-100-NO-WAIT" subtitle="Expect: 100-continue answered without waiting for the body." >}}
  {{< card link="empty-value-echo" title="EMPTY-VALUE-ECHO" subtitle="A field with an empty value must not swallow the field line behind it (seen in the echo)." >}}
  {{< card link="repeated-field-echo" title="REPEATED-FIELD-ECHO" subtitle="Both lines of a repeated list field must reach the application (seen in the echo)." >}}
  {{< card link="ows-trim-echo" title="OWS-TRIM-ECHO" subtitle="Spaces and tabs around a field value do not belong to the value (seen in the echo)." >}}
  {{< card link="connection-close-list" title="CONNECTION-CLOSE-LIST" subtitle="Connection: TE, close. The option also counts when it is one of several." >}}
  {{< card link="pipeline-bad-second" title="PIPELINE-BAD-SECOND" subtitle="A valid POST with garbage behind it must get its own answer first." >}}
  {{< card link="date-on-400" title="DATE-ON-400" subtitle="A 4xx response must have a Date header, too." >}}
  {{< card link="ius-no-date" title="IUS-NO-DATE" subtitle="If-Unmodified-Since must be ignored for a resource without a modification date." >}}
  {{< card link="upgrade-h2c-http10" title="UPGRADE-H2C-HTTP10" subtitle="An HTTP/1.0 request that offers h2c. The Upgrade field must be ignored." >}}
  {{< card link="upgrade-pipeline" title="UPGRADE-PIPELINE" subtitle="A request pipelined behind an ignored Upgrade offer must still be answered." >}}
  {{< card link="connection-close" title="CONNECTION-CLOSE" subtitle="Connection: close. The server must close after its answer." >}}
  {{< card link="duplicate-ct" title="DUPLICATE-CT" subtitle="Two Content-Type fields with different values." >}}
  {{< card link="http10-default-close" title="HTTP10-DEFAULT-CLOSE" subtitle="HTTP/1.0 without keep-alive. The server should close after its answer." >}}
{{< /cards >}}

### Unscored

{{< cards >}}
  {{< card link="accept-nonsense" title="ACCEPT-NONSENSE" subtitle="Accept with a media type that does not exist." >}}
  {{< card link="date-format" title="DATE-FORMAT" subtitle="Date must use the IMF-fixdate format." >}}
{{< /cards >}}
