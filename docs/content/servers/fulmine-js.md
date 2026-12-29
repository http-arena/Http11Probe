---
title: "Fulmine.js"
description: "Fulmine.js (JavaScript) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** JavaScript · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/FulmineServer)

[Fulmine.js](https://fulmine.sndesign.it) is a drop-in replacement for Express 5 that runs on
`uWebSockets.js` instead of the Node.js HTTP module.
The package is installed under the name `express`, so this row and the
[Express](/servers/express.html) row probe the same application with only the framework behind it
swapped. The parser is the Node.js binding of the same C++ core the
[uWebSockets](/servers/uwebsockets-cpp.html) row builds, but a released one rather than `master`, so
where the two rows differ the binding is behind.

## Dockerfile

{{< source file="FulmineServer/Dockerfile" lang="dockerfile" >}}

## Source

There is no `server.js` here. The image copies `src/Servers/ExpressServer/server.js` in and runs it
unchanged, which is the point of the row: the source is the one on the
[Express](/servers/express.html) page. All this directory carries is the dependency.

**`src/Servers/FulmineServer/package.json`**

{{< source file="FulmineServer/package.json" lang="json" >}}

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
  ProbeRender.renderServerPage('Fulmine.js');
})();
</script>
