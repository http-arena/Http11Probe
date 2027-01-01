---
title: "Roadrunner"
description: "Roadrunner (Erlang) tested against RFC 9110/9112 for HTTP/1.1 compliance, request smuggling resistance, and malformed input handling."
toc: true
breadcrumbs: false
---

**Language:** Erlang · [View source on GitHub](https://github.com/MDA2AV/Http11Probe/tree/main/src/Servers/RoadrunnerServer)

[Roadrunner](https://github.com/arizona-framework/roadrunner) is a pure-Erlang HTTP/1.1, HTTP/2, HTTP/3 and WebSocket server from the Arizona framework. This entry runs Roadrunner 0.18.1 from Hex as an OTP release: one HTTP/1.1 listener on port 8080 with Roadrunner's default options plus its `roadrunner_etag` conditional-request middleware, and a handler that serves `/echo`, `/cookie`, and a catch-all for every other path. Each route answers GET, HEAD and POST, and Roadrunner's router answers any other standard method with 405 and an `Allow` header, and a method it does not know with 501. HEAD needs no route of its own, since Roadrunner answers it like GET without the body.

## Dockerfile

{{< source file="RoadrunnerServer/Dockerfile" lang="dockerfile" >}}

## Source

**`rebar.config`**

{{< source file="RoadrunnerServer/rebar.config" lang="erlang" >}}

**`roadrunner_probe.app.src`**

{{< source file="RoadrunnerServer/src/roadrunner_probe.app.src" lang="erlang" >}}

**`roadrunner_probe_app.erl`**

{{< source file="RoadrunnerServer/src/roadrunner_probe_app.erl" lang="erlang" >}}

**`roadrunner_probe_handler.erl`**

{{< source file="RoadrunnerServer/src/roadrunner_probe_handler.erl" lang="erlang" >}}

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
  ProbeRender.renderServerPage('Roadrunner');
})();
</script>
