#!/bin/sh
printf 'Content-Type: text/plain\r\n\r\n'
if [ "$REQUEST_METHOD" = "POST" ] && [ "${CONTENT_LENGTH:-0}" -gt 0 ] 2>/dev/null; then
    head -c "$CONTENT_LENGTH"
elif [ "$REQUEST_METHOD" = "POST" ] && [ -n "$HTTP_TRANSFER_ENCODING" ]; then
    # A chunked body has no CONTENT_LENGTH: Apache decodes it and closes the input at its end.
    cat
else
    printf 'OK'
fi
