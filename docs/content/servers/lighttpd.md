---
title: "Lighttpd"
description: "Lighttpd (C) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** C · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/LighttpdServer)

## Dockerfile

{{< source file="LighttpdServer/Dockerfile" lang="dockerfile" >}}

## Source

**`lighttpd.conf`**

{{< source file="LighttpdServer/lighttpd.conf" lang="text" >}}

**`index.cgi`**

{{< source file="LighttpdServer/index.cgi" lang="bash" >}}

**`echo.cgi`**

{{< source file="LighttpdServer/echo.cgi" lang="bash" >}}

**`cookie.cgi`**

{{< source file="LighttpdServer/cookie.cgi" lang="bash" >}}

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
  ProbeRender.renderServerPage('Lighttpd');
})();
</script>
