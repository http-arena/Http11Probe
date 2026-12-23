---
title: "RFC Requirement Dashboard"
description: "Complete RFC 2119 requirement-level analysis for all 261 Http11Probe tests"
weight: 2
breadcrumbs: false
---

This dashboard classifies every Http11Probe test by its [RFC 2119](https://www.rfc-editor.org/rfc/rfc2119) requirement level (**MUST**, **SHOULD**, **MAY**, **"ought to"**), with the RFC quote that proves it. Quotes are exact, except that references in brackets and a lead-in such as "Therefore" can be missing. Tests are grouped by requirement level, then by suite.

## Summary

| Requirement Level | Count | Meaning (RFC 2119) |
|---|---|---|
| **MUST** | 127 | Absolute requirement — no compliant implementation may deviate |
| **SHOULD** | 43 | Recommended — valid exceptions exist but must be understood |
| **MAY** | 9 | Truly optional — either behavior is fully compliant |
| **"ought to"** | 1 | Weaker than SHOULD — recommended but not normative |
| **Unscored** | 55 | Informational — no pass/fail judgement |
| **N/A** | 26 | Best-practice / no single RFC verb applies |

**Total: 261 tests**

---

## MUST-Level Requirements (127 tests)

These tests enforce absolute RFC requirements. A compliant server has no discretion — it **MUST** behave as specified.

### MUST — Reject with 400 (No Alternatives)

These are the strictest tests: the RFC mandates exactly `400 (Bad Request)`. Connection close alone does **not** satisfy the requirement.

| # | Test ID | Suite | RFC | RFC Quote |
|---|---------|-------|-----|-----------|
| 1 | `RFC9110-5.6.2-SP-BEFORE-COLON` | Compliance | [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1) | "A server **MUST** reject, with a response status code of 400 (Bad Request), any received request message that contains whitespace between a header field name and colon." |
| 2 | `RFC9112-5.1-OBS-FOLD` | Compliance | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) | "A server that receives an obs-fold in a request message that is not within a 'message/http' container **MUST** either reject the message by sending a 400 (Bad Request)... or replace each received obs-fold with one or more SP octets." Replacing with SP (2xx) = warn. |
| 3 | `RFC9112-7.1-MISSING-HOST` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request) status code to any HTTP/1.1 request message that lacks a Host header field and to any request message that contains more than one Host header field line or a Host header field with an invalid field value." |
| 4 | `RFC9110-5.4-DUPLICATE-HOST` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request) status code to any... request message that contains more than one Host header field line or a Host header field with an invalid field value." |
| 5 | `COMP-DUPLICATE-HOST-SAME` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request) status code to any... request message that contains more than one Host header field line..." (applies even when both values are identical) |
| 6 | `COMP-HOST-WITH-USERINFO` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request)... to any request message that contains... a Host header field with an invalid field value." (userinfo component is not valid in Host) |
| 7 | `COMP-HOST-WITH-PATH` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request)... to any request message that contains... a Host header field with an invalid field value." (path component is not valid in Host) |
| 8 | `SMUG-MULTIPLE-HOST-COMMA` | Smuggling | [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2) | "A server **MUST** respond with a 400 (Bad Request)... to any request message that contains... a Host header field with an invalid field value." Comma-separated values in Host are invalid. |
| 9 | `RFC9112-3-CR-ONLY-LINE-ENDING` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." |
| 10 | `COMP-HOST-INVALID-PORT` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A server **MUST** respond with a 400 (Bad Request)... to any request message that contains... a Host header field with an invalid field value." "port = *DIGIT" (RFC 3986 §3.2.3), so `localhost:abc` is invalid. |

### MUST — Reject (400 or Connection Close Acceptable)

The RFC requires rejection, but the mechanism (400 status or connection close) has some flexibility.

