FROM rust:1-slim AS build
WORKDIR /src

# Cache dependencies with dummy main
COPY src/Servers/NtexServer/Cargo.toml .
RUN mkdir src && echo "fn main() {}" > src/main.rs && cargo build --release && rm -rf src target/release/.fingerprint/ntex-server-*

COPY src/Servers/NtexServer/src/ src/
# COPY keeps the sources' original mtimes, which can be older than the dummy build above;
# touch them so cargo rebuilds instead of shipping the dummy binary.
RUN find src -name '*.rs' -exec touch {} + && cargo build --release

FROM debian:bookworm-slim
COPY --from=build /src/target/release/ntex-server /usr/local/bin/
ENTRYPOINT ["ntex-server", "8080"]
