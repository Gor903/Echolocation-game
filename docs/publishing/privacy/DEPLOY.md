# Hosting the privacy policy

Served by GitHub Pages at **https://gor903.github.io/Echolocation/privacy/**,
next to the level packs. `publish.yml` copies `index.html` and `style.css`
to the public repository on every merge that changes them
(`docs/REPOSITORIES.md`), so merging an edit is the deploy. Nothing to log in to.

The URL must outlive publication: a 404 on the privacy policy is grounds
for removal. It lives as long as `Gor903/Echolocation` stays public with Pages on
(Settings > Pages > Source: GitHub Actions).

Check after a change:

```sh
curl -sS -o /dev/null -w '%{http_code}\n' https://gor903.github.io/Echolocation/privacy/            # 200
curl -sS https://gor903.github.io/Echolocation/privacy/ | grep -o 'Effective date</dt>[^<]*<dd>[^<]*'  # today's date
```

Until 19 Dec 2026 the page was on Cloudflare Workers
(`echolocation-privacy.gor-beglaryan-rw.workers.dev`, `wrangler.jsonc`), which
needs a human `wrangler login` for every redeploy. That copy is stale and no
longer linked.
