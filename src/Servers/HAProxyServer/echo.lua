core.register_service("echo", "http", function(applet)
    local body = ""
    local hdrs = applet.headers
    for name, values in pairs(hdrs) do
        -- HAProxy indexes each header's values from 0, so ipairs (which starts at 1) skips the first one.
        local i = 0
        while values[i] ~= nil do
            body = body .. name .. ": " .. values[i] .. "\n"
            i = i + 1
        end
    end
    applet:set_status(200)
    applet:add_header("Content-Type", "text/plain")
    applet:add_header("Content-Length", tostring(#body))
    applet:start_response()
    applet:send(body)
end)

core.register_service("cookie", "http", function(applet)
    local body = ""
    local hdrs = applet.headers
    if hdrs["cookie"] then
        local values = hdrs["cookie"]
        local i = 0
        while values[i] ~= nil do
            local raw = values[i]
            i = i + 1
            for pair in raw:gmatch("[^;]+") do
                local trimmed = pair:match("^%s*(.*)")
                local eq = trimmed:find("=")
                if eq and eq > 1 then
                    body = body .. trimmed:sub(1, eq-1) .. "=" .. trimmed:sub(eq+1) .. "\n"
                end
            end
        end
    end
    applet:set_status(200)
    applet:add_header("Content-Type", "text/plain")
    applet:add_header("Content-Length", tostring(#body))
    applet:start_response()
    applet:send(body)
end)

core.register_service("echo_body", "http", function(applet)
    -- A request with neither Content-Length nor Transfer-Encoding has no body (RFC 9112 §6.3), so do not wait for
    -- one: on a request that also asks for an Upgrade, HAProxy keeps the stream open and receive() would block.
    local body = ""
    if applet.headers["content-length"] or applet.headers["transfer-encoding"] then
        body = applet:receive() or ""
    end
    applet:set_status(200)
    applet:add_header("Content-Type", "text/plain")
    applet:add_header("Content-Length", tostring(#body))
    applet:start_response()
    applet:send(body)
end)
