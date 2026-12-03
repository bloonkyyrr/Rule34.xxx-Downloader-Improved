# Rule34.xxx Downloader v.1.0.6

fork from DaxEleven

A Windows desktop app for downloading content from **rule34.xxx**, **rule34.gg**, **rule34.us**, **rule34.world** and **rule34archive.com**. It saves images, GIF animations and videos, and can search and download from all five sites **at the same time** instead of one after another.

### Download: Is in Latest Releases

###### Requires [.NET Framework 4.8 (runtime)](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48) — 4.8.1 also works

---

## Features

- **Five sites, one button.** Tick the sites you want under `Download from` (rule34.xxx is on by default), type your tags and press **Download**. Every ticked site runs in parallel; a site that fails or has no results is reported and the others keep going.
- **API or HTML parsing per site.** rule34.xxx can use the official API (recommended) or the HTML parser as a fallback. rule34.gg can use its API with an `X-API-Key` or the HTML parser. rule34.us is parser only. rule34.world and rule34archive.com use their JSON API (no authentication required).
- **Bulk download.** Posts are fetched and saved several at a time instead of one by one, and downloads are no longer padded with fixed per-post delays. The number of posts handled simultaneously is set in Settings (1–8, default 4).
- **Fast search.** A search asks each site for its result count once, so you get the count immediately and only the listing you actually download is fetched.
- **Media selection.** Choose a result limit, or "Download every available post", and pick whether images, GIF animations and video are included. Excluded formats are skipped and do not count toward the total.
- **Filters.** Exclude tags with `-tag` in the query, use `*` wildcards, plus a tag blacklist (defaults to `ai_generated`) and an optional per-file size limit in MB.
- **Pause / resume** applies to every running site, and a live status line shows overall progress.
- **Download history.** Every session is logged and can be reviewed in the history window.

## Search syntax

Searches use the same syntax as the sites themselves:

- `tag1 tag2` — posts that have all of the tags
- `-tag` — exclude posts with that tag, e.g. `tomb_raider -dickgirl -zoophilia`
- `rainbow *` — wildcard, matches every tag starting with `rainbow`

## Settings

- Search source and API credentials (rule34.xxx user ID + API key, rule34.gg API key)
- rule34.gg source: API or HTML parser
- Tag blacklist (space-separated)
- Optional maximum file size
- Posts downloaded at once (1–8)

---

While using a specific filter (e.g., `rating:safe`) can yield safe content, the application primarily provides access to erotic and/or pornographic material. Use it at your own risk and in compliance with the laws of your country.

---

# Screenshots

![image](https://github.com/user-attachments/assets/1dc1a85a-112c-412b-9292-faa08fa841b8)

![image](https://github.com/user-attachments/assets/1d777982-57a4-42d4-a352-d02200e83a54)
