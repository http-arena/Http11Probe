---
title: "Apache"
description: "Apache (C) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** C · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/ApacheServer)

## Dockerfile

{{< source file="ApacheServer/Dockerfile" lang="dockerfile" >}}

## Source

**`httpd-probe.conf`**

{{< source file="ApacheServer/httpd-probe.conf" lang="apache" >}}

**`index.cgi`**

{{< source file="ApacheServer/index.cgi" lang="bash" >}}

**`echo.cgi`**

{{< source file="ApacheServer/echo.cgi" lang="bash" >}}

**`cookie.cgi`**

{{< source file="ApacheServer/cookie.cgi" lang="bash" >}}

## Test Results

<div id="server-summary"><p><em>Loading results...</em></p></div>

### Compliance

<div id="results-compliance"></div>

### Smuggling

<div id="results-smuggling"></div>

### Malformed Input

<div id="results-malformedinput"></div>

### Caching

<div id="results-capabilities"></div>

### Cookies

<div id="results-cookies"></div>

<script src="/probe/data.js"></script>
<script src="/probe/render.js"></script>
<script>
(function() {
  if (!window.PROBE_DATA) {
    document.getElementById('server-summary').innerHTML = '<p><em>No probe data available yet. Run the Probe workflow on <code>main</code> to generate results.</em></p>';
    return;
  }
  ProbeRender.renderServerPage('Apache');
})();
</script>
