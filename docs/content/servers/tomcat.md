---
title: "Tomcat"
description: "Tomcat (Java) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** Java · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/TomcatServer)

## Dockerfile

{{< source file="TomcatServer/Dockerfile" lang="dockerfile" >}}

## Source

**`webapp/WEB-INF/web.xml`**

{{< source file="TomcatServer/webapp/WEB-INF/web.xml" lang="xml" >}}

**`webapp/ok.jsp`**

{{< source file="TomcatServer/webapp/ok.jsp" lang="jsp" >}}

**`webapp/echo.jsp`**

{{< source file="TomcatServer/webapp/echo.jsp" lang="jsp" >}}

**`webapp/cookie.jsp`**

{{< source file="TomcatServer/webapp/cookie.jsp" lang="jsp" >}}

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
  ProbeRender.renderServerPage('Tomcat');
})();
</script>
