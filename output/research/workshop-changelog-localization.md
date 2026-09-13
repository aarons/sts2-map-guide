# Localized Workshop changelogs

Investigated 2026-09-11. No Workshop uploads or changelog edits were submitted.

## Finding

Localized changelogs cannot currently be implemented with a **verified** write
operation in our Steamworks.NET adapter. This is a limitation of the API surface
we have verified, not evidence that Steam's website lacks the feature.

Valve documents `SetItemUpdateLanguage` as selecting the language of the title
and description. `SubmitItemUpdate` accepts one optional change-note string;
neither it nor its result identifies an existing changelog entry to translate.
Submitting a note with each listing update is therefore not a verified way to
attach multiple translations to the same release entry. It could create extra
history entries instead.

Sources:

- [SetItemUpdateLanguage](https://partner.steamgames.com/doc/api/ISteamUGC#SetItemUpdateLanguage)
- [SubmitItemUpdate](https://partner.steamgames.com/doc/api/ISteamUGC#SubmitItemUpdate)
- [SubmitItemUpdateResult_t](https://partner.steamgames.com/doc/api/ISteamUGC#SubmitItemUpdateResult_t)
- [Documented IPublishedFileService methods](https://partner.steamgames.com/doc/webapi/IPublishedFileService)
- [Steam's public API registry](https://api.steampowered.com/ISteamWebAPIUtil/GetSupportedAPIList/v1/)

The documented web-service methods and the unauthenticated API registry did not
expose a changelog translation write operation either. The public
[Map Guide changelog](https://steamcommunity.com/sharedfiles/filedetails/changelog/3796995909)
contains entries identified by Unix timestamps, but does not expose the owner's
editing controls when signed out. An attempt to inspect the signed-in editor
through the available browser tools failed, so its save request and authentication
requirements remain unverified.

## Current uploader

- `SteamWorkshopClient.UploadContent` submits `settings.changeNote` once, together
  with the content and release fingerprint.
- `UploadListing` submits title and description with an explicit language and a
  null change note.
- The fingerprint lets the publisher reconcile a successful content upload after
  a lost response without submitting its changelog again.
- Steam initialization authenticates the native adapter. The uploader currently
  has no authenticated Steam Community HTTP client.

## Proposed C# extension, pending editor verification

Keep the content upload as the operation that creates the release entry. Add a
separate changelog client that updates translations on that exact entry. If the
editor uses a Community-only endpoint, the C# executable can use `HttpClient`,
but its supported authentication mechanism must first be established; native
Steam initialization alone should not be assumed to authenticate those requests.

Before implementing the adapter, inspect an owner's editor to establish:

1. The read and save endpoints, HTTP methods, language representation, and entry
   identifier; whether saving one language preserves all other languages.
2. How to identify the entry created by our content upload without relying only
   on whichever entry happens to be newest.
3. How to read back both the saved text and its actual language, so English
   fallback cannot be mistaken for a successful translation.
4. The authentication requirements and whether the interface is supported for
   external clients.

Once verified, freeze per-language notes with the prepared release, validate them
before any uploads, show them in dry-run output, and reconcile each translation
against the remote entry before retrying. Tests should cover unchanged listing
text with changed notes, retries after a lost response, partial translation
failures, language fallback, and preservation of the single release entry.

The localization generator, existing bilingual `settings.changeNote`, and live
publishing behavior remain unchanged pending that verification.
