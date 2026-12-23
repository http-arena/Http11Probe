---
title: Header Normalization
description: "Echo-based tests checking whether servers normalize malformed header names — underscore-to-hyphen, tab in name — and whether Transfer-Encoding works in capitals."
weight: 8
sidebar:
  open: false
---

Header normalization tests examine how servers transform malformed header names when they accept them rather than rejecting. A server that silently converts `Content_Length` to `Content-Length` creates a smuggling vector: an upstream proxy might pass the underscore form through without acting on it, while the back-end treats it as a real Content-Length.

## How the Echo Endpoint Works

Each normalization test except `NORM-CASE-TE` sends a `POST /echo` request with a valid `Content-Length` for body framing, plus an additional malformed header. The `/echo` endpoint reflects all received headers back in the response body, one per line:

```
Host: localhost:8080
Content-Length: 11
Content_Length: 99
```

Http11Probe then parses the echo response to determine what happened to the malformed header name.

## Verdict Logic

An underscore is a valid character in a field name, so `Content_Length` and `Transfer_Encoding` are legal fields that the server does not know. RFC 9110 §5.1 says about those: "Other recipients SHOULD ignore unrecognized header and trailer fields." In the two underscore tests, keeping the field under its own name or dropping it is therefore a **Pass**, and refusing the request with `400` or a close is a **Warn**. For everything else, the table applies to them as well:

| Echo Result | Verdict | Meaning |
|---|---|---|
| Standard header name with probe value | **Fail** | Server normalized the name (smuggling risk) |
| Original malformed name with probe value | **Warn** | Server preserved the name (mild proxy-chain risk) |
| Neither found | **Pass** | Server dropped or rejected the header |
| 400 | **Pass** | Server rejected the request |
| Other 4xx / 5xx | **Fail** | The error is about something else (a method or route the server does not support, a crash) and says nothing about how the header was handled ([#88](https://github.com/MDA2AV/Http11Probe/issues/88)) |
| Connection closed | **Pass** | Server refused the connection |

Two tests are stricter, because no valid message can contain the name they send. Dropping the field is not enough there, the request has to be refused:

- `NORM-SP-BEFORE-COLON-CL`: RFC 9112 §5.1 says the server MUST answer `400`. Anything else is a **Fail**, including a `2xx` that dropped the field and a close without an answer.
- `NORM-TAB-IN-NAME`: RFC 9112 §2.2 asks for a `400` at SHOULD level. A `2xx` is a **Warn**, whether the server dropped the field or kept it. Turning the name into `Content-Length` is still a **Fail**.

## Tests

### Scored

{{< cards >}}
  {{< card link="underscore-cl" title="UNDERSCORE-CL" subtitle="Content_Length with underscore instead of hyphen." >}}
  {{< card link="sp-before-colon-cl" title="SP-BEFORE-COLON-CL" subtitle="Space before colon in Content-Length header." >}}
  {{< card link="tab-in-name" title="TAB-IN-NAME" subtitle="Tab character embedded in header name." >}}
  {{< card link="underscore-te" title="UNDERSCORE-TE" subtitle="Transfer_Encoding with underscore instead of hyphen." >}}
{{< /cards >}}

### Unscored

{{< cards >}}
  {{< card link="case-te" title="CASE-TE" subtitle="TRANSFER-ENCODING in capitals must frame the body." >}}
{{< /cards >}}