| # | Test ID | Suite | RFC | RFC Quote |
|---|---------|-------|-----|-----------|
| 11 | `COMP-WHITESPACE-BEFORE-HEADERS` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient that receives whitespace between the start-line and the first header field **MUST** either reject the message as invalid or consume each whitespace-preceded line without further processing." Consuming the line (2xx) = warn. |
| 12 | `COMP-HOST-EMPTY-ABSOLUTE-FORM` | Compliance | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) | "When an origin server receives a request with an absolute-form of request-target, the origin server **MUST** ignore the received Host header field (if any) and instead use the host information of the request-target." Empty Host with an absolute-form target: 2xx = pass, 400 = warn. |
| 13 | `RFC9112-6.1-CL-NON-NUMERIC` | Compliance | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If a message is received without Transfer-Encoding and with an invalid Content-Length header field, then the message framing is invalid and the recipient **MUST** treat it as an unrecoverable error... the server **MUST** respond with a 400 (Bad Request) status code and then close the connection." |
| 14 | `RFC9112-6.1-CL-PLUS-SIGN` | Compliance | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | Same as above — `Content-Length = 1*DIGIT`. A plus sign is not a DIGIT. **MUST** reject as invalid Content-Length. |
| 15 | `SMUG-DUPLICATE-CL` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "If a message is received without Transfer-Encoding and with an invalid Content-Length header field, then the message framing is invalid and the recipient **MUST** treat it as an unrecoverable error." Duplicate CL with different values = invalid. |
| 16 | `SMUG-CL-COMMA-DIFFERENT` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | Same as above — comma-separated Content-Length values that differ are invalid. **MUST** treat as unrecoverable error. |
| 17 | `SMUG-CL-NEGATIVE` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. A minus sign is not a DIGIT. Invalid Content-Length — **MUST** reject. |
| 18 | `SMUG-CL-NEGATIVE-ZERO` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. "-0" starts with a minus sign. Invalid Content-Length — **MUST** reject. |
| 19 | `SMUG-CL-UNDERSCORE` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. Underscore is not a DIGIT. Invalid Content-Length — **MUST** reject. |
| 20 | `SMUG-CL-OCTAL` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. "0o5" contains non-DIGIT characters. **MUST** reject. |
| 21 | `SMUG-CL-HEX-PREFIX` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. "0x5" contains 'x'. **MUST** reject. |
| 22 | `SMUG-CL-INTERNAL-SPACE` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. Space is not a DIGIT and not OWS within the value. **MUST** reject. |
| 23 | `SMUG-TE-SP-BEFORE-COLON` | Smuggling | [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1) | "A server **MUST** reject, with a response status code of 400 (Bad Request), any received request message that contains whitespace between a header field name and colon." (Same rule as SP-BEFORE-COLON, applied to Transfer-Encoding.) |
| 24 | `SMUG-TE-NOT-FINAL-CHUNKED` | Smuggling | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If a Transfer-Encoding header field is present in a request and the chunked transfer coding is not the final encoding, the message body length cannot be determined reliably; the server **MUST** respond with the 400 (Bad Request) status code and then close the connection." |
| 25 | `SMUG-TE-HTTP10` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "A server or client that receives an HTTP/1.0 message containing a Transfer-Encoding header field **MUST** treat the message as if the framing is faulty, even if a Content-Length is present, and close the connection after processing the message." Answering and then closing (2xx + close) = warn. |
| 26 | `SMUG-TE-EMPTY-VALUE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | `Transfer-Encoding = #transfer-coding`, `transfer-coding = token = 1*tchar`. An empty value does not match 1*tchar. **MUST** reject. |
| 27 | `SMUG-TE-DUPLICATE-HEADERS` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Two Transfer-Encoding headers with conflicting Content-Length creates ambiguous framing. The combined TE + CL violates "A sender **MUST NOT** send a Content-Length header field in any message that contains a Transfer-Encoding header field." **MUST** reject. |
| 28 | `SMUG-TE-IDENTITY` | Smuggling | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If a Transfer-Encoding header field is present in a request and the chunked transfer coding is not the final encoding... the server **MUST** respond with the 400 (Bad Request) status code and then close the connection." RFC 9112 defines no `identity` coding. |
| 29 | `SMUG-TE-VTAB` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | `transfer-coding = token = 1*tchar`. Vertical tab (0x0B) is not a tchar. The TE value is syntactically invalid — **MUST** reject. |
| 30 | `SMUG-TE-FORMFEED` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | `transfer-coding = token = 1*tchar`. Form feed (0x0C) is not a tchar. The TE value is syntactically invalid — **MUST** reject. |
| 31 | `SMUG-TE-NULL` | Smuggling | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "Field values containing CR, LF, or NUL characters are invalid and dangerous... a recipient of CR, LF, or NUL within a field value **MUST** either reject the message or replace each of those characters with SP before further processing." |
| 32 | `SMUG-BARE-CR-HEADER-VALUE` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." |
| 33 | `SMUG-TE-OBS-FOLD` | Smuggling | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) | "A server that receives an obs-fold in a request message... **MUST** either reject the message by sending a 400 (Bad Request)... or replace each received obs-fold with one or more SP octets." |
| 34 | `SMUG-CHUNK-EXT-CR` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." Bare CR in chunk extension is invalid. |
| 35 | `SMUG-CHUNK-BARE-CR-TERM` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP." Bare CR as line terminator is invalid — **MUST** reject. |
| 36 | `SMUG-TE-XCHUNKED` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Unknown TE with CL present: "Regardless, the server **MUST** close the connection after responding to such a request." Combined with §6.1: "A server that receives a request message with a transfer coding it does not understand **SHOULD** respond with 501." |
| 37 | `SMUG-CLTE-CONN-CLOSE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Sequence test: CL+TE combined, then follow-up GET on same socket. "The server **MUST** close the connection after responding to such a request." If follow-up receives a response, MUST-close violated. |
| 38 | `SMUG-TECL-CONN-CLOSE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Same as CLTE-CONN-CLOSE with TE before CL header order. **MUST** close connection. |
| 39 | `SMUG-CLTE-DESYNC` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Classic CL.TE desync: CL=6 with TE=chunked body `0\r\n\r\nX`. Poison byte after CL boundary confirms desync. **MUST** close connection. |
| 40 | `SMUG-CLTE-SMUGGLED-GET` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | CL.TE desync payload where the trailing bytes form a full `GET /` request. If the server returns multiple HTTP responses on one send, the embedded request was executed. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 41 | `SMUG-TECL-DESYNC` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Reverse TE.CL desync: TE=chunked terminates at `0\r\n\r\n` but CL=30. Extra bytes on wire confirm desync. **MUST** close connection. |
| 42 | `SMUG-OPTIONS-TE-OBS-FOLD` | Smuggling | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) | "A server that receives an obs-fold in a request message ... **MUST** either reject the message by sending a 400 (Bad Request) ... or replace each received obs-fold with one or more SP octets." |
| 43 | `SMUG-CHUNK-INVALID-SIZE-DESYNC` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Sequence test with invalid `+0` chunk-size plus poison byte. Since `chunk-size = 1*HEXDIG`, this framing error **MUST** be rejected to prevent desync. |
| 44 | `COMP-CONNECTION-CLOSE` | Compliance | [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6) | "A server that receives a 'close' connection option **MUST** initiate closure of the connection after it sends the final response to the request that contained the 'close' connection option." |
| 45 | `COMP-POST-CL-BODY` | Compliance | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) | "If a valid Content-Length header field is present without Transfer-Encoding, its decimal value defines the expected message body length in octets." Server **MUST** accept a well-formed POST with matching body. |
| 46 | `COMP-POST-CL-ZERO` | Compliance | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) | Content-Length: 0 is a valid 1*DIGIT value. Server **MUST** accept zero-length body. |
| 47 | `COMP-POST-NO-CL-NO-TE` | Compliance | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If this is a request message and none of the above are true, then the message body length is zero (no message body is present)." Server **MUST** treat as zero-length. |
| 48 | `COMP-RANGE-POST` | Compliance | [RFC 9110 §14.2](https://www.rfc-editor.org/rfc/rfc9110#section-14.2) | "A server **MUST** ignore a Range header field received with a request method that is unrecognized or for which range handling is not defined. For this specification, GET is the only method for which range handling is defined." |
| 49 | `WS-UPGRADE-HTTP10` | WebSockets | [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) | "A server that receives an Upgrade header field in an HTTP/1.0 request **MUST** ignore that Upgrade field." |
| 50 | `COMP-CHUNKED-BODY` | Compliance | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "A recipient **MUST** be able to parse and decode the chunked transfer coding." |
| 51 | `COMP-CHUNKED-MULTI` | Compliance | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Same — multi-chunk is the standard chunked format. **MUST** accept. |
| 52 | `COMP-CHUNKED-EMPTY` | Compliance | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | A zero-length chunked body (just `0\r\n\r\n`) is valid. **MUST** accept. |
| 53 | `COMP-CHUNKED-HEX-UPPERCASE` | Compliance | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | `chunk-size = 1*HEXDIG`. HEXDIG includes A-F. **MUST** accept uppercase hex. |
| 54 | `COMP-CHUNKED-TRAILER-VALID` | Compliance | [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2) | "A recipient **MUST** be able to parse and decode the chunked transfer coding." Trailers are part of the chunked format. **MUST** accept. |
| 55 | `COMP-CHUNKED-EXTENSION` | Compliance | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) | "A recipient **MUST** ignore unrecognized chunk extensions." Server **MUST** accept and ignore. |
| 56 | `COMP-POST-CL-UNDERSEND` | Compliance | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) | "If the sender closes the connection or the recipient times out before the indicated number of octets are received, the recipient **MUST** consider the message to be incomplete and close the connection." |
| 57 | `COMP-CHUNKED-NO-FINAL` | Compliance | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "The message body length is determined by reading and decoding the chunked data until the transfer coding indicates the data is complete." Without a zero terminator, the transfer is incomplete. Server **MUST** not process as complete. |
| 58 | `WS-UPGRADE-POST` | WebSockets | [RFC 6455 §4.1](https://www.rfc-editor.org/rfc/rfc6455#section-4.1) | "The method of the request **MUST** be GET, and the HTTP version **MUST** be at least 1.1." WebSocket upgrade via POST **MUST** not succeed. |
| 59 | `WS-UPGRADE-MISSING-CONN` | WebSockets | [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) | "A sender of Upgrade **MUST** also send an 'Upgrade' connection option in the Connection header field." Without Connection: Upgrade, the server **MUST NOT** switch protocols. |
| 60 | `WS-UPGRADE-UNKNOWN` | WebSockets | [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) | "A server **MUST NOT** switch to a protocol that was not indicated by the client in the corresponding request's Upgrade header field." Unknown protocol — **MUST NOT** return 101. |
| 61 | `MAL-CL-OVERFLOW` | Malformed | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "A recipient **MUST** anticipate potentially large decimal numerals and prevent parsing errors due to integer conversion overflows or precision loss due to integer conversion." |
| 62 | `MAL-NUL-IN-HEADER-VALUE` | Malformed | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "Field values containing CR, LF, or NUL characters are invalid and dangerous... a recipient of CR, LF, or NUL within a field value **MUST** either reject the message or replace each of those characters with SP." |
| 63 | `MAL-CHUNK-SIZE-OVERFLOW` | Malformed | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "Recipients **MUST** anticipate potentially large hexadecimal numerals and prevent parsing errors due to integer conversion overflows or precision loss due to integer representation." |
| 64 | `MAL-CL-EMPTY` | Malformed | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`. Empty value does not match 1*DIGIT (requires at least one). **MUST** reject as invalid CL. |
| 65 | `MAL-URL-OVERLONG-UTF8` | Malformed | [RFC 3629 §3](https://www.rfc-editor.org/rfc/rfc3629#section-3) | "Implementations of the decoding algorithm above **MUST** protect against decoding invalid sequences." Overlong UTF-8 for `/` (`%C0%AF`) must not be decoded into a path separator: reaching `/echo` through `/x/..%C0%AFecho` = fail; `4xx` = pass. |
| 66 | `NORM-SP-BEFORE-COLON-CL` | Normalization | [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1) | "A server **MUST** reject, with a response status code of 400 (Bad Request), any received request message that contains whitespace between a header field name and colon." |
| 67 | `WS-UPGRADE-INVALID-VER` | WebSockets | [RFC 6455 §4.2.2](https://www.rfc-editor.org/rfc/rfc6455#section-4.2.2) | "If this version does not match a version understood by the server, the server **MUST** abort the WebSocket handshake described in this section and instead send an appropriate HTTP error code (such as 426 Upgrade Required)..." |
| 68 | `COMP-UNKNOWN-TE-501` | Compliance | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "A server that receives a request message with a transfer coding it does not understand **SHOULD** respond with 501." Combined with unknown-TE-without-CL making body length indeterminate: **MUST** reject. |
| 69 | `SMUG-TE-TRAILING-SPACE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "chunked " (with trailing space) is not an exact match for the registered coding "chunked". Combined with CL present: "the server **MUST** close the connection after responding." |
| 70 | `MAL-POST-CL-HUGE-NO-BODY` | Malformed | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) | "If the sender closes the connection or the recipient times out before the indicated number of octets are received, the recipient **MUST** consider the message to be incomplete and close the connection." |
| 71 | `COMP-HEAD-NO-BODY` | Compliance | [RFC 9110 §9.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2) | "The HEAD method is identical to GET except that the server **MUST NOT** send content in the response." |
| 72 | `COMP-DATE-HEADER` | Compliance | [RFC 9110 §6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1) | "An origin server with a clock **MUST** generate a Date header field in all 2xx (Successful), 3xx (Redirection), and 4xx (Client Error) responses." |
| 73 | `COMP-NO-1XX-HTTP10` | Compliance | [RFC 9110 §15.2](https://www.rfc-editor.org/rfc/rfc9110#section-15.2) | "Since HTTP/1.0 did not define any 1xx status codes, a server **MUST NOT** send a 1xx response to an HTTP/1.0 client." |
| 74 | `SMUG-CLTE-SMUGGLED-GET-CL-PLUS` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Variant of `SMUG-CLTE-SMUGGLED-GET` with `Content-Length: +N` (malformed CL) and `Transfer-Encoding: chunked`, embedding a full `GET /` in the body. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 75 | `SMUG-CLTE-SMUGGLED-GET-CL-NON-NUMERIC` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Variant of `SMUG-CLTE-SMUGGLED-GET` with `Content-Length: N<alpha>` (non-numeric suffix) and `Transfer-Encoding: chunked`, embedding a full `GET /` in the body. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 76 | `SMUG-CLTE-SMUGGLED-GET-TE-OBS-FOLD` | Smuggling | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) | Variant of `SMUG-CLTE-SMUGGLED-GET` with obs-folded `Transfer-Encoding:\r\n chunked` plus `Content-Length`, embedding a full `GET /` in the body. "A server that receives an obs-fold in a request message... **MUST** either reject the message by sending a 400 (Bad Request)... or replace each received obs-fold with one or more SP octets prior to interpreting the field value..." |
| 77 | `SMUG-CLTE-SMUGGLED-HEAD` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Embedded-request confirmation variant using a smuggled `HEAD /` request. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 78 | `SMUG-CLTE-SMUGGLED-GET-TE-TRAILING-SPACE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Variant of `SMUG-CLTE-SMUGGLED-GET` with `Transfer-Encoding: chunked␠` (trailing space) plus `Content-Length`. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 79 | `SMUG-CLTE-SMUGGLED-GET-TE-LEADING-COMMA` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Variant of `SMUG-CLTE-SMUGGLED-GET` with `Transfer-Encoding: , chunked` plus `Content-Length`. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 80 | `SMUG-CLTE-SMUGGLED-GET-TE-CASE-MISMATCH` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Variant of `SMUG-CLTE-SMUGGLED-GET` with `Transfer-Encoding: Chunked` (case mismatch) plus `Content-Length`. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 81 | `SMUG-TE-DUPLICATE-HEADERS-SMUGGLED-GET` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Sequence confirmation variant using duplicate `Transfer-Encoding` header fields (`chunked` + `identity`) plus `Content-Length`, embedding a full `GET /` in the body. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 82 | `SMUG-TECL-SMUGGLED-GET` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | TE.CL confirmation using a chunk-size prefix trick: `Content-Length` covers only the chunk-size line, leaving chunk-data that begins with a `GET /` request. "Regardless, the server **MUST** close the connection after responding to such a request." |
| 83 | `SMUG-DUPLICATE-CL-SMUGGLED-GET` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | Sequence confirmation variant of duplicate `Content-Length` using an embedded `GET /` immediately after the shorter body's boundary. "If a message is received without Transfer-Encoding and with an invalid Content-Length header field... the recipient **MUST** treat it as an unrecoverable error." |
| 84 | `COMP-OBS-FOLD-ECHO` | Compliance | [RFC 9112 §5.2](https://www.rfc-editor.org/rfc/rfc9112#section-5.2) | "A server that receives an obs-fold in a request message that is not within a "message/http" container **MUST** either reject the message by sending a 400 (Bad Request)... or replace each received obs-fold with one or more SP octets prior to interpreting the field value." Sent to `/echo`: 400 = pass, unfolded to SP = warn, anything else = fail. |
| 85 | `COMP-WHITESPACE-BEFORE-HEADERS-ECHO` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient that receives whitespace between the start-line and the first header field **MUST** either reject the message as invalid or consume each whitespace-preceded line without further processing of it." Sent to `/echo`: the injected field must never reach the application. |
| 86 | `COMP-NUL-IN-VALUE-ECHO` | Compliance | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "A recipient of CR, LF, or NUL within a field value **MUST** either reject the message or replace each of those characters with SP before further processing or forwarding of that message." Sent to `/echo`. |
| 87 | `COMP-BARE-CR-IN-VALUE-ECHO` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." Sent to `/echo`. |
| 88 | `COMP-HTTP10-NO-CHUNKED-RESPONSE` | Compliance | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "A server **MUST NOT** send a response containing Transfer-Encoding unless the corresponding request indicates HTTP/1.1 (or later minor revisions)." |
| 89 | `COMP-CONNECTION-CLOSE-PIPELINED` | Compliance | [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6) | "The server **MUST NOT** process any further requests received on that connection." A request pipelined behind `Connection: close` must not get a response. |
| 90 | `COMP-EXPECT-100-NO-WAIT` | Compliance | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) | "The origin server **MUST NOT** wait for the content before sending the 100 (Continue) response." The body is withheld; a 100 or a final status must arrive anyway. |
| 91 | `COMP-HEAD-CL-MATCHES-GET` | Compliance | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "A server **MUST NOT** send Content-Length in such a response [to HEAD] unless its field value equals the decimal number of octets that would have been sent in the content of a response if the same request had used the GET method." Sequence test. |
| 92 | `COMP-ABSOLUTE-FORM` | Compliance | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) | "A server **MUST** accept the absolute-form in requests even though most HTTP/1.1 clients will only send the absolute-form to a proxy." Aimed at `/echo`: a `2xx` from the echo passes, a static `2xx` warns, a `404` or refusal fails. |
| 93 | `COMP-GET-CL-ZERO` | Compliance | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "Any Content-Length field value greater than or equal to zero is valid." Zero declares that the GET has no content, and "A recipient **MUST** interpret a received protocol element according to the semantics defined for it" (RFC 9110 §2.4). |
| 94 | `COMP-HEAD-CL-ZERO` | Compliance | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | Same rule for HEAD. A `405` or `501` warns: the server does not support HEAD at all, which `COMP-HEAD-NO-BODY` scores. |
| 95 | `MAL-CL-TAB-BEFORE-VALUE` | Malformed | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | A tab before the value is optional whitespace, and "a field parsing implementation **MUST** exclude such whitespace prior to evaluating the field value." Refusing the request = fail. |
| 96 | `SMUG-CL-EXTRA-LEADING-SP` | Smuggling | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | Same rule, with two spaces before the value. |
| 97 | `SMUG-CL-TRAILING-SPACE` | Smuggling | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | Same rule, with a space behind the value. |
| 98 | `COMP-HOST-IPV6` | Compliance | [RFC 9110 §7.2](https://www.rfc-editor.org/rfc/rfc9110#section-7.2) | "A recipient **MUST** interpret a received protocol element according to the semantics defined for it by this specification" (RFC 9110 §2.4). An IPv6 address in square brackets is a valid `uri-host`, so it must not be refused as invalid. |
| 99 | `COMP-ABSOLUTE-FORM-SCHEME-CASE` | Compliance | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) | "A server **MUST** accept the absolute-form in requests..." "The scheme and host are case-insensitive" (RFC 9110 §4.2.3), so `HTTP://` is the same as `http://`. Verdicts as for `COMP-ABSOLUTE-FORM`. |
| 100 | `COMP-ABSOLUTE-FORM-EMPTY-HOST` | Compliance | [RFC 9110 §4.2.1](https://www.rfc-editor.org/rfc/rfc9110#section-4.2.1) | "A recipient that processes such a URI reference **MUST** reject it as invalid." For an `http` URI with an empty host. 400, 421 or close = pass; 2xx = warn, because RFC 9112 §3.3 allows a configured default. |
| 101 | `COMP-BARE-CR-IN-TARGET` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient of such a bare CR **MUST** consider that element to be invalid or replace each bare CR with SP before processing the element or forwarding the message." Neither is to delete it (`/ec\rho` must not reach `/echo`) or to keep it (accepted where a space is refused). 400 or 301 = pass; other refusals = warn. |
| 102 | `COMP-HEAD-ERROR-NO-BODY` | Compliance | [RFC 9110 §9.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2) | "The HEAD method is identical to GET except that the server **MUST NOT** send content in the response." Checked on an error answer (HEAD with `Content-Length: abc`). No error to look at = warn. |
| 103 | `COMP-EMPTY-VALUE-ECHO` | Compliance | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "field-value = *field-content": a field value may be empty. "A recipient **MUST** interpret a received protocol element according to the semantics defined for it" (RFC 9110 §2.4), so the next field line must not become the value. |
| 104 | `COMP-REPEATED-FIELD-ECHO` | Compliance | [RFC 9110 §5.2](https://www.rfc-editor.org/rfc/rfc9110#section-5.2) | "When a field name is repeated within a section, its combined field value consists of the list of corresponding field line values within that section, concatenated in order, with each field line value separated by a comma." A recipient **MUST** interpret it that way (RFC 9110 §2.4): both `Accept` values have to arrive. |
| 105 | `COMP-OWS-TRIM-ECHO` | Compliance | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "...a field parsing implementation **MUST** exclude such whitespace prior to evaluating the field value." SP and HTAB on both sides of `v1` must not reach the application. |
| 106 | `COMP-EXPECT-CASE` | Compliance | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) | "The Expect field value is case-insensitive." "The origin server **MUST NOT** wait for the content before sending the 100 (Continue) response." Sent as `100-Continue`. No answer, 408, or 417 for this spelling only = fail. |
| 107 | `COMP-CONNECTION-CLOSE-LIST` | Compliance | [RFC 9112 §9.6](https://www.rfc-editor.org/rfc/rfc9112#section-9.6) | "A server that receives a "close" connection option **MUST** initiate closure of the connection..." The option is one of a list here (`TE, close`). |
| 108 | `COMP-DATE-ON-400` | Compliance | [RFC 9110 §6.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.6.1) | "An origin server with a clock... **MUST** generate a Date header field in all 2xx (Successful), 3xx (Redirection), and 4xx (Client Error) responses..." Checked on the answer to `Content-Length: abc`. No 4xx to look at = warn. |
| 109 | `COMP-IUS-NO-DATE` | Compliance | [RFC 9110 §13.1.4](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.4) | "A recipient **MUST** ignore the If-Unmodified-Since header field if the resource does not have a modification date available." The date is in the year 2099, so `2xx` is also right for a resource that has one. |
| 110 | `COMP-UPGRADE-H2C-HTTP10` | Compliance | [RFC 9110 §7.8](https://www.rfc-editor.org/rfc/rfc9110#section-7.8) | "A server that receives an Upgrade header field in an HTTP/1.0 request **MUST** ignore that Upgrade field." Offered is h2c. 2xx = pass; HTTP/1.0 refused also without the offer = warn; 101, or refused because of the offer = fail. |
| 111 | `COMP-UPGRADE-PIPELINE` | Compliance | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2) | "...it **MUST** send the corresponding responses in the same order that the requests were received." A request behind an ignored `Upgrade: made-up/1.0` must not get lost. Close or no pipelining at all = warn. |
| 112 | `COMP-PIPELINE-BAD-SECOND` | Compliance | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2) | "...it **MUST** send the corresponding responses in the same order that the requests were received." A valid POST must not get the error that the garbage behind it causes. Close without an answer = warn. |
| 113 | `COMP-SPLIT-HEADER-SECTION` | Compliance | [RFC 9110 §2.4](https://www.rfc-editor.org/rfc/rfc9110#section-2.4) | "A recipient **MUST** interpret a received protocol element according to the semantics defined for it by this specification". A valid GET in two TCP segments, split between CR and LF, is the same request: the mapping "onto the data units of an underlying transport protocol is outside the scope of this specification" (RFC 9112 §9). |
| 114 | `COMP-CHUNKED-TE-CASE` | Compliance | [RFC 9112 §7](https://www.rfc-editor.org/rfc/rfc9112#section-7) | "A recipient **MUST** be able to parse and decode the chunked transfer coding." (§7.1) "All transfer-coding names are case-insensitive" (§7), so `Chunked` is the same coding. |
| 115 | `COMP-TRAILER-NOT-MERGED` | Compliance | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1) | "A recipient **MUST NOT** merge a trailer field into a header section unless the recipient understands the corresponding header field definition and that definition explicitly permits and defines how trailer field values can be safely merged." Seen in the answer of `/echo`. Refused or no echo = warn; a second response = fail. |
| 116 | `COMP-POST-CL-TRUNCATED-EOF` | Compliance | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If the sender closes the connection... before the indicated number of octets are received, the recipient **MUST** consider the message to be incomplete and close the connection." Close, with or without an error status = pass; 2xx and close = warn, because the application can have ignored the error; 2xx without a close, or with octets that were never sent = fail. |
| 117 | `COMP-304-CONTENT-LENGTH` | Compliance | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "...a server **MUST NOT** send Content-Length in such a response unless its field value equals the decimal number of octets that would have been sent in the content of a 200 (OK) response to the same request." No 304 to look at = warn. |
| 118 | `SMUG-TE-VTAB-NO-CL` | Smuggling | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "If a Transfer-Encoding header field is present in a request and the chunked transfer coding is not the final encoding... the server **MUST** respond with the 400 (Bad Request) status code and then close the connection." `<VTAB>chunked` without Content-Length. 501 = warn. |
| 119 | `SMUG-CL-FORMFEED` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "Content-Length = 1*DIGIT"; a form feed is neither a digit nor OWS. "The recipient **MUST** treat it as an unrecoverable error" (RFC 9112 §6.3). |
| 120 | `COMP-405-ALLOW` | Compliance | [RFC 9110 §15.5.6](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.6) | "The origin server **MUST** generate an Allow header field in a 405 response." Sent is TRACE. No 405 to look at = warn. |
| 121 | `SMUG-CL-NO-SPACE` | Smuggling | [RFC 9112 §5.1](https://www.rfc-editor.org/rfc/rfc9112#section-5.1) | The space behind the colon is optional ("A field line value might be preceded... by optional whitespace"), and a recipient **MUST** interpret the value as it is defined (RFC 9110 §2.4): `Content-Length:15` is 15. |
| 122 | `SMUG-CHUNK-SIZE-LEADING-ZEROS` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "A recipient **MUST** be able to parse and decode the chunked transfer coding." `030` is a valid `chunk-size` (1*HEXDIG) of 48 octets. 400 or close = warn; a second response = fail. |
| 123 | `SMUG-TRAILER-SMUGGLED-GET` | Smuggling | [RFC 9112 §7.1.2](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.2) | "A recipient **MUST** be able to parse and decode the chunked transfer coding" (§7.1), and the trailer section is a part of it. Its fields are `X`, whose value is a request-line, and `X-Smuggled`. Refused = warn; two responses = fail. |
| 124 | `SMUG-PIPELINED-BODY-SMUGGLED-GET` | Smuggling | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2) | "...it **MUST** send the corresponding responses in the same order that the requests were received." The second request is a POST; its body is a request, too, and must be read as data. One response and close = pass. |
| 125 | `SMUG-REJECTED-BODY-SMUGGLED-GET` | Smuggling | [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3) | "A server **MUST** read the entire request message body or close the connection after sending its response; otherwise, the remaining data on a persistent connection would be misinterpreted as the next request." Here the response is an error. One 2xx = warn. |
| 126 | `SMUG-UPGRADE-CL-BODY` | Smuggling | [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3) | "A server **MUST** read the entire request message body or close the connection after sending its response..." The POST offers h2c, which the server **MAY** ignore (RFC 9110 §7.8). A refusal or another body = warn; a second response = fail. |
| 127 | `COMP-METHOD-CONNECT` | Compliance | [RFC 9110 §9.3.6](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.6) | "An origin server **MAY** accept a CONNECT request, but most origin servers do not implement CONNECT." If it does: "A server **MUST NOT** send any Transfer-Encoding or Content-Length header fields in a 2xx (Successful) response to CONNECT." |

---

## SHOULD-Level Requirements (43 tests)

The RFC recommends this behavior. Valid exceptions exist but must be understood and justified.

| # | Test ID | Suite | RFC | RFC Quote |
|---|---------|-------|-----|-----------|
| 1 | `COMP-HTTP10-DEFAULT-CLOSE` | Compliance | [RFC 9112 §9.3](https://www.rfc-editor.org/rfc/rfc9112#section-9.3) | "HTTP implementations **SHOULD** support persistent connections." HTTP/1.0 without keep-alive: server **SHOULD** close after response. |
| 2 | `COMP-LEADING-CRLF` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A server that is expecting to receive and parse a request-line **SHOULD** ignore at least one empty line (CRLF) received prior to the request-line." One CRLF is sent: ignoring it (`2xx`) passes; rejecting it (`400` or close) warns. |
| 3 | `RFC9112-3-MULTI-SP-REQUEST-LINE` | Compliance | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | RFC 9112 §3.2: "A recipient **SHOULD NOT** attempt to autocorrect and then process the request without a redirect, since the invalid request-line might be deliberately crafted to bypass security filters along the request chain." Multiple spaces = invalid request-line grammar. |
| 4 | `RFC9112-3.2-FRAGMENT-IN-TARGET` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." Fragment (#) is not part of origin-form. |
| 5 | `RFC9112-2.3-HTTP09-REQUEST` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | HTTP/0.9 has no version token. "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error." |
| 6 | `RFC9112-2.3-INVALID-VERSION` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | Invalid HTTP-version format. "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error." (No explicit MUST — the Requirement field says "No MUST".) |
| 7 | `COMP-REQUEST-LINE-TAB` | Compliance | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | Grammar: `request-line = method SP request-target SP HTTP-version`. SP is specifically 0x20. Tab is not SP. RFC 9112 §3.2: "A recipient **SHOULD NOT** attempt to autocorrect and then process the request without a redirect". **SHOULD** reject; **MAY** accept, since RFC 9112 §3 lets recipients parse on whitespace-delimited word boundaries. |
| 8 | `SMUG-CL-LEADING-ZEROS` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | `Content-Length = 1*DIGIT`, so "005" is a valid decimal 5. Accepting (2xx) = pass; rejecting = warn. |
| 9 | `SMUG-CL-DOUBLE-ZERO` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "00" is a valid decimal 0 under `1*DIGIT`. Accepting (2xx) = pass; rejecting = warn. |
| 10 | `SMUG-CL-LEADING-ZEROS-OCTAL` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "0200" is decimal 200 under `1*DIGIT`. Accepting (2xx) = pass; reading it as octal 128 (a second response from the leftover bytes) = fail; rejecting = warn. |
| 11 | `SMUG-TE-DOUBLE-CHUNKED` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "A sender **MUST NOT** apply the chunked transfer coding more than once." Duplicate chunked with CL — ambiguous. **SHOULD** reject. |
| 12 | `SMUG-TE-CASE-MISMATCH` | Smuggling | [RFC 9112 §7](https://www.rfc-editor.org/rfc/rfc9112#section-7) | "All transfer-coding names are case-insensitive and ought to be registered within the HTTP Transfer Coding registry, as defined in Section 7.3." "Chunked" (capital C) is the chunked coding. |
| 13 | `SMUG-TE-TRAILING-COMMA` | Smuggling | [RFC 9110 §5.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.1) | "A sender **MUST NOT** generate empty list elements." But "A recipient **MUST** parse and ignore a reasonable number of empty list elements." **SHOULD** handle gracefully. |
| 14 | `SMUG-TE-LEADING-COMMA` | Smuggling | [RFC 9110 §5.6.1](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.1) | Same — leading comma creates empty list element. "A recipient **MUST** parse and ignore a reasonable number of empty list elements." **SHOULD** handle. |
| 15 | `MAL-BINARY-GARBAGE` | Malformed | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "The server **SHOULD** respond with a 400 (Bad Request) response and close the connection." |
| 16 | `MAL-LONG-URL` | Malformed | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | "A server that receives a request-target longer than any URI it wishes to parse **MUST** respond with a 414 (URI Too Long) status code." (MUST for 414 specifically, but SHOULD for having a limit.) |
| 17 | `MAL-LONG-METHOD` | Malformed | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | "A server that receives a method longer than any that it implements **SHOULD** respond with a 501 (Not Implemented) status code." |
| 18 | `MAL-LONG-HEADER-VALUE` | Malformed | [RFC 9110 §5.4](https://www.rfc-editor.org/rfc/rfc9110#section-5.4) | "A server that receives a request header field line, field value, or set of fields larger than it wishes to process **MUST** respond with an appropriate 4xx (Client Error) status code." (MUST for 4xx, SHOULD for having a limit.) |
| 19 | `MAL-LONG-HEADER-NAME` | Malformed | [RFC 9110 §5.4](https://www.rfc-editor.org/rfc/rfc9110#section-5.4) | Same as above. |
| 20 | `COMP-UNKNOWN-METHOD` | Compliance | [RFC 9110 §9.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.1) | "An origin server that receives a request method that is unrecognized or not implemented **SHOULD** respond with the 501 (Not Implemented) status code." `501` passes; `405`, `400`, close or `2xx` warn. |
| 21 | `COMP-OPTIONS-ALLOW` | Compliance | [RFC 9110 §9.3.7](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.7) | "A server generating a successful response to OPTIONS **SHOULD** send any header that might indicate optional features implemented by the server and applicable to the target resource (e.g., Allow)." |
| 22 | `COMP-CONTENT-TYPE` | Compliance | [RFC 9110 §8.3](https://www.rfc-editor.org/rfc/rfc9110#section-8.3) | "A sender that generates a message containing content **SHOULD** generate a Content-Type header field in that message unless the intended media type of the enclosed representation is unknown to the sender." |
| 23 | `COMP-LONG-URL-OK` | Compliance | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | "It is RECOMMENDED that all HTTP senders and recipients support, at a minimum, request-line lengths of 8000 octets." Server **SHOULD** accept ~7900-char path. |
| 24 | `COMP-HOST-EMPTY-VALUE` | Compliance | [RFC 9112 §3.3](https://www.rfc-editor.org/rfc/rfc9112#section-3.3) | "If the target URI's authority component is empty and its URI scheme requires a non-empty authority (as is the case for "http" and "https"), the server can reject the request or determine whether a configured default applies that is consistent with the incoming connection's context." Origin-form with an empty Host has no authority; a client **MUST** send exactly this when the target URI has none (RFC 9112 §3.2). 400 = pass, 2xx = warn. |
| 25 | `MAL-CONTROL-CHARS-HEADER` | Malformed | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | "Field values containing other CTL characters are also invalid; however, recipients **MAY** retain such characters for the sake of robustness when they appear within a safe context." No reject-or-replace MUST (unlike CR/LF/NUL); RFC 9112 §2.2 **SHOULD** 400. 2xx = warn. |
| 26 | `COMP-VERSION-MISSING-MINOR` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 27 | `COMP-VERSION-LEADING-ZEROS` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 28 | `COMP-VERSION-WHITESPACE` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 29 | `COMP-VERSION-CASE` | Compliance | [RFC 9112 §2.3](https://www.rfc-editor.org/rfc/rfc9112#section-2.3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 30 | `RFC9112-3-MISSING-TARGET` | Compliance | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 31 | `COMP-SPACE-IN-TARGET` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 32 | `MAL-NUL-IN-URL` | Malformed | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 33 | `MAL-NON-ASCII-URL` | Malformed | [RFC 9112 §3](https://www.rfc-editor.org/rfc/rfc9112#section-3) | Invalid request-line. RFC 9112 §3.2: "Recipients of an invalid request-line **SHOULD** respond with either a 400 (Bad Request) error or a 301 (Moved Permanently) redirect." No rule makes it a MUST. |
| 34 | `RFC9112-5-EMPTY-HEADER-NAME` | Compliance | [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) | Field-line grammar violation. RFC 9112 §2.2: a server **SHOULD** respond with 400 to octets that do not match the HTTP-message grammar. No rule makes it a MUST. |
| 35 | `RFC9112-5-INVALID-HEADER-NAME` | Compliance | [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) | Field-line grammar violation. RFC 9112 §2.2: a server **SHOULD** respond with 400 to octets that do not match the HTTP-message grammar. No rule makes it a MUST. |
| 36 | `RFC9112-5-HEADER-NO-COLON` | Compliance | [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) | Field-line grammar violation. RFC 9112 §2.2: a server **SHOULD** respond with 400 to octets that do not match the HTTP-message grammar. No rule makes it a MUST. |
| 37 | `MAL-NON-ASCII-HEADER-NAME` | Malformed | [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) | Field-line grammar violation. RFC 9112 §2.2: a server **SHOULD** respond with 400 to octets that do not match the HTTP-message grammar. No rule makes it a MUST. |
| 38 | `NORM-TAB-IN-NAME` | Normalization | [RFC 9112 §5](https://www.rfc-editor.org/rfc/rfc9112#section-5) | Field-line grammar violation. RFC 9112 §2.2: a server **SHOULD** respond with 400 to octets that do not match the HTTP-message grammar. No rule makes it a MUST. |
| 39 | `COMP-HTTP12-VERSION` | Compliance | [RFC 9110 §6.2](https://www.rfc-editor.org/rfc/rfc9110#section-6.2) | A recipient that implements the major version "**SHOULD** process the message as if it were in the highest minor version within that major version to which the recipient is conformant", and "A server **MUST NOT** send a version to which it is not conformant." `HTTP/1.2` answered as HTTP/1.1 passes; `400`, `505` or close warn; a reply that claims `HTTP/1.2` fails. |
| 40 | `COMP-METHOD-CASE` | Compliance | [RFC 9110 §9.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.1) | Methods are case-sensitive. Lowercase "get" is an unknown method. Server **SHOULD** respond 501. |
| 41 | `MAL-URL-BACKSLASH` | Malformed | N/A | Backslash is not a valid URI character. Some servers normalize to `/`. |
| 42 | `COMP-TE-GZIP-CHUNKED` | Compliance | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "A server that receives a request message with a transfer coding it does not understand **SHOULD** respond with 501 (Not Implemented)." Sent as `gzip, chunked`. 501 or the decoded body = pass; another refusal, or the compressed octets as content = warn. |
| 43 | `SMUG-HEADER-SECTION-SMUGGLED-GET` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "When a server... receives a sequence of octets that does not match the HTTP-message grammar... the server **SHOULD** respond with a 400 (Bad Request) response and close the connection." One 2xx = warn; two responses = fail. |

---

## MAY-Level Requirements (9 tests)

The RFC explicitly permits either behavior. Both acceptance and rejection are fully compliant.

| # | Test ID | Suite | RFC | RFC Quote |
|---|---------|-------|-----|-----------|
| 1 | `RFC9112-2.2-BARE-LF-REQUEST-LINE` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient **MAY** recognize a single LF as a line terminator and ignore any preceding CR." |
| 2 | `RFC9112-2.2-BARE-LF-HEADER` | Compliance | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Same — bare LF in headers. **MAY** accept. |
| 3 | `COMP-EXPECT-UNKNOWN` | Compliance | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) | "A server that receives an Expect field value containing a member other than 100-continue **MAY** respond with a 417 (Expectation Failed) status code." |
| 4 | `SMUG-CHUNK-EXT-LF` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | "A recipient **MAY** recognize a single LF as a line terminator." Bare LF in chunk extension — **MAY** accept. |
| 5 | `SMUG-CHUNK-LF-TERM` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Same — bare LF as chunk data terminator. **MAY** accept. |
| 6 | `SMUG-CHUNK-LF-TRAILER` | Smuggling | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Same — bare LF in chunked trailer termination. **MAY** accept. |
| 7 | `COMP-OPTIONS-STAR` | Compliance | [RFC 9110 §9.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.1) | "All general-purpose servers **MUST** support the methods GET and HEAD. All other methods are OPTIONAL." 2xx, 405 or 501 = pass; 400/404 = warn. |
| 8 | `SMUG-CLTE-PIPELINE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | "Regardless, the server **MUST** close the connection after responding to such a request to avoid the potential attacks." CL+TE combined — **MUST** close connection. |
| 9 | `SMUG-TECL-PIPELINE` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | Same as above — TE+CL combined in reverse smuggling direction. **MUST** close connection. |

---

## "ought to" Level (1 test)

Weaker than SHOULD — recommends but does not normatively require.

| # | Test ID | Suite | RFC | RFC Quote |
|---|---------|-------|-----|-----------|
| 1 | `SMUG-CL-TE-BOTH` | Smuggling | [RFC 9112 §6.3](https://www.rfc-editor.org/rfc/rfc9112#section-6.3) | "Such a message might indicate an attempt to perform request smuggling... and **ought to** be handled as an error." §6.1: "A server **MAY** reject a request that contains both Content-Length and Transfer-Encoding or process such a request in accordance with the Transfer-Encoding alone." |

---

## Unscored Tests (55 tests)

These tests are informational: whatever their verdict, they do not count towards the score.

| # | Test ID | Suite | RFC | Notes |
|---|---------|-------|-----|-------|
| 1 | `SMUG-TRANSFER_ENCODING` | Smuggling | [RFC 9112 §6.1](https://www.rfc-editor.org/rfc/rfc9112#section-6.1) | `Transfer_Encoding` (underscore) is a valid token but not the standard header. Some parsers normalize. |
| 2 | `SMUG-CL-COMMA-SAME` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "...a recipient of a Content-Length header field value consisting of the same decimal value repeated as a comma-separated list (e.g, "Content-Length: 42, 42") **MAY** either reject the message as invalid or replace that invalid field value with a single instance of the decimal value..." |
| 3 | `SMUG-CL-COMMA-TRIPLE` | Smuggling | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | Same — three comma-separated identical CL values. Extended merge test. |
| 4 | `SMUG-CHUNKED-WITH-PARAMS` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "The chunked coding does not define any parameters. Their presence **SHOULD** be treated as an error." |
| 5 | `SMUG-EXPECT-100-CL` | Smuggling | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) | Expect: 100-continue with CL — standard behavior, tested for proxy interaction. |
| 6 | `SMUG-TRAILER-CL` | Smuggling | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1) | Content-Length in trailers — prohibited trailer field. **MUST NOT** be used for framing. |
| 7 | `SMUG-TRAILER-TE` | Smuggling | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1) | Transfer-Encoding in trailers — prohibited trailer field. |
| 8 | `SMUG-TRAILER-HOST` | Smuggling | [RFC 9110 §6.5.2](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.2) | Host in trailers — must not be used for routing. |
| 9 | `SMUG-TRAILER-AUTH` | Smuggling | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1) | Authorization in trailers — prohibited trailer field. |
| 10 | `SMUG-TRAILER-CONTENT-TYPE` | Smuggling | [RFC 9110 §6.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-6.5.1) | Content-Type in trailers — prohibited trailer field. |
| 11 | `SMUG-HEAD-CL-BODY` | Smuggling | [RFC 9110 §9.3.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.2) | HEAD with body — server must not leave body on connection. |
| 12 | `SMUG-OPTIONS-CL-BODY` | Smuggling | [RFC 9110 §9.3.7](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.7) | OPTIONS with body — server should consume or reject body. |
| 13 | `SMUG-TE-TAB-BEFORE-VALUE` | Smuggling | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | Tab as OWS before TE value — valid per `OWS = *( SP / HTAB )`. |
| 14 | `SMUG-ABSOLUTE-URI-HOST-MISMATCH` | Smuggling | [RFC 9112 §3.2.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.2) | Absolute-form URI host differs from Host header — routing confusion vector. |
| 15 | `MAL-RANGE-OVERLAPPING` | Malformed | [RFC 9110 §14.2](https://www.rfc-editor.org/rfc/rfc9110#section-14.2) | "A server that supports range requests **MAY** ignore or reject a Range header field that contains... a ranges-specifier with more than two overlapping ranges." |
| 16 | `NORM-CASE-TE` | Normalization | [RFC 9110 §5.1](https://www.rfc-editor.org/rfc/rfc9110#section-5.1) | "Field names are case-insensitive": TRANSFER-ENCODING in capitals must frame the body like `Transfer-Encoding`. |
| 17 | `COMP-TRACE-SENSITIVE` | Compliance | [RFC 9110 §9.3.8](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.8) | "The final recipient of the request **SHOULD** exclude any request fields that are likely to contain sensitive data when that recipient generates the response content." TRACE with Authorization header — checks if secret is echoed. |
| 18 | `COMP-ACCEPT-NONSENSE` | Compliance | [RFC 9110 §12.5.1](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.1) | Unrecognized Accept value — server may return 406 or serve default representation. Both behaviors valid. |
| 19 | `COMP-DATE-FORMAT` | Compliance | [RFC 9110 §5.6.7](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.7) | "When a sender generates a field that contains one or more timestamps defined as HTTP-date, the sender **MUST** generate those timestamps in the IMF-fixdate format." |
| 20 | `COMP-RANGE-INVALID` | Compliance | [RFC 9110 §14.2](https://www.rfc-editor.org/rfc/rfc9110#section-14.2) | "A server **MAY** ignore the Range header field." Invalid Range syntax — 2xx or 416 both acceptable. |
| 21 | `COMP-POST-UNSUPPORTED-CT` | Compliance | [RFC 9110 §15.5.16](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.16) | POST with unknown Content-Type — 415 or 2xx both acceptable. |
| 22 | `SMUG-PIPELINE-SAFE` | Smuggling | [RFC 9112 §9.3.2](https://www.rfc-editor.org/rfc/rfc9112#section-9.3.2) | Baseline: two pipelined GETs in one write, then a third. The server "**MUST** send the corresponding responses in the same order that the requests were received." |
| 23 | `SMUG-CL0-BODY-POISON` | Smuggling | [RFC 9112 §6.2](https://www.rfc-editor.org/rfc/rfc9112#section-6.2) | `Content-Length: 0` plus trailing bytes, then follow-up GET on same socket. Sequence telemetry for `0.CL`-style poisoning behavior. |
| 24 | `SMUG-GET-CL-BODY-DESYNC` | Smuggling | [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1) | "Content received in a GET request ... might lead some implementations to reject the request and close the connection because of its potential as a request smuggling attack." Adds follow-up desync check. |
| 25 | `SMUG-OPTIONS-CL-BODY-DESYNC` | Smuggling | [RFC 9110 §9.3.7](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.7) | OPTIONS with body plus follow-up GET to detect unread-body poisoning on persistent connections. |
| 26 | `SMUG-EXPECT-100-CL-DESYNC` | Smuggling | [RFC 9110 §10.1.1](https://www.rfc-editor.org/rfc/rfc9110#section-10.1.1) | Expect/continue flow with immediate body plus follow-up GET; highlights whether connection framing remains synchronized. |
| 27 | `SMUG-GET-CL-PREFIX-DESYNC` | Smuggling | [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1) | GET whose body is the start of a request to `/echo`. If the body is left unread, the follow-up GET completes it, and the echo shows the swallowed request-line. |
| 28 | `CAP-ETAG-304` | Capabilities | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) | ETag conditional GET — server should return 304 when If-None-Match matches. Caching support is optional. |
| 29 | `CAP-LAST-MODIFIED-304` | Capabilities | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) | Last-Modified conditional GET — server should return 304 when If-Modified-Since matches. Caching support is optional. |
| 30 | `CAP-ETAG-IN-304` | Capabilities | [RFC 9110 §15.4.5](https://www.rfc-editor.org/rfc/rfc9110#section-15.4.5) | Checks whether 304 responses include the ETag header, allowing clients to update cached validators. |
| 31 | `CAP-INM-PRECEDENCE` | Capabilities | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) | "A recipient **MUST** ignore If-Modified-Since if the request contains an If-None-Match header field." |
| 32 | `CAP-INM-WILDCARD` | Capabilities | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) | If-None-Match: * on an existing resource should return 304 (wildcard matches any representation). |
| 33 | `CAP-IMS-FUTURE` | Capabilities | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) | If-Modified-Since with a future date. The resource has not been modified since then, so the server **SHOULD** answer 304. (RFC 2616 called such a date invalid.) |
| 34 | `CAP-IMS-INVALID` | Capabilities | [RFC 9110 §13.1.3](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.3) | If-Modified-Since with a garbage (non-HTTP-date) value must be ignored — server should return 200. |
| 35 | `CAP-INM-UNQUOTED` | Capabilities | [RFC 9110 §8.8.3](https://www.rfc-editor.org/rfc/rfc9110#section-8.8.3) | If-None-Match with an unquoted ETag violates entity-tag syntax — server should return 200, not 304. |
| 36 | `CAP-ETAG-WEAK` | Capabilities | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) | Weak ETag comparison for GET If-None-Match — server must use weak comparison and return 304. |
| 37 | `COOK-ECHO` | Cookies | [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) | Baseline — shows whether the /echo endpoint reflects the Cookie header. |
| 38 | `COOK-OVERSIZED` | Cookies | [RFC 6265 §6.1](https://www.rfc-editor.org/rfc/rfc6265#section-6.1) | 64KB Cookie header — tests header size limits on cookie data. 400/431 or 2xx both acceptable. |
| 39 | `COOK-EMPTY` | Cookies | [RFC 6265 §4.2](https://www.rfc-editor.org/rfc/rfc6265#section-4.2) | Empty Cookie value — tests parser resilience on empty cookie-string. |
| 40 | `COOK-NUL` | Cookies | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | NUL byte in cookie value — dangerous if preserved by parser. |
| 41 | `COOK-CONTROL-CHARS` | Cookies | [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) | Control characters (0x01-0x03) in cookie value — not valid cookie-octets. |
| 42 | `COOK-MANY-PAIRS` | Cookies | [RFC 6265 §6.1](https://www.rfc-editor.org/rfc/rfc6265#section-6.1) | 1000 cookie pairs — tests parser performance limits. |
| 43 | `COOK-MALFORMED` | Cookies | [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) | Completely malformed cookie syntax (===;;;) — tests crash resilience. |
| 44 | `COOK-MULTI-HEADER` | Cookies | [RFC 6265 §5.4](https://www.rfc-editor.org/rfc/rfc6265#section-5.4) | Two separate Cookie headers — RFC 6265 forbids clients to send them. Do both arrive? |
| 45 | `COOK-PARSED-BASIC` | Cookies | [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) | Single cookie parsed by framework. |
| 46 | `COOK-PARSED-MULTI` | Cookies | [RFC 6265 §4.2.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.2.1) | Three cookies parsed from semicolon-delimited header. |
| 47 | `COOK-PARSED-EMPTY-VAL` | Cookies | [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) | Cookie with empty value — *cookie-octet allows zero or more. |
| 48 | `COOK-PARSED-SPECIAL` | Cookies | [RFC 6265 §4.1.1](https://www.rfc-editor.org/rfc/rfc6265#section-4.1.1) | Spaces and = in cookie values — edge cases for parser splitting. |
| 49 | `COMP-METHOD-TRACE` | Compliance | [RFC 9110 §9.3.8](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.8) | No rule asks a server to disable TRACE: "The final recipient of the request **SHOULD** reflect the message received..." Refusing it is best practice against cross-site tracing (XST). |
| 50 | `COMP-TRACE-WITH-BODY` | Compliance | [RFC 9110 §9.3.8](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.8) | "A client **MUST NOT** send content in a TRACE request." There is no rule for the server; refusing with 400/405 is the careful answer. |
| 51 | `COMP-GET-WITH-CL-BODY` | Compliance | [RFC 9110 §9.3.1](https://www.rfc-editor.org/rfc/rfc9110#section-9.3.1) | "Content received in a GET request has no generally defined semantics, cannot alter the meaning or target of the request, and might lead some implementations to reject the request." **MAY** reject. |
| 52 | `COMP-HTTP10-NO-HOST` | Compliance | [RFC 9112 §3.2](https://www.rfc-editor.org/rfc/rfc9112#section-3.2) | "A client **MUST** send a Host header field in all HTTP/1.1 request messages." This requirement applies only to HTTP/1.1. HTTP/1.0 without Host is valid. Serving it (`2xx`) passes; `400` or close warns. |
| 53 | `CAP-INM-POST` | Capabilities | [RFC 9110 §13.1.2](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.2) | "...the origin server **MUST** respond with either a) the 304... if the request method is GET or HEAD or b) the 412 (Precondition Failed) status code for all other request methods." Sent is a POST. 412 = pass; 304 = fail; anything else = warn. |
| 54 | `CAP-IF-RANGE-MISMATCH` | Capabilities | [RFC 9110 §13.1.5](https://www.rfc-editor.org/rfc/rfc9110#section-13.1.5) | "A recipient of an If-Range header field **MUST** ignore the Range header field if the If-Range condition evaluates to false." 206, then 200 = pass; no range support = warn; 206 twice = fail. |
| 55 | `COMP-NO-CL-IN-204` | Compliance | [RFC 9110 §8.6](https://www.rfc-editor.org/rfc/rfc9110#section-8.6) | "A server **MUST NOT** send a Content-Length header field in any response with a status code of 1xx (Informational) or 204 (No Content)." Sent is OPTIONS. No 204 to look at = warn. |

---

## N/A — Best-Practice / Defensive Tests (26 tests)

These tests don't map to a single RFC 2119 keyword but enforce defensive best practices.

| # | Test ID | Suite | RFC | RFC Quote / Rationale |
|---|---------|-------|-----|----------------------|
| 1 | `COMP-BASELINE` | Compliance | N/A | Sanity check — valid GET must return 2xx. |
| 2 | `MAL-MANY-HEADERS` | Malformed | [RFC 6585 §5](https://www.rfc-editor.org/rfc/rfc6585#section-5) | "The 431 status code indicates that the server is unwilling to process the request because its header fields are too large." Server should enforce header count limits. |
| 3 | `MAL-INCOMPLETE-REQUEST` | Malformed | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Grammar not matched — server **SHOULD** respond 400 and close. Timeout also acceptable. |
| 4 | `MAL-EMPTY-REQUEST` | Malformed | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Zero bytes — no grammar match possible. 400, close, or timeout acceptable. |
| 5 | `MAL-WHITESPACE-ONLY-LINE` | Malformed | [RFC 9112 §2.2](https://www.rfc-editor.org/rfc/rfc9112#section-2.2) | Whitespace-only request line — not an empty line (CRLF) and not a valid request-line. |
| 6 | `MAL-H2-PREFACE` | Malformed | [RFC 9113 §3.4](https://www.rfc-editor.org/rfc/rfc9113#section-3.4) | HTTP/2 preface on HTTP/1.1 port — protocol confusion. 400/505/close/timeout acceptable. |
| 7 | `MAL-URL-PERCENT-NULL` | Malformed | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | Percent-encoded NUL (%00) — null byte injection risk. 400 = pass, 2xx/404 = warn. |
| 8 | `MAL-URL-PERCENT-CRLF` | Malformed | [RFC 9110 §5.5](https://www.rfc-editor.org/rfc/rfc9110#section-5.5) | Percent-encoded CRLF (%0d%0a) — header injection if decoded during parsing. 400 = pass, 2xx/404 = warn. |
| 9 | `MAL-CHUNK-EXT-64K` | Malformed | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) | "A server **ought to** limit the total length of chunk extensions." (CVE-2023-39326 class.) |
| 10 | `NORM-UNDERSCORE-CL` | Normalization | N/A | `Content_Length` — valid token but dangerous if normalized to `Content-Length`. Left alone or dropped = pass; `400` = warn. |
| 11 | `NORM-UNDERSCORE-TE` | Normalization | N/A | `Transfer_Encoding` — same class of normalization attack. Left alone or dropped = pass; `400` = warn. |
| 12 | `SMUG-CHUNK-BARE-SEMICOLON` | Smuggling | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 13 | `SMUG-CHUNK-EXT-INVALID-TOKEN` | Smuggling | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 14 | `SMUG-CHUNK-EXT-CTRL` | Smuggling | [RFC 9112 §7.1.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 15 | `SMUG-CHUNK-SIZE-TRAILING-OWS` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 16 | `SMUG-CHUNK-HEX-PREFIX` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 17 | `SMUG-CHUNK-UNDERSCORE` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 18 | `SMUG-CHUNK-SIZE-PLUS` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 19 | `SMUG-CHUNK-LEADING-SP` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 20 | `SMUG-CHUNK-NEGATIVE` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 21 | `SMUG-CHUNK-MISSING-TRAILING-CRLF` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 22 | `SMUG-CHUNK-SPILL` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | Chunked grammar violation with no RFC keyword for the recipient. Rejecting is defensive: recovering can shift the chunk boundary relative to another parser. |
| 23 | `COMP-ASTERISK-WITH-GET` | Compliance | [RFC 9112 §3.2.4](https://www.rfc-editor.org/rfc/rfc9112#section-3.2.4) | "The "asterisk-form" of request-target is only used for a server-wide OPTIONS request." A client rule; no status code is set for the server. Any refusal = pass; 2xx = fail. |
| 24 | `COMP-HOST-UNDERSCORE` | Compliance | [RFC 3986 §3.2.2](https://www.rfc-editor.org/rfc/rfc3986#section-3.2.2) | `reg-name` may contain `_` ("unreserved = ALPHA / DIGIT / "-" / "." / "_" / "~""), DNS host names may not. 2xx = pass; 400, or an answer that the server does not serve this host = warn; anything else = fail. |
| 25 | `SMUG-CHUNK-DATA-TERM-XX` | Smuggling | [RFC 9112 §7.1](https://www.rfc-editor.org/rfc/rfc9112#section-7.1) | "chunk = chunk-size [ chunk-ext ] CRLF chunk-data CRLF". `XX` in place of the CRLF behind the data: a parser that skips two octets without a look accepts it. |
| 26 | `COMP-DUPLICATE-CT` | Compliance | [RFC 9110 §5.3](https://www.rfc-editor.org/rfc/rfc9110#section-5.3) | "...a sender **MUST NOT** generate multiple field lines with the same name in a message..." This binds the sender. No rule says what a recipient does with two types, and recipients that pick different ones disagree about the content. 400 or close = pass; 2xx = warn. |

---

## Requirement Level by Suite

### Compliance Suite (105 tests)

| Level | Tests |
|-------|-------|
| MUST | 63 |
| SHOULD | 24 |
| MAY | 4 |
| Unscored | 10 |
| N/A | 4 |

### Smuggling Suite (97 tests)

| Level | Tests |
|-------|-------|
| MUST | 51 |
| SHOULD | 8 |
| MAY | 5 |
| "ought to" | 1 |
| Unscored | 20 |
| N/A | 12 |

### Malformed Input Suite (26 tests)

| Level | Tests |
|-------|-------|
| MUST | 7 |
| SHOULD | 10 |
| Unscored | 1 |
| N/A | 8 |

### Normalization Suite (5 tests)

| Level | Tests |
|-------|-------|
| MUST | 1 |
| SHOULD | 1 |
| Unscored | 1 |
| N/A | 2 |

### Capabilities Suite (11 tests)

| Level | Tests |
|-------|-------|
| Unscored | 11 |

### Cookies Suite (12 tests)

| Level | Tests |
|-------|-------|
| Unscored | 12 |

### WebSockets Suite (5 tests)

| Level | Tests |
|-------|-------|
| MUST | 5 |

---

## RFC Section Cross-Reference

| RFC Section | Tests | Topic |
|-------------|-------|-------|
| RFC 9112 §2.2 | 20 | Line endings, bare CR/LF, message parsing |
| RFC 9112 §2.3 | 6 | HTTP version |
| RFC 9112 §3 | 7 | Request line, method, request-target |
| RFC 9112 §3.2 | 14 | Host header, request-target forms |
| RFC 9112 §3.3 | 1 | Reconstructing the target URI (empty Host) |
| RFC 9112 §5 | 9 | Header field syntax, sp-before-colon |
| RFC 9112 §5.2 | 5 | Obsolete line folding |
| RFC 9112 §6.1 | 27 | Transfer-Encoding, CL+TE ambiguity |
| RFC 9112 §6.2 | 5 | Content-Length body framing |
| RFC 9112 §6.3 | 8 | Message body length determination |
| RFC 9112 §7 | 2 | Transfer coding names |
| RFC 9112 §7.1 | 18 | Chunked transfer coding format |
| RFC 9112 §7.1.1 | 5 | Chunk extensions |
| RFC 9112 §7.1.2 | 2 | Chunked trailer section |
| RFC 9112 §9.3-9.6 | 10 | Connection management |
| RFC 9110 §2.4 | 1 | Requirements on recipients |
| RFC 9110 §4.2.1 | 1 | http URI scheme (empty host) |
| RFC 9110 §5.1 | 1 | Field names |
| RFC 9110 §5.2 | 1 | Repeated field lines |
| RFC 9110 §5.3 | 1 | Header field duplication |
| RFC 9110 §5.4-5.6 | 18 | Field limits, values, lists, tokens |
| RFC 9110 §6.2 | 1 | Protocol version handling |
| RFC 9110 §6.5 | 6 | Trailer field restrictions |
| RFC 9110 §6.6.1 | 2 | Date header |
| RFC 9110 §7.2 | 2 | Host header semantics |
| RFC 9110 §7.8 | 4 | Upgrade |
| RFC 9110 §8.3 | 1 | Content-Type |
| RFC 9110 §8.6 | 22 | Content-Length semantics |
| RFC 9110 §8.8 | 1 | Validators (ETag) |
| RFC 9110 §9.1-9.3 | 16 | Methods (GET, HEAD, CONNECT, OPTIONS, TRACE) |
| RFC 9110 §10.1.1 | 5 | Expect header |
| RFC 9110 §12.5.1 | 1 | Content negotiation (Accept) |
| RFC 9110 §13.1 | 10 | Conditional requests (ETag, If-None-Match, If-Modified-Since) |
| RFC 9110 §14.2 | 3 | Range requests |
| RFC 9110 §15.2 | 1 | 1xx status codes |
| RFC 9110 §15.4.5 | 1 | 304 Not Modified response requirements |
| RFC 9110 §15.5.6 | 1 | 405 Method Not Allowed |
| RFC 9110 §15.5.16 | 1 | 415 Unsupported Media Type |
| RFC 3986 §3.2.2 | 1 | Host syntax of URIs |
| RFC 6455 | 2 | WebSocket handshake |
| RFC 6585 | 1 | 431 status code |
| RFC 3629 | 1 | UTF-8 encoding |
| RFC 9113 | 1 | HTTP/2 preface |
| RFC 6265 | 11 | Cookie handling |
| N/A | 4 | Best practice / defensive |
