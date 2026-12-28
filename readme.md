## Docker

docker build -t newsrss .

docker run --rm -p 8080:8080 newsrss

## Request logging and IP bans

- Every 404 is logged as a warning. Any other status on a path that is not mapped at startup is logged as an error.
- More than 15 requests in 30 seconds from one IP: the IP is banned (429) and the ban is logged as an error. The bans
  last 6, 12, 24 and then 48 hours; 7 days without a new ban reset this. Bans are kept in memory, so a restart lifts them.
- The client IP is taken from `X-Forwarded-For` when the request comes from a proxy in a private network. If there is
  also a proxy with a public address in front (e.g. Cloudflare), list its IPs / CIDR ranges in the `TRUSTED_PROXIES`
  environment variable (comma separated). Otherwise that proxy is what gets banned.
