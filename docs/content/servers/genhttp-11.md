---
title: "GenHTTP 11"
description: "GenHTTP 11 (C#) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** C# · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/GenHttpServer11)

The next major version of GenHTTP, as a preview. The released version has its own row: [GenHTTP](/servers/genhttp.html).

## Dockerfile

{{< source file="GenHttpServer11/Dockerfile" lang="dockerfile" >}}

## Source

**`Program.cs`**

{{< source file="GenHttpServer11/Program.cs" lang="csharp" >}}

**`GenHttpServer.csproj`**

{{< source file="GenHttpServer11/GenHttpServer.csproj" lang="xml" >}}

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
  ProbeRender.renderServerPage('GenHTTP 11');
})();
</script>
