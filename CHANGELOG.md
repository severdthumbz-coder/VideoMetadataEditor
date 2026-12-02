# Changelog

All notable changes to Video Metadata Editor are documented here.

## v1.4.0 Build 187 — Cancel review-queue embeds; silent failures in copy/move/write now logged; network shares

**Review queue: an embed can be cancelled**
- While a match is being embedded, the review window's button reads "✕ Cancel embed". Clicking it stops the lookup or the write.
- The write goes through a temp copy, so a cancelled file is left unchanged and stays in the queue. The log and status bar say so.
- Before, an approval couldn't be stopped once started.

**Failures that used to leave no trace are now logged**
- **Incomplete copies:** a copy or move that failed its size check, was cancelled or broke part-way is removed. If it can't be removed, the log now gives the file to delete. Before, a half-copied file could be left at the destination silently.
- **Subtitles:** a subtitle that couldn't be moved or copied with its video is now named in the log.
- **Unreadable files:** a file that couldn't be read when added to the Files panel is now named in the log, with the reason.
- **Embeds:** a backup left for recovery, and a post-write check that couldn't read the file back, now leave a debug line.
- The remaining empty error handlers clean up temp files or are optional checks. They're left as they were.

**Network shares**
- For a file on `\\server\share`, the free-space check used to throw (it only understood drive letters), so every embed there skipped the safe temp-copy write and wrote in place.
- Free space is now read for shares too, so they get the temp-copy write like local drives. Note: this copies the file over the network, so it's slower than the old in-place write.
- If free space can't be read at all, the copy goes ahead. A full share still falls back to the in-place write.

## v1.4.0 Build 186 — Movie searches that find nothing on TMDB try again

**"The 'Burbs (1989)" found the wrong film**
- The search "The 'Burbs 1989" got no results from TMDB, so the only movie results were OMDb's, and the first was a different title (tt20451068).
- The right film (TMDB 11974, tt0096734) could only be found by its ID.
- A leading apostrophe plus the year in the search text is what trips TMDB up.

**When a TMDB movie search finds nothing, VME now tries, in order:**
1. The same text without apostrophes ("The Burbs 1989").
2. The title with the year as a filter instead of in the text ("The 'Burbs", 1989), then without apostrophes.
3. The title without the year.

The first one that finds anything is used, and the log says which ("TMDB found nothing for … — found 1 with …"). Searches that already find something are unchanged. This applies to manual searches, auto-embed and the review queue.

## v1.4.0 Build 185 — Undo checks the file; the review queue survives a restart; the log is written in the background

**Undo checks it's putting back the same file**
- VME now records each file's size when it renames or moves it.
- When you undo, History checks the file now at that spot. If its size is different, VME asks before putting it back. A different size is expected if you've embedded new tags since, but it can also mean a different file now has that name.
  - **Yes:** put those back too.
  - **No:** leave those and put back the rest. The skipped list says "has changed since (12.3 MB then, 12.4 MB now)".
  - **Cancel:** do nothing.
- Entries recorded by older builds have no size and are undone as before.

**The review queue survives a restart**
- Watch-folder files waiting for you to pick a match are saved in `review.json` next to the EXE.
- When VME starts and the file is loaded into the Files panel again, it goes back in the review queue with the same candidates and choice. The log says "still waiting from last session".
- It isn't searched again.
- A file is dropped from the queue when:
  - it has been identified since (it has a TMDB or IMDb ID),
  - it no longer exists, or
  - it has been waiting more than 60 days.

**The log file is written in the background**
- Log lines used to be written to the file one at a time, on whichever thread logged them (often the UI thread), and flushed each time. Now they're queued and written in batches by a background thread, in the same order.
- Errors are still written straight away, so a crash's last lines reach the file.
- The Log tab adds lines from other threads in one pass instead of one call per line.
- The "Showing X of Y" count is kept as a running count. It used to recount every entry for each new line while a filter was on.

**Also**
- BtbN's rolling ffmpeg build shows as "ffmpeg daily build 2026-12-01" instead of "ffmpeg latest".

## v1.4.0 Build 184 — Downloaded tools are checked before they're installed

**Downloads are checked against the publisher's checksum**
- VME downloads ffmpeg/ffprobe, MKVToolNix, fpcalc and 7zr.exe and then runs them. Until now it installed whatever arrived.
- Each download is now checked against the SHA-256 its publisher lists, before anything is replaced:
  - **ffmpeg (BtbN), fpcalc (Chromaprint), 7zr.exe:** the SHA-256 GitHub gives for each release file.
  - **ffmpeg (gyan.dev):** the `ffmpeg-release-essentials.zip.sha256` file next to the zip.
  - **MKVToolNix:** the `.sha256` file next to each `.7z`. It's checked before the old install is removed.
- **If the checksum doesn't match**, nothing is installed, your current copy is kept, and the message says to try again later. The log shows both checksums.
- **If the publisher gives no checksum** (an old GitHub upload, or the checksum file can't be fetched), the install goes ahead as before and the log says it wasn't verified.
- A verified download says so in the log (category Tools).

**7zr.exe now comes from 7-Zip's GitHub releases**
- 7-zip.org's download page links there, and GitHub gives a checksum. If GitHub can't be reached, the 7-zip.org link is used as before.

**Also**
- The BtbN ffmpeg picker no longer treats "lgpl" builds as "gpl" ones.
- "Check all for updates" followed by Download keeps the checksum from the check.

## v1.4.0 Build 183 — IMDb rating after artwork lookups; disk space across parallel embeds; one format list

**An embed could get TMDB's rating instead of IMDb's (since build 181)**
- Lookups are cached for the session. An artwork-only lookup (Files panel posters) skips the IMDb rating to save OMDb requests.
- If that ran first, a later embed of the same title got the cached copy, with TMDB's score.
- The same happened with a poster download that an earlier lookup had skipped.
- Now, when an embed takes a cached lookup, the IMDb rating and the poster are filled in if they're missing.

**Cached lookups can no longer be changed by the code that uses them**
- Every caller now gets its own copy of a cached lookup.
- Before, an embed that set artwork or MPA "NR" also changed the cached copy, which the next lookup of the same title then received.

**Disk space is set aside across parallel embeds**
- An embed copies the file to a temp file first. Each embed used to check free space only for itself, so up to 6 running at once could all pass and then fill the drive together.
- Space is now set aside from the check until the copy finishes, so the next embed's check counts it.
- An embed that doesn't fit falls back to the in-place write, as it did before when a disk was full. The message says how much space other files being written need.

**One list of video formats**
- Seven hand-copied extension lists are now one: `MediaFormats`. What's accepted where is unchanged:
  - Files panel, watch folder, drag-drop and recovery: mp4, mkv, mov, wmv, m4v, webm.
  - Library and Duplicates: those six, plus avi.
  - Media Health: every container.
- Loading an AVI from the Library into the Files panel used to do nothing at all. Now the status bar and the log say why: VME can't write tags into AVI, so remux it to MKV or MP4 first.

## v1.4.0 Build 182 — Robustness and safety fixes from the build 181 audit

**ffprobe and mkvpropedit can no longer hang VME**
- Track reads (ffprobe) now stop after 90 seconds and the file is treated as unreadable. The log says so, and the library scan moves on.
- mkvpropedit now stops after 5 minutes and the write is reported as failed, so the usual checks and rollback take over.
- Before, a damaged file or an unresponsive network drive could stall the track pass or an embed indefinitely.
- Cancelling still works exactly as before.

**Dropping a big folder no longer freezes the window**
- The dropped folder is now listed in the background, and subfolders you can't open are skipped instead of aborting the drop.
- Adding files (drop, Add Files, Library → Load into Files, watch folder) now reads at most 4 files at a time. Before, every file started its own read at once.
- A file that's already waiting to be read isn't queued a second time.

**Downloaded subtitles stay in the video's folder**
- The language code and file extension come from OpenSubtitles, so they're now checked before they become part of the file name.
- An unexpected language code is left out of the name, and an unexpected extension becomes .srt.
- The final path must sit inside the video's folder.
- Normal names are unchanged: Movie.en.srt, Movie.pt-BR.forced.srt.
- Also fixed: if a subtitle with the same name already existed and the format arrived as ".srt", choosing a numbered name (_1, _2…) looped forever.

## v1.4.0 Build 181 — Auto-embedded files show what was written; real IMDb ratings

**After an auto-embed, Raw Data showed blanks**
- The watch folder's auto-embed (and the review queue and TV Batch) did write the TMDB ID, the IMDb ID and a rating. The check after writing confirms them, and the Library row was refreshed from the file.
- But the **Raw Data** form shows a file's pending edits, and those were only refreshed by a manual embed. For a watch-folder file they were a copy taken when the file arrived: the release group's title and year, no IDs, no rating. So after an auto-embed the form looked as if nothing had been written.
- **Risk:** pressing Apply + Embed on that form would have written the blanks back over the correct values.
- **Fix:** every write path now refreshes the form from what's actually in the file. If the file is selected, the form updates at once.

**The rating is now IMDb's**
- The rating VME writes is labelled IMDb, but it came from **TMDB's user score** on every path, manual lookups included. The two often differ by half a point or more.
- When an OMDb key is set, every TMDB lookup now fetches the real IMDb rating and vote count from OMDb. For episodes it's the episode's own IMDb rating, where TMDB often fell back to the whole series' score.
- If OMDb has no rating yet (brand-new titles) or can't be reached, TMDB's score is kept. The log says which was used ("IMDb rating for X: 7.4 (12,345 votes) — replaces TMDB's 6.9").
- Artwork-only lookups don't spend OMDb requests. Free OMDb keys allow 1,000 requests a day, and results are cached for the session.

**Also**
- Auto-embed and the review queue fill MPA "NR" when TMDB has no US certification, as a manual lookup always did.
- Library Watch logs when it starts after the library scan, and how many existing files it knows. Build 180's first start was silent.

---

## v1.4.0 Build 180 — Library Watch no longer re-adds the whole library at startup

Found in the 2026-11-21 activity log: title lookups were timing out after 20 seconds.

**What happened**
- Library Watch knows which files are "already there" from the Library's file list, and it starts at launch. That list is empty until the library has been scanned.
- The startup library scan is skipped if VME is busy at that moment, and this time it was, still loading the watch folder into the Files panel.
- So the watcher started knowing nothing. Its first poll, a minute later, reported **all 4,409 library files as new arrivals** (11:39–11:50).
- For each one, VME re-read the tags and artwork and started a separate ffprobe track read, with no overall limit. That saturated the disk and the thread pool, so title lookups were still timing out at 12:18.
- The underlying ordering bug is old, but before build 175 there was no track read per file, so the cost was much smaller.

**Fixed**
- **Library Watch waits for the library.** It only starts once the library has been scanned, so it knows every existing file. The log says when it's waiting.
- **The startup library scan waits instead of being skipped** if VME is busy loading the watch folder. It waits up to 4 minutes, then scans.
- **Files Library Watch does add are throttled:**
  - at most two tag reads at a time;
  - their track reads are gathered for a few seconds and run as one pass with the usual per-drive limit, instead of one ffprobe pass per file.
- **Film titles no longer decide the log level.** "12th Fail (2023).mp4 added" was logged as an **error**, "Missing (2023)" as a warning and "A Complete Unknown" as a success. File names and quoted titles are now ignored when VME works out the level and category of a line, and the Library Watch line is written with an explicit level.

Tests added for title-proof log classification (12th Fail, Missing, A Complete Unknown, a file with "Copy Error" in the title, and real failures still logged as errors).

---

## v1.4.0 Build 179 — Guided tour covers builds 174–178

- The guided tour (Help → replay, or first run) now covers the recent features:
  - **Move / Copy:** the preview before anything moves.
  - **Library:** the Show, Audio and Subs filters and Load into Files.
  - **Health Check:** fixes are verified before they're kept.
  - **New step, Watch folder & the review queue:** opens Settings → Library, where auto-embed lives.
  - **New step, Log & History:** the activity log, and undoing renames and moves.
- 10 steps, up from 8.

---

## v1.4.0 Build 178 — Review queue for watch-folder auto-embed

The last of the safety builds (173–178). With **auto-embed** on, clear-cut matches are still embedded the moment a file arrives. Anything VME can't be sure about now waits for you with the candidates side by side, instead of being guessed or silently left behind.

**What went wrong before**
- **Movies from release groups were never matched.** Auto-embed skipped any file that already had a title and year, which is exactly what release groups put on their MP4s (e.g. "Auto-embed skipped: 'One.Last.Shot…' already has metadata"). They sat yellow until you searched by hand.
- **Ambiguous titles were guessed.** The match check compared titles only. Two TMDB entries called "One Last Shot" (2026) both scored 100%, so auto-embed would have taken whichever TMDB listed first. Here, that was the one you rejected.
- **A near-exact title ignored the year completely,** so a 1975 film could be embedded into a 2026 file with the same name.
- **New files that arrived during a batch or copy were never auto-embedded.**

**Now**
- **"Already tagged" means it has a TMDB or IMDb ID.** A bare title and year from the release group no longer counts, so those files are matched like any other.
- **Embedded straight away** only when exactly one result clearly fits:
  - it passes the confidence threshold;
  - its year agrees with the filename (one year either way allows for festival vs. release dates);
  - no other result has the same title and year (or, when the filename has no year, the same title at all).
- **Sent to the 🗂 Review queue** with the candidates:
  - same title and year (One Last Shot);
  - same title, no year in the filename (Dune 1984 / 2021);
  - two shows with the same name (Doctor Who 1963 / 2005);
  - a weak title match, or a year more than one off;
  - a show that's right but whose episode isn't on TMDB yet.
- **TV shows use your library:** if you already have episodes of one of the same-named shows, new episodes go to that one automatically.
- **Arriving during a batch or copy:** auto-embed now waits for it to finish (up to 30 minutes).
- If TMDB's year-filtered search finds nothing, VME searches again without the year before giving up.

**The review queue**
- A **🗂 Review (n)** button appears in the toolbar while files are waiting.
- It opens a window listing the files, each with why it's there. Next to it are the candidates, each with poster, title, year, TMDB/IMDb ID and overview, and the most likely one preselected.
- **✓ Embed this match** (or double-click a candidate) fetches the full details, embeds and renames, exactly as auto-embed would. It's logged as an operation.
- **🔎 Search myself** selects the file and opens Retrieved Data. **Skip** takes it off the queue and leaves it highlighted in the Files panel.
- The window is modeless, so files keep arriving while it's open. Files that leave the Files panel (moved, removed, cleared) leave the queue.
- **Settings → Watch folder → "Always let me choose movies"** sends every movie to the queue (episodes are still auto-embedded). Off by default.

**Log**
- Each auto-embed is one operation: what it searched for, what it matched and why, or why it went to the queue, with the candidate list (title, year, TMDB/IMDb ID) in the details.

Tests added for every decision rule: same title and year → review; one clear match → embed; the filename year choosing between same-named films; no year → review; one year off is fine, far off is reviewed; weak match → review; no match; "always let me choose movies"; same-named shows → review unless the library already knows which; release-group title and year not counting as identified; title normalisation.

---

## v1.4.0 Build 177 — A trailing space no longer fails an embed

Fixes found in the build 176 activity log.

**Whitespace in metadata**
- "One Last Shot" failed to embed three times in a row. The lookup returned the title as `"One Last Shot "` with a trailing space. MP4 stores it trimmed, so the post-write check read back "One Last Shot", decided the write hadn't worked, and VME:
  - retried without artwork;
  - fell back to an in-place write and retried it twice;
  - reported "TagLib# cannot write tags to this … container variant";
  - offered a remux that the file never needed.
- Every text field is now cleaned before writing:
  - stray spaces, tabs, line breaks and non-breaking spaces become single spaces, and the ends are trimmed;
  - invisible characters such as zero-width spaces are removed;
  - the synopsis keeps its paragraphs.
- What's written is exactly what's checked, and the rename uses the cleaned title too. The log notes which fields were cleaned (detail level).
- The post-write title check also ignores differences that are only whitespace or letter case.

**Remux MP4 → MP4 keeps the cover**
- The write-fix remux (MP4 → MP4) used ffmpeg's default stream selection, which dropped the cover art. Your log shows "cover art" before and gone after. It now keeps every stream, as Fix Faststart does: cover art, all audio and all subtitle tracks. Remux from MKV/AVI to MP4 is unchanged.

**Log**
- "Tag write failed — falling back to in-place write" is now a **warning**, because VME is still trying. Only the final "all write methods failed" is an error.
- "Retry 2/3" and "In-place write" lines are categorised as Embed.

Tests added for whitespace cleaning (titles, synopsis paragraphs, invisible characters, which fields changed), a real MP4 write of a title with a trailing space (succeeds first time, stored clean), the fallback/final-failure log levels, and an MP4 → MP4 remux of the multi-stream sample keeping cover art and every track.

---

## v1.4.0 Build 176 — Watched files are read only once they've arrived; the library cache keeps every folder

Fixes found in the first build 175 activity log.

**Watched files: wait until the copy has finished**
- Library Watch reported files the moment a Move into the library *started*. VME then read tags and tracks from half-copied files: "Tracks couldn't be read" for all three moved movies, about a minute before the move finished. The Files-panel Watch Folder had the same gap, and with auto-embed on it could embed a file that was still downloading.
- Both watchers now wait until the file has finished arriving before reading it:
  - nothing is still writing it (it can be opened while denying writers);
  - its size has stopped changing.
- While waiting, the log says "waiting for ⟨file⟩ to finish copying". One waiter runs per file, even though the watcher re-reports it.
- The Files-panel watcher no longer logs "Watch folder: ⟨file⟩" for files VME itself just renamed in that folder. It only logs files it actually adds.

**Library cache: every library folder is kept**
- The scan cache held one folder at a time. With two library folders (e.g. Movies + TV Shows), scanning the second replaced the first in memory. As a result:
  - the scan's "N from cache, N read from disk" only counted the last folder (your log: "4394 file(s) — 1143 from cache, 0 read from disk");
  - track info read for the first folder couldn't be stored, so it would be read again on every start;
  - embeds in one folder were written into the other folder's cache file;
  - every rescan reloaded the folders from disk alternately, dropping unsaved in-memory updates.
- Each library folder now keeps its own cache for the whole session, and each file is routed to the folder that contains it. Saving only prunes folders whose files are in the list, so a library drive that's offline keeps its cache. Entries that ended up in the wrong folder's file are cleaned out on the next save.
- The scan status now counts cache hits and disk reads across all folders, and the log has one line per folder.
- **Clear Cache** clears every library folder's cache, not just the primary one, and track info is read again.
- A failed cache save is now a warning in the log instead of silent.

**Track pass**
- Reads as many files at a time as the drive handles well: 2 on a hard drive, up to 8 on an SSD. Build 175 always read 3.
- Progress is shown next to the Library filters ("🔊 Reading audio/subtitle tracks… 1,240 left"). The log gets a progress line about every 10%, and the cache is saved during long passes so a first pass isn't lost if VME is closed.
- A single file from Library Watch gets one result line instead of an operation start and finish.

**Log**
- The embed pipeline's "Writing tags / Copying to temp / Embedding tags / Applying / Done" lines are categorised as Embed. "Copying to temp" was being shown as Copy/Move. "Done:" counts as a success, "size verified" as Copy/Move, and the drive-profile line as Files.
- A Move/Copy no longer shows a second, 2 ms "Moved 3 file(s)" operation inside the real one.
- History lines for moves show the destination folder ("The Eyes (2026).mp4 → A:\Movies") instead of the same name twice.

Tests added for file readiness (being written, empty, missing, waiting while a copy grows, giving up) and the multi-folder cache (both folders persist, saving one never empties the other, offline folders keep their cache, files outside the library aren't cached, "Movies" doesn't claim "Movies 4K", Evict and Clear cover every folder).

---

## v1.4.0 Build 175 — A detailed activity log, and audio/subtitle tracks in the Library

**Activity log (Log tab)**
- Every line now has:
  - the time to the millisecond;
  - a level: Error, Warning, Success, Info or Detail;
  - a category: Rename, Copy/Move, Library, FFmpeg, Search, Embed, TV, Health, History, Watch, Trakt, Subtitles, App…;
  - the file it's about, and how long the step took when it was timed.
- **Operations are timed and grouped.** These log a start line, everything they did, and a finish line with the result and duration:
  - Batch Rename, Batch Process, TV Batch, Move/Copy;
  - library scans, the background track pass, duplicate scans;
  - Fix All Issues, Fix Faststart and History undo.
  Select any line and click **Show this operation**, or double-click it, to see only that run.
- **New detail in the log:**
  - every ffmpeg run, with the full command line, exit code and time; failures include the end of ffmpeg's output;
  - the stream layout before and after each Fix Faststart and Remux;
  - every metadata lookup: endpoint, time, size and outcome, with API keys masked;
  - every change recorded in History, with both full paths;
  - startup: version, Windows, .NET, culture, app folder, and which ffmpeg/ffprobe/mkvpropedit was found;
  - crashes and background errors, with the full exception.
- **Details pane:** select a line to see its full time, level, category, operation, duration, file path, and any detail such as an exception, command line or probe result. Copy it, show the operation, or show the file in Explorer.
- **Filters:**
  - level checkboxes and a one-click "Problems only";
  - category, and a search across messages, files and details;
  - the operation filter, and Reset filters;
  - a count line shows how many entries are shown and how many are errors or warnings.
- **Copy shown / Export…** saves the entries currently shown, oldest first, to a `.log` file with a header.
- **Log files:** each day is written to `logs\VME_yyyy-MM-dd.log` next to the EXE, so a session can be read after a restart or attached to a bug report. Files older than 14 days are removed at startup. **📂 Log files** opens the folder. `logs/` is in `.gitignore`.
- The 164 existing log calls are kept. Their level and category are worked out from the text: "3 succeeded, 0 failed" is a success, "2 succeeded, 1 failed" is a warning, "WRITE FAILED" is an error.
- The empty Duplicate Groups box no longer takes up space at the bottom of the Log tab when there are no results.

**Audio and subtitle tracks in the Library**
- Two new columns:
  - **Audio**, e.g. "2 · EN, JA";
  - **Subs in file**, e.g. "3 · EN, ES, FR [F]".
  Hover for one line per track with language, codec and the forced flag. The old sidecar column is now headed "Subtitle files".
- Tracks are read in the background after a scan, after the posters, three files at a time with ffprobe, or ffmpeg if ffprobe isn't there. Files in the tab you're looking at go first.
- Results are stored in the scan cache, so only new or changed files are read again. Older caches simply read every file once.
- Files added by Library Watch are read as they arrive.
- If FFmpeg isn't installed, the Show filter's tooltip and the Log say so.
- **Two new filters** next to Show. They work with the tab, the text filter, the Show filter, Load into Files and the TV tree:
  - **Audio:** any language in the library (with counts), or 2+ audio tracks;
  - **Subs:** a language, "No subtitles at all", or "No ⟨language⟩ subtitles". These count subtitles inside the file and sidecar files next to it, e.g. `Movie.en.srt`.
- Language codes are normalised, so `eng`, `en`, `en-US` all match English, and MKV's `fre`/`ger`/`chi` match French, German and Chinese.

**History**
- After a partial undo, History shows "1 of 3 file(s) still to put back" and marks the entry "partly undone".
- A retry only touches the files that are left.

Tests added for log level and category classification, the log file format, operations (timing, tagging inside parallel workers, failure and cancel, nesting), History batches as operations, log pruning, track encoding from ffprobe and ffmpeg output, the forced flag and bibliographic language codes, track display, the Audio and Subs filters including sidecars, filter options, tracks surviving the scan cache, and partial undo with retry.

---

## v1.4.0 Build 174 — Preview before changes, and a History you can undo from

Second of the safety builds.

**Preview before changes**
- **Batch Rename** shows every file's current name next to its new name before anything is renamed. It flags:
  - names already taken (the file would get " (1)");
  - two files in the batch that would get the same name;
  - renames that are blocked (e.g. a TV episode matched to a movie, or auto-rename turned off).
  The preview uses the same planning code as the real rename, so what you see is what happens.
- **Move and Copy** show each file and its destination (including Smart Organisation folders) and flag files that already exist there, saying what the conflict setting will do: overwrite, skip, keep the newer one, or add " (1)".
- **"Show only files that need attention"** narrows a long preview to the problems.
- On by default; turn it off under Settings → Behaviour → "Preview changes before Batch Rename, Move and Copy".
- Batch Process and TV Batch can't be previewed, because they look up metadata as they go. Their renames are fully recorded in History.

**History**
- Every rename, move, copy, extension fix, faststart and remux is recorded in `history.jsonl` next to the EXE and kept between sessions. That includes Batch Rename, Batch Process, TV Batch, single-file Apply + Embed + Rename, Move/Copy, Duplicates moves, Fix All Issues and Fix Faststart. Each operation is one entry ("Batch Process — 38 embedded, 12 renamed"), with every file listed underneath.
- **Log → 🕘 History** lists everything, newest first.
- **Undo any time, even after restarting.** Renames, moves and extension fixes can be undone:
  - files go back to their original names and folders, with subtitles, `.nfo` and artwork that share the name;
  - folders are recreated if needed;
  - **nothing is ever overwritten**: a file that has moved since, or whose old name is now taken, is skipped and listed;
  - a partial undo can be retried;
  - case-only renames ("the matrix.mp4" → "The Matrix.mp4", one file to Windows) undo correctly too;
  - the Files panel and Library are updated to the restored paths.
- Copies and in-place rewrites (faststart, embed) are recorded but not undoable from History. Undo Batch and Undo Last Embed still cover embeds in the current session.
- The history keeps the last 500 operations. A damaged line is skipped, not fatal. `history.jsonl` is in `.gitignore`.

Tests added for history recording (including parallel workers), undo with sidecars, never-overwrite, missing files, case-only renames, folder recreation and damaged history lines.

---

## v1.4.0 Build 173 — Every rewrite is verified before it's kept

First of the safety builds (173–176). The Fix Faststart bug went unnoticed because nothing checked the rewritten files, and nothing in CI touched real video.

- **Stream verification.** Fix Faststart (and Fix All Issues) and Remux now probe the original and the new file and compare them: same video, audio and subtitle tracks, same languages (an `eng` + `jpn` file must still have both), same cover art, and duration within 1 second. If anything is missing, the new file is discarded, the original is left untouched, and the reason is shown, e.g. "Verification failed — audio tracks: 2 before, 1 after; cover art was lost". Successful fixes report what was verified, e.g. "verified: 1 video, 2 audio (eng, jpn), 1 subtitle (eng), cover art".
- **ffprobe.** The FFmpeg download in Settings → External Tools now also installs `ffprobe.exe`, the most reliable way to read a file's tracks. Click Download/Update once to get it. Without it, VME reads the same information from `ffmpeg -i`, so existing installs are protected too.
- **Fix: Remux to MKV failed for MP4s with subtitles** (since build 168). MP4 text subtitles (`mov_text`) can't be stored in MKV; they're now converted to SRT. Only real video tracks are copied: an MP4's cover art would otherwise become a bogus second video track in the MKV, so it's left out (re-embed artwork afterwards; MKV covers go in via MKVToolNix). An MKV remux that comes out short is discarded. An MP4 remux, already a candidate you review, now says if anything wasn't carried over.
- **Cancel during a check** never leaves temp files behind.
- **Tests on a real file.** A 12 KB sample (`Assets/multistream.mp4`: video, English + Japanese audio, English subtitle, cover art, moov at the end) is now run through Fix Faststart and Remux in tests, which assert every track survives. Tests also prove the checker catches the exact damage the old Fix Faststart did, using captured ffprobe output.

**CI note:** the real-file tests need FFmpeg on the build machine. Add an FFmpeg install step and `VME_REQUIRE_FFMPEG=1` to the workflow (see the build notes). Without them, those two tests skip themselves instead of failing.

---

## v1.4.0 Build 172 — Find titles missing a poster or metadata

A faster way to find the blank entries in a large library, instead of scrolling for them.

- **New "Show" filter on the Library tab**, next to the text filter:
  - **All titles**
  - **🖼 Missing poster**: no artwork embedded in the file
  - **🏷 Untagged (no metadata)**: no IMDb, TMDB or series ID and no genre or synopsis, meaning metadata was never fetched. The title alone doesn't count, since VME falls back to the filename.
  - **⚠ Needs attention**: either of the above
- **Works with everything else.** It combines with the tab and the text filter (e.g. Untagged + "2019"), and applies to the TV tree, which then shows only shows with flagged episodes.
- **⤵ Load into Files (n)** appears when a filter is active. It loads every title in the filtered list into the Files panel, in name order, ready to fetch and re-embed. It asks first above 50 files.
- **Fixed titles drop off the list** as soon as you embed them, and their new poster is cached right away.
- **No false alarms while posters load.** A title only counts as missing a poster once VME has actually checked it. The filter's tooltip shows the totals ("37 missing a poster · 12 untagged"), plus how many posters are still being checked.
- Tests added for the untagged and missing-poster rules.

---

## v1.4.0 Build 171 — Automatic poster-thumbnail cleanup

Build 170's poster thumbnails are keyed by each file's path, size and modified time. Re-embedding, renaming, moving or deleting a file therefore left its old thumbnail behind, and the `thumbs\` folder only ever grew.

- **Automatic cleanup after each library scan.** Once posters have loaded, VME removes thumbnails (and "no artwork" markers) that no current library file uses. The Log reports how many were removed and how much space was freed.
- **Safe by design.**
  - It only runs when every library folder, main and extra, was reachable. If a drive is unplugged, its files are missing from that scan and their thumbnails are kept.
  - It skips cancelled scans, and never runs with an empty file list.
  - It only deletes `.jpg` and `.none` files it created in `thumbs\`.
  - Anything removed by mistake is simply rebuilt the next time it's needed.
- Tests added for thumbnail keys and stale-file selection.

---

## v1.4.0 Build 170 — Faster posters, tidier Files panel

**TV show posters took a long time to appear.** There were three causes:

- **Artwork wasn't cached.** The library cache stores every field except artwork, so every launch re-opened every video (4,000+ files on a USB drive, in this library) just to read its cover, movies included, before reaching the TV shows. Posters are now stored as small (~160 px tall) JPEG thumbnails in a `thumbs\` folder next to the EXE, with a tiny marker for files that have no artwork. After the first run, posters load from these few-KB files on the local disk. The cache key includes each file's size and modified time, so re-embedding new artwork produces a new thumbnail. Thumbnails are display-only; NFO export, embedding and the Files panel still read full artwork from the video. Clear Library Cache clears them too.
- **The TV tree wasn't told when a poster arrived.** It copied each show's artwork when it was built and only rebuilt when something else changed (tab, filter, sort). Posters now appear as soon as they load, without rebuilding the tree, so expanded shows stay open.
- **Load order.** Artwork now loads in priority order: the tab you're viewing first, and one episode per TV show early, so every show gets a poster quickly.

Also fixed: on a rescan, artwork was assigned to the scan's copy of a row instead of the row on screen, so some covers never appeared until restart. Library memory use also drops, because rows hold a thumbnail instead of full-size artwork.

**Files panel order.** Files are read in parallel and were added as each read finished, so the order was effectively random (E08, E02, E01…). Files are now placed in natural name order as they load, so Episode 2 comes before Episode 10, matching Windows Explorer. Separate groups (separator lines) keep their own order.

Tests added for natural ordering.

---

## v1.4.0 Build 169 — Fix All Issues now shows what it's doing

Health Check's 🔧 Fix All Issues button often looked like it did nothing. Two reasons:

- **It could be enabled with nothing to fix.** It turned on for any issue, including ones it never handles (unknown container, for example). Clicking it then only changed the status line to "No auto-fixable issues found." It's now enabled only when there's something it can fix, and the button shows the count, e.g. **🔧 Fix All Issues (12)**.
- **When it did work, it was silent.** No confirmation, no red "don't close" banner, no progress, no summary, and the fixed rows weren't updated, so the list looked unchanged.

Now it:
- asks first and lists exactly what it will do (extension renames, faststart fixes, what it will skip and why, including "ffmpeg isn't installed");
- shows the red banner and live progress, as Fix All Faststart does;
- updates each row it fixes;
- ends with a summary dialog listing anything that failed;
- won't overwrite an existing file when correcting an extension.

Both buttons now share one faststart routine.

**Cancel fixed.** Cancelling a faststart run used to leave FFmpeg running in the background with its temp file open, and could leave the red banner up. Cancel now stops FFmpeg, keeps each original intact, and returns the screen to normal.

---

## v1.4.0 Build 168 — Fix Faststart no longer loses streams or files

**Important fix.** Found while checking why two TV shows had no posters.

- **Fix Faststart kept only some streams.** Health Check's Fix Faststart ran FFmpeg without `-map 0`, so FFmpeg kept one video, one audio and one subtitle stream and dropped the rest. Embedded cover art (stored as a picture stream), extra audio languages and extra subtitle tracks were removed from every file it fixed. That's why shows whose episodes had all been fixed lost their poster in the Library. It now keeps every stream (`-map 0`, data streams excluded) along with tags and chapters. **Files fixed by earlier builds don't get those streams back.** Re-embed artwork with TV Batch or Apply + Embed.
- **Fix Faststart could leave a video existing only as a temp file.** It deleted the original first and then moved the fixed copy into place. If the move failed, it also tried to delete the fixed copy. It now checks the output (size within 5% of the original, moov atom first), replaces the original in a single overwrite-move with retries, and only deletes the temp when the original is confirmed present. At every step, a complete copy exists.
- **Startup recovery restores instead of deleting.** A `*.faststart.tmp.mp4` whose original is missing is now recognised as the only copy of that video. VME offers to rename it back, never overwrites an existing file, and leaves it out of the delete prompt. The delete prompt's wording no longer claims originals are always intact.
- **VME's own temp files are ignored.** The folder watcher, Library scan and Health Check now skip `*.faststart.tmp.*`, `*.remux.*` and `.vme_*` files. Before, the watcher treated a faststart temp as a new episode, wrote a `.faststart.tmp.nfo` for it, and the Library counted it.
- **Remux to MKV keeps every track** (all audio, subtitles, attachments, chapters). Remux to MP4 is unchanged; it's a candidate you review before it replaces anything.
- **Duplicate extra library folders.** The same folder could be saved twice, for example by re-adding a folder on a drive that was offline at startup, and it showed as two identical chips. Duplicates (including case and trailing-slash differences, or the main folder) are removed on load and can't be added again.
- **TV show posters** now come from the first episode whose artwork actually loads, then from `poster.jpg` or `folder.jpg` in the show folder.
- Tests added for temp-file detection, mapping a stranded temp back to its original name, and folder de-duplication.

---

## v1.4.0 Build 167 — Clearer advice when a connection is intercepted

Testing build 166 showed the real cause of the OpenSubtitles failure: "The remote certificate is invalid because of errors in the certificate chain: UntrustedRoot." The advice shown with it ("usually temporary, try again") was wrong for that case.

- **Certificate errors get their own message.** When the PC doesn't trust the certificate presented for api.opensubtitles.com, VME now says that something on the PC or network is intercepting the connection and that retrying won't help. It lists the usual causes: web/HTTPS protection in antivirus software, a DNS or ad blocker (AdGuard, Pi-hole, NextDNS, router filter), or an entry in the Windows hosts file.
- It also suggests opening https://api.opensubtitles.com in a browser, where the certificate warning shows who issued the certificate and so which program is responsible.
- Other secure-connection failures keep the "usually temporary" advice.
- Certificate failures are no longer retried automatically. The same certificate comes back every time, so the retry only added a 1.5-second wait.
- Test added using the exact error from the real PC.

---

## v1.4.0 Build 166 — Fixes from the build 165 test pass

Fixes for the problems found when build 165 was tested on a real library.

- **One copy per build.** Launching a build that's already running (a second double-click, or a "Start with Windows" copy already in the tray) now brings the open window forward and exits, instead of starting a duplicate with its own tray icon and its own folder watchers on the same library. Different builds still run side by side, so you can compare versions.
- **OpenSubtitles errors you can act on.** A failed connection used to show only "The SSL connection could not be established, see inner exception." The message now includes the underlying cause, plus a hint that antivirus HTTPS scanning, a VPN or a firewall can block api.opensubtitles.com. Connection failures are retried once automatically.
- **Subtitle problems are written to the Log.** Search errors, download errors and "no subtitles found" now appear in the Processing Log, not just the status bar.
- **Better subtitle matching.** When the exact-file (hash) search finds nothing, VME now searches again by IMDb ID or title before giving up. TV episodes search by the show's title with season and episode, rather than the episode title.
- **Language dropdown** in the Subtitles panel now shows the current language instead of starting blank.
- **Onboarding setting:** turning off "Show onboarding helpers" now hides the ❔ Legend button as well, as its label says. The legend is still on the Help tab. The setting also no longer hides the "Online lookup" heading on Retrieved Data along with its ⓘ.
- **Tour:** the Settings step now opens the page that contains the Behaviour section it mentions.
- Tests added for the clearer error messages and the one-copy-per-build check.

---

## v1.4.0 Build 165 — Ready for a public repository

Housekeeping before making the repository public. No change to how the app behaves.

- **MIT License** added (`LICENSE`). The README already linked to it; the link now works. Third-party components keep their own licenses, listed under Attribution.
- **`.gitignore`** added so build output, IDE files, and personal settings files (`config.json`, `subt_settings.json`, error logs) can't be committed by accident.
- **README refreshed:** the app is a self-contained EXE (no separate .NET install needed), the optional-tools table now points to Settings → External Tools, and there's a short section on update checks.
- Removed a personal username from a code comment.
- **Fix:** the splash screen footer was hard-coded to "build 148" and had been wrong since build 149. It now reads the version from the running program.
- The source ZIP no longer includes a reference CI workflow file; the repository's own `build-and-test.yml` is the one that runs.

---

## v1.4.0 Build 164 — More reliable update checks, with clear reasons

Older builds didn't show the update badge after 163 was published, and the log couldn't say why: "no newer release" and "couldn't check" produced the same message.

- **New primary check that isn't rate-limited.** VME now reads where GitHub's `…/releases/latest` address redirects (`…/releases/tag/v1.4.0.164`). That's an ordinary web request, so it doesn't use GitHub's 60-per-hour anonymous API limit. The API check remains as a fallback.
- **Clear outcomes.** The Log and Settings now say exactly what happened: update available, on the latest release, no releases published, GitHub's request limit reached (with the time it resets), the repository isn't publicly visible (private repos can't be checked anonymously), or GitHub couldn't be reached.
- **Re-checks while open.** VME checks again every 6 hours, so a build left running in the tray still notices new releases.
- **"Check for app updates now"** button in Settings → Behaviour, with a "Last checked …" line showing the result. It works even if automatic checks are turned off.
- **Fewer GitHub calls from the tools manager.** The FFmpeg (BtbN) and fpcalc "latest version" lookups are cached for 12 hours instead of being fetched on every launch. "Check all for updates" and Download still fetch fresh.
- Tests added for reading the release tag from GitHub's redirect.

---

## v1.4.0 Build 163 — Tray icon shows which build is running

With several builds open at once, every tray icon used to say just "Video Metadata Editor", so closing a specific one meant guessing.

- **Tooltip:** hovering the tray icon now shows the exact build, e.g. "Video Metadata Editor v1.4.0.163".
- **Right-click menu:** the build name appears as a header at the top, and Exit reads "Exit v1.4.0.163", so you know exactly which copy you're closing.
- The "still running in the tray" notification also names the build.
- The version is read from the running program itself, so it's always correct for that build with nothing to update by hand.

---

## v1.4.0 Build 162 — Fix: MKVToolNix update check always said "up to date"

Clicking Check for Update on MKVToolNix reported "98.0 is up to date" even though 102.0 is out.

- **Cause:** the version reader took the first number it found in `latest-release.xml`. That number is in the file's own `<?xml version="1.0"?>` declaration, so VME thought the newest MKVToolNix was 1.0, which is older than any install.
- **Fix:** VME now reads the Windows releases folder listing (`mkvtoolnix.download/windows/releases/`) and picks the **highest version number** (102.0 beats 99.0 and 1.7.0). It doesn't use the folders' modified dates, because the mirror re-syncs every folder at once and they all share the same timestamp. `latest-release.xml` is kept as a backup, now read properly (declaration skipped, `<version>` element preferred).
- **More resilient download:** if the newest folder exists but its .7z isn't uploaded yet (404), VME steps back to the next newest release, and never "updates" to a version that isn't newer than what's installed.

---

## v1.4.0 Build 161 — External Tools (part 3b): MKVToolNix in-app download

MKVToolNix can now be downloaded and updated in-app from Settings → External Tools, completing the tools manager — all four tools (FFmpeg, MKVToolNix, fpcalc, 7-Zip) are now installable without leaving the app.

- **Auto-download:** reads the latest version from mkvtoolnix.download, fetches the portable 64-bit .7z, and extracts it with 7-Zip into native\MKVToolNix\ — mkvpropedit plus its required files, so MKV cover-art embedding works.
- **Uses the 7-Zip support from Build 160:** your system 7-Zip or VME's 7zr.exe. If no 7-Zip extractor is available, the MKVToolNix row says so and points you to install 7-Zip first (or use Page to download manually).
- **Update detection** compares the installed mkvpropedit version to the latest release; "Check for Update" only prompts when a newer version exists.
- **Graceful fallbacks:** if the version URL has moved or the site is unreachable, you get a clear message and the Page link rather than a failure.

This completes the External Tools manager arc (builds 156–161).

---

## v1.4.0 Build 160 — External Tools (part 3a): 7-Zip support for .7z extraction

Groundwork for auto-downloading MKVToolNix (which ships only as .7z, a format .NET can't unzip). Adds a 7-Zip extractor VME can use, with a new tool row.

- **New "7-Zip (7zr)" row** in Settings → External Tools. It shows whether a 7-Zip extractor is available and where it comes from — a system 7-Zip install (detected via Program Files, the registry, or PATH) or VME's own copy in native\.
- **Hybrid approach:** VME uses your installed 7-Zip when present; if none is found, it can download the tiny official 7zr.exe (~0.5 MB) into native\ with one click, so .7z extraction works even on a clean machine.
- **Shared extractor service:** a new SevenZipService resolves the best available 7z and unpacks .7z archives. MKVToolNix (next build) uses it.
- No change to existing tools; this build only adds the 7-Zip capability.

Next: MKVToolNix in-app download using this extractor, with a download-page fallback if 7-Zip isn't available.

---

## v1.4.0 Build 159 — Choose your FFmpeg build source (Master vs gyan.dev release)

Settings → External Tools now lets you pick which FFmpeg build the in-app downloader fetches, with a description of each.

- **Master autobuild (BtbN)** — default. Rebuilt from ffmpeg's master branch almost daily; newest features and fixes first, but a rolling build rather than a numbered release.
- **Release build (gyan.dev)** — tracks ffmpeg's official numbered releases (e.g. 8.1). More conservative and predictable; updates only when ffmpeg cuts a release. Uses a clean version number, so "up to date" is exact.
- A dropdown with a live description sits above the tool list; switching source then clicking Download installs from the chosen source. The installed build's identity is stamped per source, so "update available" stays accurate for whichever you pick.
- Both sources use the same hardened install (in-memory download, atomic replace, Mark-of-the-Web strip, verify) into the portable native\ folder, and the extractor handles both zip layouts.

---

## v1.4.0 Build 158 — Fix FFmpeg "update available" loop + CI Node 20 warning

- **FFmpeg no longer keeps saying "update available" after it just updated.** BtbN's download is a rolling build whose version string (e.g. `N-127203-ga35c879992`) isn't a parseable version number, so the old semver comparison could never match and always flagged an update. VME now records the installed build's release identity and compares that, so a fresh install correctly reads "up to date." (A pre-existing ffmpeg that VME didn't install itself won't nag — one click of Download stamps it and settles it.)
- **CI:** the GitHub Actions workflow now uses `actions/checkout@v5` and `actions/setup-dotnet@v5`, clearing the "Node.js 20 is deprecated" annotation. A reference copy of the workflow is included at `.github/workflows/build.yml`.

---

## v1.4.0 Build 157 — External Tools manager (part 2): FFmpeg in-app download

FFmpeg can now be downloaded and updated in-app from Settings → External Tools, the same way fpcalc already works.

- **Stable builds:** fetches the latest stable release from BtbN/FFmpeg-Builds (not the rolling master autobuild), picking the self-contained win64-gpl build. As requested, stable over bleeding-edge.
- **Hardened install** (mirrors the fpcalc path): in-memory download so antivirus can't lock a temp zip, atomic temp→replace, Mark-of-the-Web stripping, a brief settle delay, and a post-install `-version` verification. ffmpeg.exe lands in the portable native\ folder.
- **Lenient version check:** because ffmpeg build strings vary by distributor (e.g. gyan.dev vs BtbN), an update is only flagged when both the installed and latest strings parse to a clean version and the latest is newer — otherwise the row just offers a reinstall rather than a misleading "update available."
- The FFmpeg row's "Page" fallback now points at a known stable-build source if the automatic download can't resolve an asset.

Next: MKVToolNix in-app download, then an "update available" indicator on the tabs that use each tool.

---

## v1.4.0 Build 156 — External Tools manager (part 1): unified section + fpcalc download

First step toward managing all of VME's external command-line tools from one place. New **Settings → External Tools** section brings FFmpeg, MKVToolNix (mkvpropedit), and fpcalc together with consistent status, versioning, and actions.

- **Unified tool list:** each tool shows installed state, installed version, and (where available) the latest version, with a one-line note on what VME uses it for.
- **fpcalc download/update works in-app:** the existing Chromaprint installer is now surfaced with a button — check for updates and install/update fpcalc straight from Settings.
- **FFmpeg & MKVToolNix:** show status and re-detect now; each offers "Page" to open its official download site (real in-app download for these lands in the next builds).
- **native\ folder controls:** a "Create native folder" button (and "Open") so you can set up the portable tools folder without leaving the app.
- **"Check all for updates"** refreshes every tool's status at once; tools are also checked in the background at startup.
- The MKV Artwork Engine block (Artwork & Performance) now points to the new section; its existing Re-detect / Download buttons still work.
- Built on a new `ManagedTool` abstraction so the remaining tools' downloads slot in without reworking the UI.

Next: real in-app download for FFmpeg (stable build), then MKVToolNix, then an "update available" indicator on the tabs that use each tool.

---

## v1.4.0 Build 155 — Fix default-window-size clipping

At the default window size, the top toolbar and a couple of dense areas ran past the right edge, so you had to maximise to see everything. Fixed.

- **Wider default window:** opens at 1400×860 (was 1260×820), with a higher minimum (1040×660), so the toolbar and tab content fit without maximising.
- **Toolbar never clips:** the top action-button strip (Add Files … Batch Edit) now sits in a horizontal scroll region, so at narrow widths it scrolls instead of bleeding under the ❔ Legend / theme controls. It still centres when it fits.
- **Duplicates intro wraps:** the "Scans for duplicate video files…" description now wraps to the panel width instead of running off the right edge.
- No behaviour change — layout only.

---

## v1.4.0 Build 154 — Onboarding, part 3: first-run guided tour

The final onboarding piece: a short guided tour that introduces the main tabs on first launch, completing the progressive-disclosure set (Legend + hints + tour).

- **Eight-step walkthrough** covering Raw Data, Retrieved Data, Move/Copy, Library, Duplicates & Health Check, Settings, and a wrap-up. Each step switches to the relevant tab behind a dimmed overlay so you see the real area as it's described.
- **Controls:** Back / Next through the steps, Finish on the last one, and Skip tour at any point. A step counter ("Step 3 of 8") shows progress.
- **Auto-launch on first run:** the tour runs once automatically when onboarding helpers are on and it hasn't been seen yet; finishing or skipping sets a "seen" flag so it won't nag again.
- **Replay any time:** Help tab → "▶ Replay guided tour".
- **Respects the master toggle:** turning off Settings → Behaviour → "Show onboarding helpers" prevents the auto-launch (you can still replay it manually from Help).

This completes the onboarding arc started in Build 151.

---

## v1.4.0 Build 153 — Onboarding, part 2b: contextual hints on every tab

Extends the Build 152 hint markers to the remaining tabs so the ⓘ helper is consistent across the whole app.

- **New ⓘ markers** on: Move/Copy (what the transfer does + subtitle sidecars), Settings (how the category nav works + auto-save), Library (what indexing does, that it's read-only), Duplicates (how detection works, nothing deleted without confirmation), and Health Check (read-only detection + lossless Stage 2 fixes).
- Same reusable hover pattern and the same master gate — all markers appear/disappear with Settings → Behaviour → "Show onboarding helpers".
- Layout only; no behaviour change.

Next in this arc: the first-run guided tour (part 3).

---

## v1.4.0 Build 152 — Onboarding, part 2: contextual hints (Raw vs Retrieved Data)

Second piece of the onboarding work: reusable ⓘ hint markers that explain a control on hover, starting with the most common point of confusion — the two data tabs.

- **ⓘ hint markers** appear next to the "Embedded Metadata" header on the Raw Data tab and above the search on the Retrieved Data tab. Hovering either one explains the distinction: Raw Data is what's written inside the file (and what you edit + embed), Retrieved Data is what TMDB/OMDB found online (search, pick a result, and it fills the Raw Data fields).
- **Reusable pattern:** the hint marker is a shared style, so future builds can drop the same ⓘ next to any other tricky control with one line.
- **Gated by the master toggle:** all hints hide when Settings → Behaviour → "Show onboarding helpers" is turned off, alongside the Legend and the coming first-run tour.

Next in this arc: the first-run guided tour (part 3).

---

## v1.4.0 Build 151 — Onboarding, part 1: icon & colour Legend

First piece of the progressive-disclosure onboarding work: a Legend that explains the app's icons and row colours, so newcomers aren't left guessing what a yellow row or a ♥ means.

- **❔ Legend button** in the top-right toolbar (next to the theme toggle) opens a popup flyout listing every row colour and icon with a plain-language meaning. Click away to dismiss.
- **Row colours explained:** green = written & renamed successfully this session, red = write failed, yellow/gold = newly watch-detected and not yet processed — the states that show up in the Files panel.
- **Icons & concepts:** 🔒/🔓 lock state, ♥ watched, ⚠ write error, ⬇ subtitle download, 🎬 launch external app, the Raw Data vs Retrieved Data distinction, and sidecar vs embedded tags.
- **Also in Help:** the same reference appears as a "Legend" section in the Help tab.
- **Master toggle:** new Settings → Behaviour → "Show onboarding helpers (legend, hints, first-run tour)" (default on). It governs the coming contextual hints and first-run tour; the Legend itself stays reachable from the toolbar either way.

Next in this arc: contextual hint markers (part 2), then the first-run guided tour (part 3).

---

## v1.4.0 Build 150 — Subtitles panel padding fix

Small visual fix following Build 149: the Subtitles panel content sat flush against the expander edges.

- The "Language:" label and dropdown are now inset from the left edge, and all panel content (results list, buttons, status text) is pulled off the right edge.
- The Download Selected / Launch Subtitle App button row is nudged in slightly so it aligns with the rest of the panel.
- No behaviour change — layout only.

---

## v1.4.0 Build 149 — Finish the OpenSubtitles arc: language picker, best-match sort, external-app hook

Completes the subtitle-download feature end to end and makes it discoverable — the panel was easy to skip over even though the download plumbing was already there.

- **Language dropdown.** The Retrieved Data → 🗒 Subtitles panel now has a "Language" dropdown of common languages (English, Spanish, French, Japanese, Portuguese-BR, and ~25 more). Picking one fills the language box; the box stays free-text, so raw codes like `pt-BR` or a multi-language list `en,fr` still work by hand.
- **Best match first.** Search results are now sorted by download count (then rating) instead of raw API order, and the top result is pre-selected — so for the common "just get me the English sub" case, one ⬇ Download grabs the best match.
- **Discoverable.** The Subtitles expander now opens by default and its header reads "🗒 Subtitles — download from OpenSubtitles", so the feature is visible rather than collapsed and unlabelled.
- **External subtitle app hook (optional).** New Settings → Metadata & APIs → 🗒 OpenSubtitles → **External Subtitle App** field: Browse to map any subtitle/dubbing tool (Subtitle Edit, or your own app). A **🎬 Launch Subtitle App** button then appears in two places — the Files-panel toolbar and the 🗒 Subtitles panel — and opens the currently-selected video in that app, passing the file path as an argument. Left blank, the button stays hidden/disabled. This is scaffolding for an external AI subtitle/dubbing workflow.
- No change to the download naming or transfer: subtitles still save as `<VideoBase>.<lang>[.forced][.hi].<ext>` and travel with the video via the Build 148 sidecar transfer.

---

## v1.4.0 Build 148 — Move/copy subtitle sidecars with their video

Move/Copy (Custom Fast engine) now also transfers subtitle sidecar files, so subtitles no longer get left behind in the source folder.

- **What travels:** any subtitle file sharing a video's base name — `.srt`, `.ass`, `.ssa`, `.vtt`, `.sub`/`.idx` (VobSub pair), `.sbv`. (`.lrc` is excluded — it's a lyrics format, not subtitles, and no media server pairs it.)
- **Renamed to match:** each subtitle is renamed to the video's *final* name while keeping its exact language/flag suffix — so `Show.S01E01.en.forced.srt` following `Show.S01E01.mkv` → `Show - S01E01 - Title - en.forced.srt` stays paired in Plex/Jellyfin. The suffix is preserved verbatim (no lossy re-parsing), so `.en`, `.forced`, `.hi`/`.sdh`, multi-token suffixes all survive.
- **Scope:** the Custom Fast engine only — which is the engine Smart Organisation uses (FastCopy, an external process, can't do per-file companion handling). The Smart Organisation description now notes that subtitles travel with each video.
- **Conflict handling:** follows the same File Conflict Resolution setting as the video (Skip skips an existing subtitle; other modes overwrite). Subtitle transfer is best-effort — a subtitle failure never fails the video transfer, and subtitles aren't counted as separate files in the result.
- **Toggle:** Settings → Behaviour → "Move/copy subtitle sidecars with their video" (default on).

---

## v1.4.0 Build 147 — Fix: auto-embed failed to match shows whose title has an apostrophe

Auto-embed couldn't confidently match shows like "Marvel's The Defenders" when the files dropped the apostrophe (`Marvels.The.Defenders`), leaving every episode queued for manual processing with "no confident match."

- **Cause:** the title-similarity normaliser replaced *all* punctuation — including apostrophes — with a space. So TMDB's "Marvel's The Defenders" became "marvel s the defenders" (splitting "marvel's" into two words "marvel" + "s"), while the file's "Marvels The Defenders" stayed one word "marvels". The word-overlap score dropped to ~0.4, below the 0.70 confidence threshold, so the match was rejected.
- **Fix:** apostrophes (straight and curly) and backticks are now *removed* rather than replaced with a space, so "Marvel's" collapses to "marvels" and matches a filename that omitted the apostrophe. The two titles now score 1.0 (identical) and match confidently. This only makes genuinely-same titles match; it can't cause false matches, since it merely reconciles the possessive/no-apostrophe spelling of the same word.

Applies to the auto-embed confidence match for watched TV files. Shows with apostrophes in their names now auto-embed instead of being queued for manual handling.

---

## v1.4.0 Build 146 — Auto-embedded TV episodes now get the series rating (part 2)

Auto-embedded TV episodes were embedding with rating 0.0 because TMDB gives most individual episodes no `vote_average` — the show's score (e.g. 8.2) lives on the *series* record, not the episode.

- **Fix:** `GetTvEpisodeAsync` now falls back to the series `vote_average` (and vote count) when the episode has no rating of its own. This needs **no extra API call** — the series record was already being fetched for the show title, genres, and content rating; the rating was simply never read from it. Episode-level ratings still win when present.
- Also populates `RatingVotes` to match whichever source (episode or series) supplied the rating; previously it was left at 0 for episodes.

Result: the single verified entry an auto-embedded episode produces now carries the show's rating instead of 0.0.

**Also:** the Settings → Behaviour cleanup toggle is renamed "Auto-clean stale **&amp; duplicate** Files-panel entries after rename," and its tooltip now notes it collapses duplicate rows too (keeping the verified one), not just stale ones — because that toggle now gates the build-145 duplicate-collapse fix as well. Turning it off brings back the duplicate/stale rows, so it's recommended ON.

---

## v1.4.0 Build 145 — Fix (part 3): the duplicate-collapse now runs on the path auto-embed actually uses

Builds 141–144 added stale-entry sweeping and same-file collapse logic, but the duplicate persisted — and this build explains why: all that logic was hooked onto `ApplyToFileAsync`, while the watch-folder auto-embed uses a *different* embed method (`EmbedTvEpisodeAsync`) that never called it. The reconciliation existed but never ran for auto-embedded files. (This was also why a failed Move could report "Could not find file" — a stale entry pointing at a pre-rename path was never cleaned.)

- **Fix:** `EmbedTvEpisodeAsync` — the method auto-embed and batch both use — now calls the duplicate-collapse and stale-entry sweep after its rename, both immediately and again on a short (~4s) delay. The delay matters because the phantom entry is created by an *asynchronous* re-detection (FileSystemWatcher event + the watch's file-settle delay) that can land seconds after the rename; the delayed pass catches that late-born duplicate. The collapse is idempotent and self-marshalling, so the extra pass is a safe no-op when there's nothing to do.
- Survivor rules unchanged: keep the undo-bearing entry, else the verified entry, else the most-complete; never remove an entry holding undo state.

This is the placement fix the earlier parts needed. Parts 1 (drop redundant search, 143) and 2 (collapse logic, 144) were correct in themselves; they just weren't wired into the auto-embed path until now.

---

## v1.4.0 Build 144 — Fix (part 2): collapse duplicate same-file panel entries after rename

Build 143 removed the redundant second *search*, but the logs showed the duplicate panel row persisted from a different cause: the auto-embed **rename** fires a FileSystemWatcher event for the new name, which re-detects the file and adds a second entry (unverified/yellow) beside the embedded+verified one (green). Winning that detection timing race up front proved unreliable, so this takes the deterministic approach: reconcile *after*.

- **Fix:** after a watched file is added and after a rename, the panel collapses entries that resolve to the same physical file (canonical path) down to one. Survivor precedence: an entry holding undo state first (so Undo Last Embed / Undo Batch can never be orphaned), then the disk-verified entry, then the most-complete one. Non-survivors are removed — but never one that holds undo state, so if two duplicates both carried undo state, both are kept rather than risk breaking undo.
- Because it runs after the entries exist, it's immune to the detection timing that defeated the earlier prevention attempts.
- Gated behind the same Settings → Behaviour toggle as the stale-entry sweep (default on).

This closes the duplicate-entry issue and, importantly, the risk that a duplicate row pointing at a renamed file could cause a later Move/Copy to act on the wrong location. The surviving entry is the verified one; a following change will enrich its TV rating (series-rating fallback) so it's also the most complete.

---

## v1.4.0 Build 143 — Fix (part 1): stop the redundant second search that caused duplicate watch entries

The real cause of the duplicate Files-panel row (traced from the logs): a watched file triggered **two independent TMDB searches** — the background pre-warm search (`ScheduleAutoSearch`) *and* the auto-embed's own search. Auto-embed embedded + verified + renamed the file (green entry) using its search; the separate pre-warm search finished later and wrote its result (e.g. a series-level rating) onto the entry after the rename, producing a divergent second row (yellow, unverified). The earlier build-142 canonical-path guard didn't help because this wasn't a path-comparison problem — it was two searches, two writes, one file.

- **Fix:** when auto-embed is enabled, the redundant pre-warm search is no longer scheduled for watched files — auto-embed already searches and embeds them. One flow, one entry. When auto-embed is *disabled*, the pre-warm search still runs (so manually-processed files have results ready), so nothing is lost for that workflow.
- Also halves the TMDB API calls for auto-embedded files.

This is part 1 of a two-part fix. Part 2 (a following build) makes the auto-embedded TV rating fall back to the series rating when the episode itself has none, so the single verified entry is also the richer one.

---

## v1.4.0 Build 142 — Fix: duplicate Files-panel entry for one file after watch-detect + auto-embed rename

A watched file could end up with two panel rows for the same file: one green (embedded + verified) and one yellow (unverified, sometimes carrying later-fetched metadata like a rating). Root cause: when the auto-embed renames the file, the rename's `File.Move` fires a FileSystemWatcher event for the new name *before* that name is registered as known, so the watch re-detects the file and adds a second entry. The panel's dedup guards compared raw path strings, which could also miss a duplicate when the two paths differed only in form (separators, casing, normalization).

- **Fix:** the watch's duplicate guards now compare by *canonical* full path (`Path.GetFullPath`) rather than raw string, so two forms of the same file are recognised as one — closing the duplicate whether it arises from the rename-event timing window or a path-form mismatch. The at-add-time re-check (which catches a concurrent add) is included, so both the path-form and timing variants are covered. The entry-lookup after add is canonicalised the same way.
- Build 141's stale-entry sweep is kept as a backstop for the separate case of an entry whose file is genuinely gone; the two fixes don't overlap or conflict.

Why this matters beyond cosmetics: a duplicate row pointing at a file another operation is about to move/rename could cause that operation to act on a file that isn't where the entry expects. Preventing the duplicate at creation removes that risk.

---

## v1.4.0 Build 141 — Fix: stale Files-panel entry left behind after watch-detect + auto-rename

When Watch Folder detected a freshly-downloaded file, it added a panel entry for that name; the file was then auto-renamed to its correct name, leaving the old entry (pointing at a path that no longer exists) sitting in the panel next to the correctly-renamed one. Clicking Refresh cleared it — because Refresh rebuilds the panel and skips paths that don't exist — but it shouldn't require a manual step.

- **Fix:** after a successful auto-rename, the panel now drops any leftover entry whose file no longer exists on disk — a lightweight, targeted version of the reconciliation the Refresh button already does (without the full clear-and-rebuild).
- **Safe for undo:** an entry is removed only when its file is gone *and* it holds no undo state (`UndoFilePath`/`UndoMetadata` both null). The live, renamed entry — whose file exists and carries the undo snapshot — is never touched, so Undo Last Embed / Undo Batch are unaffected. The collection mutation is marshalled to the UI thread.
- **Toggle:** Settings → Behaviour → "Auto-clean stale Files-panel entries after rename" (default on). Turn it off to keep the previous behaviour or if it ever misbehaves — no rebuild needed.

Cosmetic-only: the file was always correctly renamed and embedded; this just removes the confusing leftover row automatically.

---

## v1.4.0 Build 140 — Core write path now under automated CI test

The metadata write-and-read-back tests — the app's fundamental function — were skipped in CI because a hand-built minimal MP4 stub didn't reliably initialise TagLib#'s tag layer for writing. So the one thing the app most needs to get right had no automated verification; every write regression relied on being noticed manually.

- **Added a real MP4 fixture** (`VideoMetadataEditor.Tests/Assets/tiny.mp4`) — a 1-second 128×128 libx264 clip generated with ffmpeg and verified writable in the app before committing. It's copied next to the test assembly at build time.
- **Un-skipped the 8 `MetadataWriteTests`.** Each copies a fresh clean copy of the fixture into a temp dir, so every write starts from an untagged file, then verifies: title, all core fields (IDs/rating/MPA), TV-episode fields, rating stored as invariant decimal, watched-flag round-trip, overwrite-existing-tags, temp-file cleanup, and that a successful write doesn't destroy the file.
- Removed the obsolete base64 stub and skip machinery.

No application code changed — this is a test-only build. It closes the biggest hole in the safety net: the metadata write round-trip is now verified on every push.

---

## v1.4.0 Build 139 — Fix: build 138 didn't compile

Build 138's Watch Folder fix had a compile error: in the in-flight cleanup, `_inFlight.TryRemove(path, out _)` sat inside a `ContinueWith(_ => …)` whose lambda parameter was also named `_`, so the compiler bound the `out _` discard to the `Task` parameter instead of a fresh discard (CS1503). Changed to an explicit typed discard, `out byte _`. No logic change — this only makes build 138's fix actually compile. (CI caught it; 138 was never a working build.)

---

## v1.4.0 Build 138 — Fix: Watch Folder could permanently miss files that weren't ready on first detection

Watch Folder sometimes failed to pick up files that were in (or arrived in) a watched folder, and the only reliable workaround was to re-run Add Folder — which forces a fresh full load that ignores the watch's seen-set.

- **Root cause:** the watch marked a file as "known" the instant it was *detected*, before the app had actually loaded it. FileSystemWatcher fires as soon as a file appears — often before a large copy or download has finished writing it — so the load could fail (file still locked/incomplete). But the path was already recorded as known, so the periodic poll fallback skipped it forever. The file never appeared until a manual Add Folder bypassed the seen-set.
- **Fix:** the watch's "known" set is now populated only when a file is *successfully loaded* (the app already did this on the success path). Detection uses a separate short-lived in-flight guard purely to debounce duplicate dispatches; it clears after a few seconds, so a file that wasn't ready on first detection is retried on the next poll instead of being suppressed permanently. This is the retry behaviour you'd expect: a file still being copied in is picked up once it finishes.
- Net effect: files that arrive mid-copy, over slow/network paths, or in bulk (where FileSystemWatcher can drop events) are now reliably caught by the poll fallback rather than being written off after one failed attempt.

No change to detection speed for files that are ready immediately — those still load on the instant FileSystemWatcher event.

---

## v1.4.0 Build 137 — Fix: build 136 broke anime absolute-episode detection

Build 136 taught `ParseEpisode` to recognise a bare `E##` code (for episode-only TV filenames). That had an unintended side effect caught by CI: `ParseAbsoluteEpisode` (anime absolute numbering, for the `{AbsoluteEpisode}` token) used `EpisodeRegex.IsMatch` as a gate to skip season-relative codes — and now a bare `E153` matched that gate, so absolute detection stopped recognising `E153` as absolute episode 153.

- **Fix:** `ParseAbsoluteEpisode` now bails only when a *season-bearing* code is present (`S01E05`, `1x05`, `Season 1 Episode 5`), not on the bare `E##` alternative. The two readings coexist correctly: `E153` parses as a season-style episode for renaming *and* as absolute 153 for the `{AbsoluteEpisode}` token.
- Added regression tests locking in both directions (bare `E##` resolves as absolute; season-bearing codes do not).

No behaviour change for the build-136 fix itself — episode-only filenames still rename correctly as TV. This only restores anime absolute-episode detection that 136 inadvertently disabled.

---

## v1.4.0 Build 136 — Fix: episode-only filenames (E##) renamed as movies in batch

Batch Process renamed a whole TV series using the movie pattern when the files were named with a bare episode number and no season — e.g. `Monster.E05.The.Girl.of.Heidelberg` — even though single-file Apply + Embed + Rename handled them correctly.

- **Root cause:** `FilenameParser.ParseEpisode` only recognised `S01E05`, `1x05`, and `Season 1 Episode 5`. A bare `E05` (no `S##`) matched none of them, so the parser reported "no episode code." The batch's type-mismatch guard then saw metadata that said "episode" but a filename it thought had no episode code, concluded TMDB had mis-matched a movie to a series, and forced the movie rename pattern. The log showed this as repeated `⚠ Type mismatch: '…' has no episode code`.
- **Fix (parser):** `ParseEpisode` now also recognises a standalone `E##` token (season defaults to 1), guarded by word boundaries so it only matches `E` immediately followed by digits as its own token — `WALL-E`, `E.T.`, and `Escape` do not match. Verified against a range of movie filenames to avoid false positives; the existing type-mismatch guard remains a backstop (a movie that does contain a stray `E##` token and carries movie metadata is blocked from rename with a logged reason, never mangled).
- **Fix (consistency):** "Apply to Raw Data Tab" now also syncs the file's stored `RetrievedMetadata`, so a file searched-and-applied individually before a batch run carries the correct `IsEpisode` state. Previously it updated only `PendingMetadata`/`EmbeddedMetadata`, and the batch (which renames from `RetrievedMetadata ?? PendingMetadata`) could read a stale object.
- New parser tests cover episode-only codes, the standard codes still parsing, and a set of movie filenames that must not be misread as episodes.

Note: the TV Batch button was not broken — for a selection that is already fully TV-tagged it asks whether to skip already-tagged files, and answering Yes correctly leaves nothing to do.

---

## v1.4.0 Build 135 — Faster TV tree view

The Library TV tree (Show → Season → Episode) could take a noticeable moment to display or refresh, especially with many shows.

- **Root cause:** the `TvShowTree` is a computed property rebuilt on every change that raises it — filter, sort, watched-state toggle, tab switch, and *once per background artwork load* during a scan. Each rebuild ran `Directory.EnumerateFiles` against every season folder on disk (plus a regex per filename) to detect episodes present on disk but missing from the library. That disk walk, repeated on every raise, was the stall.
- **Fix:** the per-folder physical-episode scan is now cached. Disk is read once per folder and reused across tree rebuilds; the cache is invalidated only when files may actually have changed — after a library scan, and after an entry's on-disk metadata is written/verified. The "untagged episode on disk" detection is preserved exactly; it just no longer re-walks the disk on every UI refresh.

No visible change other than speed — the tree contents, missing-episode gaps, and untagged warnings are identical.

---

## v1.4.0 Build 134 — Minimise to system tray

The app can now collapse to the notification area and keep watching folders in the background — the natural companion to Watch Folder, which previously required leaving the window open.

- **Enable it** in Settings → Behaviour → "Minimise to system tray". Off by default; nothing changes unless you turn it on.
- **Closing or minimising hides to the tray** instead of quitting, with a one-time balloon so the window vanishing doesn't look like a crash. Double-click the tray icon to restore.
- **Tray menu:** Restore window, Rescan watched folder(s), Watching on/off, Start with Windows, Exit. Deliberately limited to actions that make sense with no window on screen — Duplicates, Health Check, and Copy/Move Selected are excluded because their whole point is inspecting results or acting on a UI selection; from a hidden window they'd either run invisibly or force the window open, defeating the purpose.
- **Exit from the tray is a real shutdown** — it runs the full teardown (event unsubscribe, cancel in-flight work, dispose the FileSystemWatchers, flush the library cache). Hiding to the tray deliberately skips all of that, because disposing the watchers is exactly what must *not* happen when the point is to keep watching.
- **Start with Windows** registers a per-user (HKCU) Run entry — no admin rights, no effect on other users. Because this is a portable EXE that can be moved, the entry stores the current executable path and is re-pointed automatically on startup if it has gone stale.
- **Implementation note:** the tray uses `System.Windows.Forms.NotifyIcon` via a `FrameworkReference` rather than `UseWindowsForms=true`. Setting that property would pull `System.Windows.Forms` into the implicit usings and make `Application`/`MessageBox` ambiguous against their WPF counterparts at 21 existing call sites. The FrameworkReference exposes the assembly for explicit, aliased use only — no collisions, no third-party dependency.

---

## v1.4.0 Build 133 — Fix: update check never ran

The update badge added in build 130 never appeared, even with a newer release published. Root cause: the check was chained onto the end of the startup library-scan lambda, so it only ran if that lambda reached its last line.

- **Decoupled from the library scan.** `CheckForUpdateAsync()` now fires on its own dispatcher callback rather than after `await ScanLibraryAsync()`. The scan lambda was effectively `async void` — if the scan threw, the exception was swallowed and every statement after it (including the update check) was silently skipped. The check is an independent concern and no longer depends on library state or scan success.
- **Startup scan failures are now caught and logged** instead of silently aborting the rest of startup.
- **The check is now traceable.** It previously failed silently in *every* case, which made "no update available" indistinguishable from "never ran" — the reason this bug went unnoticed. It now logs each outcome: skipped (disabled), checking, no newer release found, update available, or check failed with the error. All still non-fatal.

If the badge still doesn't appear, the Log tab will now say why.

---

## v1.4.0 Build 132 — Silence the last compiler warning

- **CS8601 in DuplicatesViewModel suppressed.** The `Groups` setter's `Set(ref _groups, value ?? ...)` drew a "possible null reference assignment" warning. The value is coalesced to an empty collection on the line itself, and `_groups` is null-guarded both before and after the assignment, so null and empty were always handled identically — the warning was cosmetic, never a runtime risk. Build 131 tried to clear it by coalescing explicitly; that didn't satisfy the compiler, whose nullable analysis can't see through the generic `Set<T>(ref T, T)` helper. It's now suppressed at the site with a `#pragma` documenting the reasoning. No behavior change; the build log is warning-clean.

---

## v1.4.0 Build 131 — Release tooling and warning cleanup

- **GitHub Actions bumped off deprecated Node 20.** The CI workflow's `actions/checkout` and `actions/setup-dotnet` were updated to v5 (Node 24), clearing GitHub's runner deprecation notice. (Workflow-only change, outside the app.)
- **CS8601 coalescing attempt.** The `Groups` setter was changed to coalesce null to an empty collection. This is correct and harmless, but did not clear the warning — see Build 132.
- **Release publishing moved to PowerShell.** `publish-release.ps1` replaces the batch publisher: it reads `<FullVersion>` by parsing the csproj as XML (rather than fragile text-scraping), checks `gh` auth, finds the versioned EXE, refuses to overwrite an existing release, builds notes from CHANGELOG.md, and confirms before publishing. `publish-release.bat` remains as a thin double-click launcher that invokes it with `-ExecutionPolicy Bypass`. (Tooling only, outside the app.)

---

## v1.4.0 Build 130 — Update check with title-bar badge

On startup, the app checks GitHub Releases for a newer version and surfaces an unobtrusive update badge if one exists.

- **Badge under the title.** When a newer release is found, a small "⬆ Update available: vX.Y.Z.N" badge appears beneath the version text. Clicking it opens the release page in the default browser. No automatic download — this is a portable single-EXE app, so the user chooses when to fetch the new binary.
- **Quiet and non-blocking.** The check runs on a background task after launch, never blocks startup, and fails silent on any error (offline, rate-limited, private repo, no release yet). Uses GitHub's unauthenticated `/releases/latest` endpoint (60 req/hour is ample for once-per-launch).
- **Opt-out.** Settings → Behaviour → "Check GitHub for updates on startup" (default on).
- **Pure, tested core.** `UpdateCheckService` splits the network fetch from the decision logic. `ParseTag` tolerates a leading `v` and whitespace; `Evaluate` treats only strictly-newer versions as updates and falls back to the releases page if a release lacks an `html_url`. New tests cover valid/invalid tags, newer/equal/older comparisons, malformed JSON, and missing fields.
- Replaces the previous behavior where an available update only flashed a transient status-bar message (easily missed and overwritten by the next action).

The badge stays dormant until a GitHub Release newer than the running build is published — so it's safe to ship before the first release exists.

---

## v1.4.0 Build 129 — Selection-aware Batch Edit + Help docs refreshed

- **Selection-aware Batch Edit Fields.** The dialog now greys out fields that don't apply to the current selection: Show title is disabled for an all-movie selection (it's TV-only), and Year is disabled for an all-episode selection (episodes use their aired date, which isn't batch-editable). A mixed selection leaves everything available; fields shared by both types (Genre, Cast, Director, MPA, Watched) are never greyed. The greying is computed in the ViewModel from the selection's content-type composition and applied in the dialog — the underlying `BatchFieldEditService` logic is unchanged.
- **Help tab brought up to date.** The Features list and Recommended Workflow had drifted — they predated the 120–128 arc. Both now document the rename grammar (conditional `< >` blocks, zero-padding, multi-episode ranges, `{AbsoluteEpisode}`), the NFO export overhaul (tvshow.nfo, multi-episode blocks, uniqueid/ratings/actor), NFO import, batch field editing, artwork sidecar export, the remux-to-fix suggestion on container-level write failures, and the multi-folder Watch Folder.
- **Fix: long help text no longer clips.** The shared body-text style (`BaseText`) did not set `TextWrapping`, so it defaulted to `NoWrap` — long lines in the Features list and Workflow ran off the right edge and were cut off even with the window maximised. `BaseText` now wraps; every body-text line across the app reflows to fit its panel. TextBlocks that already set `TextWrapping` inline are unaffected.
- **Fix: moved files no longer re-appear in the Files panel.** Build 128 widened the Watch Folder to every loaded file's folder. A side-effect: moving files *into* a watched folder caused the watch to detect them at their new path and re-add them as "new" arrivals — so a move looked like it hadn't removed the file. Move now seeds each successful destination path into the watch's known-set before removing the source entries, so the relocated files are recognised as already-known and aren't re-added. Affects both transfer engines (they share one post-transfer handler). Copy is unaffected (it never removed files).

---

## v1.4.0 Build 128 — Watch Folder monitors every folder your files came from

The Files-panel Watch Folder previously monitored only a single folder — `Settings.LastFolderPath`, the last one loaded. Files added via "Add Files", or loaded from several different folders, came from directories the watch never saw, so a new sibling dropped into one of those folders was never auto-detected.

- **Multi-folder watch.** `ApplyWatchFolderSetting` now derives the watch set from the distinct directories of all currently loaded files, and starts one watcher per folder through the existing `MultiWatchFolderService` (the same component the Library watch already uses). A new file appearing in *any* of those folders is detected.
- **Auto-extends on add.** Because the folder set is recomputed from the loaded files each time the watch is (re)applied — which already happens after Add Files and Add Folder — pulling in files from a new folder automatically widens the watch to include it.
- **Settings preserved.** The recursive toggle and poll interval are honored across all watched folders (`MultiWatchFolderService.Start` gained a `recursive` parameter, defaulting to true so the Library watch is unaffected). If Watch Folder is enabled before any files are loaded, it falls back to the last loaded folder as before.

No change to the detection mechanism itself (dual FileSystemWatcher + poll), the new-file highlight, or the auto-embed behavior — only the breadth of what's watched.

---

## v1.4.0 Build 127 — Suggest remux when a write fails at the container level

When a single-file metadata write (Apply + Embed + Rename) fails because the MP4 container can't be updated in place — a diagnosis category of `FormatUnsupported` or `Unknown`, as opposed to read-only / locked / permission / network-volume failures that a remux can't help — the app now offers a one-click fix.

- **Prompt → remux → auto-retry.** On a container-level failure for an MP4-family file (`.mp4`, `.m4v`, `.mov`), a dialog explains that a lossless remux often fixes it and offers to do it now. If accepted, the file is remuxed to a clean container (no re-encode, no quality loss), the clean copy replaces the original only after the remux succeeds, and the metadata write is retried once on the new file.
- **Reuses existing machinery.** The remux runs through the existing `FfmpegService.RemuxAsync` and `RemuxCommitService.ReplaceOriginal`; nothing new in the remux path itself. Requires ffmpeg (Settings → External Tools) — if it isn't installed, the app logs the suggestion and falls back to the normal write-error diagnostic.
- **Scope.** Applies to the single-file Apply + Embed + Rename path only. Batch operations are intentionally unaffected, since a per-file modal prompt shouldn't interrupt a batch run.
- The decision of whether to offer a remux is a pure, unit-tested `RemuxSuggestionService.ShouldSuggestRemux` (category is container-level AND extension is remuxable). New tests cover both triggering categories on MP4-family files, all five non-container categories (no suggestion), non-remuxable extensions (`.mkv`/`.avi`/`.webm`/none), and null/empty paths.

This is the inverse of the write self-test insight: when the encoded write and verify steps pass but a specific file still won't embed, the container is the suspect, and remux is the remedy — now surfaced automatically instead of relying on the user to discover it.

---

## v1.4.0 Build 126 — Fix: Raw Data action buttons no longer clip

The bottom action-button row on the Raw Data tab (Export NFO, Export Artwork, Import NFO, Apply + Embed + Rename, Rename Only, Use Retrieved, Lock/Unlock) was laid out as a single non-wrapping horizontal row. After Export Artwork (build 124) and Import NFO (build 125) were added, the row exceeded the available width and the rightmost buttons were clipped at the window edge, with no way to reveal them even when the window was maximised. The row is now a `WrapPanel`, so buttons reflow onto a second line when width is constrained instead of being cut off. Layout-only change; no behaviour difference.

---

## v1.4.0 Build 125 — NFO import

Adds reading on-disk `.nfo` files back into VME — the inverse of the build-122 exporter, and the bidirectional counterpart that brings VME in line with tools like TinyMediaManager.

- **New "📥 Import NFO" button** (Metadata tab action row). Reads the `.nfo` sidecar next to each selected video and loads its metadata into the editable fields **for review** — nothing is written to the video until you explicitly Apply + Embed.
- **Single + batch scope.** A single selected file loads straight into the editor; a multi-file selection populates each file's pending/retrieved metadata from its own sidecar.
- **Real-world tolerance** (`NfoImportService.ParseNfo`, pure and fully unit-tested):
  - IDs: modern `<uniqueid type="imdb">` **and** legacy flat `<imdbid>` / `<tmdbid>` / `<tvdbid>` / bare `<id>` (IMDb when `tt`-prefixed, else TMDB).
  - Ratings: modern `<ratings><rating><value>` (honouring `default="true"`) **and** legacy flat `<rating>`; votes with comma separators are normalised.
  - Multiple `<genre>` and `<actor><name>` elements collapse to VME's comma lists (actors de-duplicated, order preserved).
  - Jellyfin `<played>` maps to watched; `<plot>`/`<outline>`, `<aired>`/`<premiered>`, `<mpaa>` map to their fields.
  - Recognises `<movie>`, `<episodedetails>` (first block of a multi-episode file), and `<tvshow>` roots (a series id is stored as the series TMDB id). Tag casing and surrounding whitespace are tolerated.
  - Malformed XML or an unrecognised root returns null; such files are skipped and counted, never failing the run. Existing artwork on the file is preserved (NFO carries none).

New tests cover an export→import round-trip for movies and episodes, legacy flat-ID/rating formats, the bare-`<id>` heuristic, `default="true"` rating selection, multi-genre/actor joining and de-dup, the `<tvshow>` root, Jellyfin `<played>`, and a range of malformed/edge inputs.

---

## v1.4.0 Build 124 — Artwork sidecar export

Adds the ability to write poster artwork as sidecar image files next to the media, completing the on-disk sidecar story alongside NFO export. Plex, Jellyfin, Emby, and Kodi all read these.

- **New "🖼 Export Artwork" button** (Metadata tab action row; applies to all selected files). Writes the poster image to disk next to each video.
- **Two naming styles** (Settings → 🖼 Artwork Export):
  - **Kodi** (default) — `<video basename>-poster.jpg`; TV episodes use `-thumb.jpg`. Works even when multiple videos share a folder.
  - **Plex / Jellyfin** — a single `poster.jpg` in the video's folder.
- **Artwork source chain:** in-memory metadata → embedded tag (`ReadArtworkOnly`) → TMDB download (when a TMDB ID is present). Files with no obtainable image are skipped and counted, not failed.
- The path/naming logic lives in a pure, unit-tested `ArtworkSidecarService`; the write wrapper handles no-art and overwrite cases. New tests cover Kodi/Plex naming for movies and episodes, the show-folder poster path, and the write wrapper (no-art, empty-art, write-to-path, overwrite on/off).

Poster-only for this build; fanart/backdrop is planned for a later build (the metadata model carries no backdrop URL yet).

---

## v1.4.0 Build 123 — Batch field editing

Adds the ability to apply shared field values across many files at once — the last of the originally planned enhancements.

- **New "✎ Batch Edit Fields" button** in the top toolbar (enabled when one or more files are selected). Opens a checkbox dialog; only ticked fields are changed, everything else is left untouched.
- **Editable fields:** Genre, Cast, Director, MPA rating, Year, Show title, and Watched (set watched / set unwatched). Genre and Cast support **Replace** or **Append** — Append merges the new values into the existing list, de-duplicated case-insensitively, preserving order.
- **Safety by design:** per-file-unique fields (Title, Episode title, Season, Episode, plot, aired date, IMDb/TMDB/AniList IDs, rating/votes) are intentionally not batch-editable, so a single shared value can never overwrite data that must differ per file.
- **Reuses existing infrastructure:** each file is written through the normal `WriteMetadataDetailedAsync` path, existing artwork is preserved (a field-only edit never drops the poster), and the operation is captured as an Undo Batch snapshot — "↩ Undo Batch" reverts all changed files together. Batch editing does not rename files.

The merge logic lives in a pure, unit-tested `BatchFieldEditService` (`ApplyEdits`, `CombineCsv`); the dialog and write loop are the only UI/disk-touching parts. New tests cover opt-in field selection, single-value replaces, Replace vs Append (including case-insensitive de-dup and empty-existing/empty-replace edges), the watched tri-state, the HasAnyChange gate, and null-safety.

---

## v1.4.0 Build 122 — NFO export overhaul: tvshow.nfo, multi-episode blocks, stricter Kodi format

The `.nfo` sidecar exporter (`NfoExportService`) was reworked into pure, unit-tested XML builders (`BuildMovieNfo`, `BuildEpisodeNfo`, `BuildTvShowNfo`) and brought fully in line with the Kodi/XBMC NFO format — the common standard read by Plex's NFO Agent, Jellyfin, and Emby. The `📄 Export NFO` button, batch export, and library export are unchanged in how they're invoked; the output quality improved and gained new capabilities.

- **Optional `tvshow.nfo`.** A new Settings → 📄 NFO Export toggle ("Also write tvshow.nfo into each show folder", default **off**). When exporting episode NFOs, a series-level `<tvshow>` file is written once per distinct show folder, carrying the show title, plot, genres, premiered date, and series unique IDs.
- **Multi-episode files.** A file covering a range now emits one `<episodedetails>` block per episode in that range (the Plex/Kodi multi-episode convention), instead of a single block.
- **Format correctness.** XML declaration now matches the spec (`UTF-8`, `standalone="yes"`); `<originaltitle>` added for movies; `<uniqueid>` elements now flag the first ID `default="true"` (tmdb → imdb → tvdb precedence); `<ratings>` carries `<value>` and `<votes>`; `<actor>` now includes `<order>`. Genres and cast are split into individual `<genre>`/`<actor>` elements. Apostrophes are now escaped alongside the other XML entities. Empty fields are omitted rather than written as empty tags.
- **Flavour switch.** A `NfoFlavour` (Kodi/Plex/Jellyfin) selects minor per-target differences — currently, Jellyfin also receives `<played>` alongside `<watched>`. Default is Kodi (universal).

New unit tests assert well-formed XML, field mapping, genre/actor splitting, uniqueid default flagging, the ratings block, multi-episode block counts, XML escaping (including `&`, `<`, `>`, `"`, `'`), empty-field omission, and the watched/played flavour difference. The file-writing wrapper is exercised indirectly; its path helpers are tested directly.

---

## v1.4.0 Build 121 — {AbsoluteEpisode} rename token + version-tracked EXE filename

Adds anime absolute (series-wide) episode numbering to the rename engine, plus a fix so the published EXE filename can never drift from the build number again.

- **New `{AbsoluteEpisode}` token.** Renders the absolute episode number; honours pad specs (`{AbsoluteEpisode:000}`) and disappears inside a conditional `< >` block when unknown.
- **New Settings toggle — "Auto-detect absolute episode number"** in Settings → 🎌 AniList (default **off**). When enabled, `{AbsoluteEpisode}` is populated for TV episodes by a two-stage lookup:
  1. **Filename parse (primary, offline).** `FilenameParser.ParseAbsoluteEpisode` reads an absolute number from common fansub layouts — `[Group] Show - 153 [1080p]`, `Show - 153`, `Show E153` / `Ep153` / `Episode 153`, and trailing `Show 153 [BD]`. It never fires when a season/episode code (`S01E01` / `1x01`) is present (that number is season-relative), and rejects candidates that look like a year (1900–2099) or a resolution height (480/576/720/1080/1440/2160).
  2. **AniList relations-graph fallback (best-effort, network).** Only when the filename has no absolute number *and* the file is AniList-matched. `AniListApiService.ComputeAbsoluteEpisodeAsync` walks the `PREQUEL` relation chain backwards, summing each earlier entry's `episodes` count, and adds the in-season episode. On any uncertainty — a fork in the chain, a cycle, a missing episode count, or a network error — it returns null and the token resolves empty rather than emitting a confidently-wrong number. Runs only at rename time; live preview shows the filename-derived value.
- **`MovieMetadata.AniListId`** added (with Clone support) so the AniList ID is retained from search through to rename, enabling the fallback.
- **Fixed: EXE filename drift.** The project's `<AssemblyName>` was hardcoded to `v1.4.0.119`, so newer builds still published as that filename. The version is now defined once via a `<FullVersion>` property; `AssemblyName`, `AssemblyVersion`, and `FileVersion` all derive from it.

New unit tests cover absolute-number parsing (including the year/resolution/season-code guards) and `{AbsoluteEpisode}` token rendering, padding, conditional-block behaviour, and coexistence with multi-episode ranges. The AniList relations-graph walk is a live-network path and is intentionally not unit-tested.

---

## v1.4.0 Build 120 — Rename engine: conditional blocks, zero-pad control, multi-episode ranges

The filename builder (`FileRenameService.BuildFileName`) was rewritten from a flat `.Replace()` token chain into a small tokenizer. Three grammar additions, all opt-in or backward-compatible — every existing rename pattern produces byte-for-byte identical output.

- **Conditional blocks `< … >`.** An angle-bracketed segment is emitted only when every `{token}` inside it resolves non-empty; otherwise the whole segment (including its literal separators) is dropped. Example: `{ShowTitle}< - {EpisodeTitle}>` no longer leaves a dangling ` - ` for episodes with no title. A block with multiple tokens is dropped if *any* of them is empty. Single-level (no nesting — 80/20 by design). Square brackets `[ ]` stay literal, so the common `[{ImdbId}]` / `[{MPA}]` idiom is unaffected.
- **Zero-pad format control `{Token:00}`.** `{Season:00}`, `{Episode:000}` set the digit width. With no spec, Season/Episode keep the legacy width of 2, so old patterns are unchanged. Accepts both `00`-style (zero count) and `D2`/`d3`-style specs.
- **Multi-episode range detection.** New Settings → Rename Behaviour toggle **"Detect multi-episode ranges from source filename"** (default **off**). When enabled, renaming a TV episode inspects the *original* filename for a range — `S01E01-E03`, `S01E01-03`, `1x01-1x03`, consecutive `S01E01E02E03`, or bare `01_02` — and expands `{Episode}` to a range like `01-03` (respecting the pad width). The end episode must be greater than the start or the file is treated as single-episode. The range is read from the source filename only (no container field stores it); it does **not** rename already-named files and has no effect while the toggle is off.
- **Unknown tokens** (e.g. a typo'd `{Bogus}`) are now left intact in the output rather than silently dropped, making mistakes visible.

New unit tests cover range parsing (`FilenameParser.ParseEpisodeRange`), conditional blocks, pad widths, range expansion, unknown-token passthrough, and regression of the legacy movie/TV patterns. All pure logic — fully CI-testable under `NO_WPF`.

---

## v1.4.0 Build 119 — Write Diagnostic popup: Close button fix + lock during run

- **Fixed the Close button.** The per-step UI updates in the Full Write Diagnostic window used a blocking Dispatcher.Invoke, which saturated the UI thread while the 16 checks ran and left the Close click queued until the run finished — so it appeared dead. Step updates now use non-blocking Dispatcher.BeginInvoke, and the stray IsCancel flag was removed.
- **Buttons lock until the diagnostic completes.** Both Close and Export Log… now start disabled and are enabled together only when all checks finish. The title-bar X and Alt+F4 are blocked during the run as well, so the window can't be dismissed — and background work left orphaned — while checks are still running. The header notes the window stays open until complete, then switches to a completion message.

---

## v1.4.0 Build 118 — Memory & lifetime audit

A dedicated pass over event subscriptions, timers, disposables, and caches. Two genuine issues fixed; the rest of the audited areas were confirmed sound.

- **Fixed a session-growing leak in the FILES panel.** Each file added to the Files collection got a PropertyChanged handler via an anonymous lambda capturing the MainViewModel, and that handler was never removed when files left the collection. Every folder reload therefore left the previous files reachable and uncollectable. The handler is now a named method, detached when items are removed, and a new ClearFiles() detaches every handler before clearing (ObservableCollection.Clear raises a Reset with no OldItems, so per-item detach must be explicit). All Files.Clear() call sites route through ClearFiles().
- **Reduced rename-preview timer churn.** UpdateRenamePreview created a brand-new DispatcherTimer and Tick closure on every keystroke; it now reuses a single timer and a named handler.
- **Audited and confirmed sound (no change needed):** the API metadata cache is bounded (500-entry cap + lazy expiry eviction); the TV-tree poster cache uses a ConditionalWeakTable (self-collecting); FileSystemWatcher and CancellationTokenSource instances are disposed (watch services on window close, CTSs at their call sites); the per-file subscriptions inside the Duplicates group/file view models form a self-contained object island that GC reclaims together; and the duplicate hash cache is cleared after embeds and scans. The child-VM event wiring in the window shares the application lifetime, so it is collected as a unit at shutdown.

No behaviour change.

---

## v1.4.0 Build 117 — Phase 2 milestone: all child ViewModels WPF-free (except ICommand)

- New `IClipboardService` abstraction (WPF implementation + headless null default). `MediaHealthViewModel`'s "copy report to clipboard" now goes through it instead of calling `System.Windows.Clipboard` directly.
- **Milestone:** with this change, all five extracted child ViewModels — Search, Metadata, CopyMove, Duplicates, MediaHealth — now contain no direct WPF code references. Their only remaining WPF tie is the `System.Windows.Input.ICommand` interface, which is shared across WPF, Avalonia, and MAUI. Every Dispatcher, MessageBox, file/folder picker, clipboard, bitmap, and custom-window dependency has been routed through an abstraction (`IUiDispatcher`, `IDialogService`, `IClipboardService`, the command-requery seam) or a View-supplied callback.
- `MainViewModel` remains intentionally WPF-aware as the application coordinator (per the Phase 2 plan). The next decision is whether to also abstract its ~90 remaining WPF touchpoints or keep it as the platform shell and proceed to scoping Phase 3 (the shared Core project + a second UI head).
- Added a CI test for the null clipboard service. No behaviour change.

---

## v1.4.0 Build 116 — Phase 2: DuplicatesViewModel fully decoupled + TV tree poster caching

- **TV tree poster delay (partial fix):** show posters in the TV tree were decoded from JPEG synchronously on the UI thread, and a fresh decode happened every time the tree was rebuilt (filter, sort, or switching into Tree view). Decoded posters are now cached by the identity of their source bytes (via a ConditionalWeakTable), so repeated rebuilds and re-entry into Tree view reuse the already-decoded frozen bitmap instead of re-decoding. Known remaining cost: the `TvShowTree` getter still rebuilds all nodes and re-scans season folders for missing episodes on each access — that heavier rebuild is a separate, larger performance fix (caching the built tree and rebuilding only on real data change) planned for a future build.
- **Phase 2 — DuplicatesViewModel fully decoupled from WPF.** Following the dialog migration in Build 115: its scan-progress `Dispatcher.InvokeAsync` now goes through `IUiDispatcher`, and the custom side-by-side compare window is no longer constructed in the ViewModel — the View supplies it via a `CompareDialogRequested` callback that returns the chosen delete path. DuplicatesViewModel now references WPF only through the cross-platform `ICommand` interface. No behaviour change.

---

## v1.4.0 Build 115 — Phase 2: DuplicatesViewModel migrated to dialog abstraction

Continues Phase 2. No behaviour change.

- `DuplicatesViewModel` now uses `IDialogService` for all its standard dialogs: both folder pickers (source/destination), all six message boxes (batch delete/move confirm, network permanent-delete confirm, partial-failure warning, single delete/move confirm, error, and the import merge/replace prompt), and the three file pickers (reference-file open, cache export save, cache import open). Same prompts, buttons, and behaviour.
- It now references WPF only via `ICommand`, a `Dispatcher` block (batched UI updates during scan), and the custom `DuplicateCompareDialog` window. Those last two are deliberately deferred: the dispatcher block will move to `IUiDispatcher`, and the compare window — being a custom View, not a standard dialog — will be extracted via an event to the code-behind, both as their own focused follow-ups.
- The real `WpfDialogService` is injected at construction; headless contexts fall back to the safe `NullDialogService`.

---

## v1.4.0 Build 114 — Phase 2: dialog abstraction (Health Check migrated) + Help cleanup

Continues Phase 2. No behaviour change.

- New `IDialogService` abstraction over message boxes and file/folder pickers (platform-neutral `DialogButtons`/`DialogIcon`/`DialogResult` enums), with a WPF implementation that stays in the app and a headless `NullDialogService` that auto-cancels and never auto-confirms a destructive prompt.
- `MediaHealthViewModel` migrated to it: the faststart confirm, fix-complete summary, remux complete/failed, ffmpeg-missing, and re-embed confirm dialogs all route through the abstraction with identical text and buttons. It now references WPF only via `ICommand` and one `Clipboard` call (the latter to be abstracted next).
- `DuplicatesViewModel` (which also has file/folder pickers) is the next migration target.
- Added CI tests for `NullDialogService`.
- Help tab: fixed the Revision History so it reads strictly newest-first (an out-of-order Build 105 entry was relocated to its correct position), and expanded the terse Build 110–113 entries to the same level of detail as older entries. Updated the Media Health Check workflow to document the semicolon Warning and the "Re-embed Semicolon Files" button.

---

## v1.4.0 Build 113 — Phase 2: command framework decoupled from WPF CommandManager

The keystone Phase 2 change. Behaviour is intended to be identical to before; this is a coupling change, not a behaviour change.

- The `RelayCommand` / `AsyncRelayCommand` family no longer references WPF's `CommandManager` directly. CanExecute re-evaluation is routed through a new platform-neutral seam, `CommandRequery` (interface `ICommandRequeryProvider`).
- On WPF, the app installs `WpfCommandRequery` at startup (in `App.OnStartup`, before any ViewModel/command is created). It is backed by `CommandManager.RequerySuggested` / `InvalidateRequerySuggested()`, so the automatic enable/disable behaviour every button relies on is preserved exactly. The WPF reference now lives in one small provider class instead of being scattered through the command types.
- VM-level invalidate calls in `CopyMoveViewModel` (IsRunning) and `MetadataViewModel` (IsBusy) now go through `CommandRequery.Invalidate()` too.
- Result: the command classes and the cleaned child ViewModels reference WPF only through the cross-platform `ICommand` interface — a future Avalonia/MAUI host installs its own requery provider.
- Added CI tests for the `CommandRequery` seam (default safety, provider swap, handler routing).

What to verify after updating: command enable/disable behaves exactly as before — e.g. Search enables once you type a query, Embed/Apply enable when a file is selected, async buttons (Embed, Copy/Move, Health Check fixes) disable while running and re-enable when done, and the Health Check buttons enable based on their counts.

---

## v1.4.0 Build 112 — Phase 2: MetadataViewModel fully WPF-imaging-free + debounce cleanup

Continues Phase 2. No behaviour change.

- Removed a dead `BitmapSource ArtworkImage` property (and its `System.Windows.Media.Imaging` import) from `MetadataViewModel` — it was an unused leftover from the earlier extraction; the live artwork display binds to `MainViewModel.ArtworkImage` and to `RetrievedMetadata.ArtworkBytes` via the existing `BytesToImg` converter. `MetadataViewModel` now references WPF only through `ICommand`.
- Tightened the Build 111 rename-preview debounce to dispose the previous `CancellationTokenSource` when it's replaced, preventing accumulation of undisposed token sources during rapid typing.

Note: the remaining cross-platform blocker in the child ViewModels is not `ICommand` itself (shared across WPF/Avalonia) but `CommandManager.RequerySuggested` in the command classes, which is WPF-only. Replacing that auto-requery mechanism is a high-impact change affecting every command and will be done as its own carefully-tested build rather than folded into a sweep.

---

## v1.4.0 Build 111 — Phase 2: MetadataViewModel timer decoupling

Continues Phase 2. No behaviour change.

- `MetadataViewModel`'s rename-preview debounce no longer uses WPF's `DispatcherTimer`. It now uses a platform-agnostic `Task.Delay` + `CancellationTokenSource` debounce and marshals the result back to the UI thread via `IUiDispatcher`. Same 150ms debounce, same preview output.
- This removes the `DispatcherTimer` dependency from the ViewModel. The remaining WPF reference there (`BitmapSource ArtworkImage`) is scheduled for its own focused build, since changing the artwork property type touches the XAML `<Image>` binding and warrants isolated testing.

---

## v1.4.0 Build 110 — Phase 2: UI-dispatcher abstraction (cross-platform prep)

First step of Phase 2 (purifying the extracted ViewModels of WPF dependencies so they can move to a platform-agnostic Core project for Phase 3). No behaviour change.

- New `IUiDispatcher` abstraction (with a headless `NullUiDispatcher` default) decouples ViewModels from WPF's `System.Windows.Threading.Dispatcher`. The WPF-specific implementation (`WpfUiDispatcher`) is platform glue that stays in the app and is the only place referencing the WPF Dispatcher/CommandManager for this path.
- `SearchViewModel` no longer references `Application.Current.Dispatcher` or `CommandManager` directly — it calls `IUiDispatcher.InvalidateCommands()` instead. At runtime it receives a real `WpfUiDispatcher`; in headless contexts it falls back to the inline `NullUiDispatcher`. This is the proof-of-pattern that subsequent builds will apply to `MetadataViewModel` (DispatcherTimer) and the `MainViewModel` partials.
- Added CI tests for `NullUiDispatcher`. The `IUiDispatcher` abstraction is now compiled into the test project.

---

## v1.4.0 Build 109 — Re-embed semicolon-flagged files from Health Check

- New **"📝 Re-embed Semicolon Files (n)"** button on the Media Health Check panel, next to Fix All Issues. It loads every file flagged with the `SemicolonInComment` warning into the FILES panel and switches to that tab, ready for you to re-fetch metadata and Embed on the current (Build 105+) codec, which writes a clean, sanitised comment.
- The button is enabled only when at least one semicolon-flagged file is present and no scan/fix is running; its label shows the live count.
- Honesty note surfaced in the confirmation dialog: tags already lost to a pre-105 truncation cannot be recovered from the file itself — re-fetching from the metadata provider restores them. This is why the action loads files for a proper re-embed rather than silently rewriting the truncated on-disk comment (which would only sanitise the `;` without recovering dropped tokens).
- This complements "Fix All Issues", which intentionally excludes semicolon files because their remedy is a re-embed, not an ffmpeg remux.

---

## v1.4.0 Build 108 — CI build fix + semicolon check in Health Check

- **Fix:** Build 107 failed CI — `WriteSelfTest.cs` used `Path`/`FileInfo`/`Directory` which did not resolve in the WPF markup-compile pass (`CS0103`/`CS0246`). Switched those BCL IO calls to explicit aliases (`IOPath`, `IODir`, fully-qualified `System.IO.FileInfo`) matching the existing `SysFile` alias pattern, so resolution no longer depends on using-context.
- **Health Check now flags semicolons:** the Media Health Check runs a second pass that reads each file's embedded comment and flags any containing a `;` (new `SemicolonInComment` warning). These are files whose stored tags may have been truncated by a pre-Build-105 write; the suggested fix is to re-embed them on Build 105+. The flag is a Warning (never masks a more serious container error) and is excluded from the ffmpeg "Fix All" set since it is resolved by re-embedding, not remuxing.
- Tests added for `CheckEmbeddedComment` (flags a semicolon, ignores clean text, never masks an error).

---

## v1.4.0 Build 107 — Built-in Full Write Diagnostic tool

- Enabling **Settings → Write Error Diagnostics → "Enable full diagnostic dump"** now also reveals a **"🩺 Run Full Write Diagnostic on a File…"** button. It folds the entire v1–v16 investigation that found the Build 105 semicolon bug into a one-click tool: pick a file (defaults to your Move/Copy destination folder), and it runs all 16 write checks against a **safe copy** (the original is never modified), streaming a green check or red cross per step with details, finishing with a plain-language interpretation of where (if anywhere) the write breaks down, and an **Export Log…** button to save the full report wherever you like.
- New engine `WriteSelfTest` implements the 16 checks (basic round-trip, comment+description, full field set ±artwork, same-drive write, overwrite, length tolerance, the file's own artwork, atom/faststart layout, determinism, the file's real description, the semicolon-truncation probe, Encode sanitization, full encoded round-trip, atomic temp+replace, and end-to-end VerifyWritten). It is UI-free and unit-tested.
- Help tab: Revision History and the Recovery workflow document the new tool and when to use it.

---

## v1.4.0 Build 106 — Optional diagnostic dump + Help updates

- The full per-file write diagnostic that isolated the Build 105 semicolon bug is now retained as an **opt-in** tool instead of being removed. New setting: **Settings → Write Error Diagnostics → "Enable full diagnostic dump"** (default OFF). When enabled, every embed appends a detailed report to `%TEMP%\vme_artdump\<filename>.diag.txt` capturing, at each pipeline stage (pre-write, after temp copy, pre-Save, post-Save), the MP4 atom layout (ftyp/moov/mdat/udta/ilst + faststart verdict), TagLib# tag state, the intended comment with parsed tokens, and compressed-artwork validity. It has no effect on the write itself and is fully guarded.
- Help tab: Revision History updated (Builds 105/106), and the Recovery workflow now documents the recommended steps for a persistent write failure — remux → replace, re-embed on the current build, and finally the diagnostic dump.

---

## v1.4.0 Build 105 — ROOT CAUSE FIX: semicolon truncated the metadata comment

This is the fix for the long-running "metadata embeds then reverts on rescan" / "Write Failed" problem that affected only *some* files (e.g. "A Taste of Hunger (2021)", "Dr. STONE S02E04").

**Root cause:** TagLib# 2.3.0 truncates the MP4/Apple comment atom (©cmt) at the **first semicolon (`;`)** when writing. VME packs its structured metadata as `[VME:...]` tokens appended to the END of the comment, after the plot description. So any file whose description contained a semicolon had its entire token block silently cut off at write time — the IMDB/TMDB IDs, rating, MPA, and all TV episode fields were dropped, and the file kept its previous comment. On the next Library scan the file therefore appeared to "revert" to its pre-embed state. Files whose descriptions had no semicolon were unaffected, which is why it hit only some files.

This was isolated with a sequence of standalone diagnostics: synthetic comment text of any length wrote fine, but the real descriptions failed at a fixed point; character-class elimination then pinned it to the semicolon, and the truncation position exactly matched the read-back length on both test files.

**Fix:** `VmeCommentCodec.Encode` now sanitizes semicolons (replacing `;` with `,`, which reads naturally in prose) in the description and in free-text token values (show/episode titles) before building the comment, so the token block can never be truncated away. Decoding is unaffected.

**Tests:** added regression tests using the exact real "A Taste of Hunger" and "Dr. STONE" descriptions, asserting the output contains no `;` and that all tokens still decode. Also a direct `Sanitize` test.

Diagnostic instrumentation from Builds 101–104 has been removed now that the cause is found; the artwork-free write fallback (Build 102) and full-token post-write verification (Build 96) remain as defense-in-depth.

---

## v1.4.0 Build 104 — Comprehensive write diagnostic dump

- Expands the Build 103 dump into a full per-file snapshot written to `%TEMP%\vme_artdump\<name>.diag.txt`, captured in ONE embed attempt and firing for every file (with or without artwork, movies and TV episodes alike). Intended to confirm whether the same root cause affects both "A Taste of Hunger" and "Dr. STONE S02E04".
- Each report records, at four pipeline stages (pre-write original, temp-after-copy, pre-Save with tags set, post-Save after handle release): the MP4 atom layout (ftyp/moov/mdat/udta/ilst offsets and a faststart/moov-at-end verdict), TagLib# tag state (tagTypes, Title, Comment length+preview, Description length, picture count/size, Apple comment length), the exact intended comment with parsed tokens, the metadata object, and compressed-artwork JPEG validity. The post-Save stage reveals definitively whether Save() committed or silently left the old comment.
- Diagnostic only — no change to write behaviour.

---

## v1.4.0 Build 103 — Artwork-output dump for diagnosis

- Seven standalone diagnostics have now cleared the file, container, A: drive, File.Replace, in-place write, comment length (100–1000 chars all round-trip), and pre-existing-tag overwrite. The only remaining unreproduced variable is the actual output of `CompressArtwork` (System.Drawing/GDI re-encode), which cannot be produced outside the running app.
- This build dumps the exact compressed artwork bytes and comment string to `%TEMP%\vme_artdump\` during a write, so the real GDI output can be loaded into the standalone diagnostic and tested directly. Diagnostic only — no behaviour change to the write.

---

## v1.4.0 Build 102 — Artwork-free write fallback + fuller diagnostic

- Standalone diagnostics cleared the file, container, artwork bytes, field ordering, the A: drive, File.Replace, and in-place writes — every operation works in isolation. The one app step never reproducible standalone is `CompressArtwork` (System.Drawing re-encode) feeding `tag.Pictures`, so the prime remaining suspect is the picture atom disturbing the comment atom on this specific container.
- **Automatic artwork-free retry:** when a write fails post-write verification and artwork was being embedded, the app now retries once on a fresh temp copy WITHOUT artwork. If that succeeds, the text metadata (IDs, rating, MPA, TV fields) is preserved and the file's existing cover art is left untouched — turning a total failure into a partial success.
- **Fuller diagnostic:** the verification-failure message now reports the verify file's TagTypes, the intended vs read-back comment lengths, and a readback preview, so the remaining unknown is fully visible.

---

## v1.4.0 Build 101 — Write-verification diagnostic instrumentation

- Standalone testing proved TagLib# writes and reads the VME comment tokens correctly on the reported problem file in every configuration (with/without real 67KB artwork, short and 737-char comments) — so the container, file, artwork, and TagLib# are not the cause. The remaining possibility is an asymmetry inside the app's own write/verify comparison.
- This build adds diagnostic output to the post-write verification failure path: it logs (and appends to the error dialog) the intended IMDB token versus the read-back IMDB token, so a verification mismatch can be pinpointed exactly rather than inferred. No behaviour change to the write itself.

---

## v1.4.0 Build 100 — Write-failure dialog layout fix

- **Fix:** the "Write Failed" dialog packed five buttons (Open in fallback app, two Remux options, Copy, Close) into a fixed 720px non-resizable window using a horizontal StackPanel. The total button width exceeded the window, so the right-aligned row overflowed off the left edge and clipped the first button — e.g. "🔧 Open in TagScanner" showed as "in TagScanner". The window is now wider (880px) and resizable, and the buttons live in a WrapPanel so they reflow to a second row instead of clipping at any width.
- **Note on the underlying write failure:** for a file where verification reports the comment-token fields (IMDB/TMDB IDs, MPA, rating) were not committed while Title succeeds, the container cannot reliably store the embedded comment block — the genuine fix is Remux → .mp4 (fix + faststart), which rebuilds a clean container with the moov atom at the front so tags can be written. The remux + Replace Original flow then re-embeds the original metadata (with artwork, per Build 98).

---

## v1.4.0 Build 99 — Remux cache eviction on extension change

- **Fix:** after Remux → Replace Original, the library cache was evicted for the original path and the candidate path, but NOT for the actual final path when the container extension changed (e.g. original `.mkv` remuxed to `.mp4`, final name `Movie.mp4`). A stale cache entry under that final path could then be served on the next Scan Library, contributing to metadata appearing to revert after a remux. The final path is now also evicted.
- This was one mechanism (specific to remuxed files) within the broader family of write→cache→scan persistence issues addressed across Builds 92–98. It is not the root cause of reverts on files that were never remuxed — those were the `SyncLibraryEntry` early-return/in-memory mask (Build 92) and the first-save cache loss (Build 95).

---

## v1.4.0 Build 98 — Remux auto-embed and context-menu fixes

- **Remux → Replace Original → auto-embed:** the auto-embed that restores metadata into the freshly remuxed file now goes through the single source-of-truth projection (passing the loaded `VideoFile`), so the FILES panel reflects verified disk content and the disk-verified badge, instead of optimistically showing the intended metadata before it was confirmed on disk. Combined with the Build 97 verification handle fix, the embed that previously failed after a successful replace should now succeed (or give an honest diagnosis).
- **Artwork preserved on remux:** the original metadata captured before replacing is now read WITH artwork (was a fast/no-artwork read), so the remuxed file keeps its cover art on auto-embed rather than losing it.
- **Context-menu label fix:** the FILES-panel right-click item "Open in fallback app (e.g. TagScanner)" could render partially cut off; shortened to "Open in fallback app…" with the TagScanner/MediaInfo example moved into the tooltip.

---

## v1.4.0 Build 97 — Verification false-positive fix (file-handle ordering)

Follow-up to the Build 96 full-token verification. A user reported that a file which "wrote successfully" in older builds was now flagged as a failed write, and that even a remuxed copy failed — yet on rescan the file still showed its pre-write metadata (a genuine revert).

- **Root cause of the false failures:** the post-write verification re-opened the file with `File.Create` (a TagLib# open) while the *write* handle was still open inside the same `using` scope. Reading back tags through a second handle while the first hadn't released could return a partially-flushed/locked view, so verification reported phantom "fields not committed" failures on files that actually wrote correctly — including freshly remuxed ones.
- **Fix:** the tag-write now runs in its own `using` block that fully releases the file handle *before* verification re-opens it. Verification reads a settled file.
- **Description no longer hard-verified:** the free-text Description field is excluded from the pass/fail verification. Some containers truncate or normalise long comment atoms, which would fail an otherwise-correct write. Structured tokens (rating, IDs, MPA, watched, all TV fields) are still strictly verified — those are what matter for data integrity.
- **Note on genuine reverts:** when a file's metadata truly does not survive (rescan shows pre-write values), the write path now exhausts its temp-copy and in-place retries and surfaces a diagnosis that recommends a faststart remux. The remux uses lossless `-c copy -movflags +faststart`, which relocates the MP4 moov atom to the front so tags can be written — and with this build's handle fix, the remuxed file is verified correctly instead of false-failing.

---

## v1.4.0 Build 96 — Phase 2: Self-verification and recoverability

Builds on the Phase 1 single-projection foundation. The goal: a silent partial-write or revert should be impossible to miss.

### Full-token post-write verification
- After every embed, the write path re-reads the file and now verifies the **complete VME token set** (rating, IMDB/TMDB IDs, MPA rating, watched flag, and all TV episode fields), not just the Title. A container that silently dropped, say, the episode tokens previously passed the Title-only check and reverted on the next scan; now the write reports failure with the exact list of fields that did not commit.
- Verification is only enforced for formats that claim full-tag support (MP4/M4V/MKV/MOV). WebM/WMV/AVI, which already surface a capability warning, keep the Title-only check so the stricter verification doesn't produce false failures on formats that genuinely can't store the token block.
- The comparison logic lives in a new pure `VmeCommentCodec.VerifyWritten` method — case-insensitive, whitespace-trimmed, and it only checks fields that were actually set (no false positives for blank fields).

### "What's actually on disk" indicator
- The FILES panel now shows a per-file verification badge: green "✓ verified on disk" when the post-embed disk re-read matched the intended write, amber "⚠ not verified" when it did not. This makes the difference between "verified disk content" and "an in-memory snapshot that might revert" visible rather than hidden. Backed by a new `VideoFile.DiskVerified` state set during the single-projection sync.

### Tests
- New `VerifyWritten` unit tests (6) cover identical match, dropped rating, dropped episode fields (the Dr. Stone silent-revert scenario), unset-field false-positive guard, case/whitespace insensitivity, and the watched-false case. Pure logic — run unskipped in CI.

---

## v1.4.0 Build 95 — First-save cache persistence bug (caught by Phase 1 tests)

The Phase 1 integration tests did their job: they failed on first CI run and exposed a real, long-standing production bug in the cache persistence layer.

- **Bug:** `LibraryCacheService.SaveAsync` used `File.Replace(tmp, target, null)`, which throws `FileNotFoundException` when the target cache file does not yet exist — i.e. on the **first save for any library folder** (fresh install, or first scan of a newly added folder). The exception was swallowed by a silent `catch { }`, so the entire first cache write was lost and nothing persisted until some later save happened to run against an existing file. This compounded the "metadata reverts after restart" symptom on fresh setups.
- **Fix:** use atomic `File.Replace` only when the target already exists; otherwise `File.Move(..., overwrite: true)` to create it. The save `catch` now logs the failure to debug output and cleans up any orphaned `.tmp` file instead of swallowing silently — a fully silent catch is how this stayed hidden.
- All 5 `LibraryCachePersistenceTests` now pass (movie round-trip, TV-episode fields, stale invalidation, rename eviction, ghost pruning).

---

## v1.4.0 Build 94 — CI fix for Phase 1 tests

- Fix: the new `LibraryCachePersistenceTests` failed to compile in CI (`CS0246: LibraryEntry could not be found`). The test project compiles a hand-picked subset of source files rather than referencing the WPF main project, and `LibraryModels.cs` / `LibraryCacheService.cs` / `SubtitleDetector.cs` were not in that list.
- Added those three files to the test project's compile list.
- Guarded the WPF-only members of `LibraryModels.cs` under `#if !NO_WPF`: the `BitmapSource CoverSource` property and its `DecodeCoverArt` helper on `LibraryEntry` (the `CoverArt` byte storage the cache uses stays available unconditionally), and the entire `LibraryTab` class (a UI-only view-model using `CollectionViewSource`/`ViewModelBase`, irrelevant to cache logic). No behaviour change in the main WPF build, which always compiles these.

---

## v1.4.0 Build 93 — Phase 1: Foundation stabilization

This build pays down the architectural debt behind the recurring library state bugs, rather than adding features. No user-facing feature changes; the goal is that the revert class of bug cannot recur.

### Removed dead parallel state
- Deleted `LibraryViewModel` entirely. It was a half-wired shell holding its own `Entries`, `Tabs`, `View`, `Columns` and command set that the UI never bound to — the actual library state and commands live on `MainViewModel` (`LibraryEntries`, `LibraryView`, `LibraryTabs`, `TvShowTree`, `ScanLibraryCommand`, etc.). Two parallel "library entry" collections were a standing source of "which collection am I updating" confusion. Its only live effect, a column-visibility callback on tab change, is already handled by the real tab-selection path — verified before removal, so behaviour is unchanged.

### Single source-of-truth projection for metadata
- A file's metadata can live in four places: disk tags, the FILES-panel `VideoFile.EmbeddedMetadata`, the `LibraryEntry` grid row, and the persistent cache. Disk is the only authority. `SyncLibraryEntry` is now the one method every embed path funnels through; it does a single fresh disk read and projects that into all representations in one place.
- It now also refreshes the FILES-panel `VideoFile.EmbeddedMetadata` (via an optional parameter). Previously only the single-file path did this; the batch and TV-batch paths left the panel object holding a pre-write snapshot — the same revert class one layer up.
- Grid-entry and cache-entry field mapping is now a single shared local helper, so the two can no longer drift apart.
- All three embed paths (single-file, batch, TV batch) pass their `VideoFile` so the panel, grid, and cache update together.

### Tests — integration coverage for the bug class that kept recurring
- New `LibraryCachePersistenceTests` (5 tests) exercise the embed → Put → SaveAsync → (new instance) Load → TryGet lifecycle — the close/reopen cycle where metadata used to revert. These run unskipped in CI because the cache is pure logic (no TagLib# container needed). Coverage: movie round-trip, TV-episode fields round-trip (guards the "Dr. Stone S02E04 untagged" symptom), stale-file invalidation, rename old-path eviction, and ghost pruning.
- Total: 80 test methods across 10 test files.

---

## v1.4.0 Build 92 — Library persistence root-cause fix

### Library metadata no longer reverts after scan / restart (the persistent bug)
- **Root cause:** `SyncLibraryEntry` trusted the in-memory metadata object as the cache's source of truth and returned early (`if (entry == null) return;`) before updating the cache whenever a file was not yet in `LibraryEntries` (e.g. added via Add Files/Add Folder rather than a library scan). The persistent cache kept stale or absent data, so the next scan or app restart reverted the grid to the pre-embed values. The in-memory `_recentlyEmbedded` forced-read set masked this within a session but is wiped on restart — which is why "close and reopen" reverted.
- **Fix:** `SyncLibraryEntry` now re-reads the file from disk after every embed and writes that authoritative result into both the grid entry and the persistent cache. The cache is updated **unconditionally** — even when the file is not yet in `LibraryEntries`. On rename it evicts the stale old-path cache entry so a future scan can't resurrect pre-rename metadata.
- All three embed paths (single-file, batch, TV batch) now call `SyncLibraryEntry`; previously only the single-file path did.
- FILES panel `EmbeddedMetadata` is refreshed from disk after a single-file embed so the panel reflects exactly what was persisted.
- TV-tree refresh from `SyncLibraryEntry` is marshalled to the UI dispatcher, since batch embeds call it from background tasks.

### TV tree — tagged episodes no longer shown as "untagged"
- Dr. Stone S02E04 and similar correctly-tagged episodes were appearing as "(untagged — embed metadata)" placeholders. This was a downstream symptom of the revert bug (a reverted episode lost `IsEpisode` and was re-surfaced by the folder gap-scanner), plus the gap-scanner not excluding episode numbers already represented by a real `LibraryEntry`.
- **Fix:** `InsertMissingEpisodes` now receives the set of already-tagged episode numbers and only flags a gap slot as "untagged" when a physical file exists **and** no tagged entry already covers that episode.

---

## v1.4.0 Build 91 — Library in-place merge + binding/stability fixes

- Library in-place merge — `LibraryEntries.Clear()` removed; entries updated/added/removed selectively to preserve in-memory embed updates
- `MarkAsEmbedded` forces a fresh TagLib# read for embedded files on next scan
- Binding fixes: `SubtitleSearchResults`, `InvBool`, `BoolToWatchedLabel`, `WriteStatus.Untouched`
- Stability: `CanScanLibrary` checks `!IsBusy`; `ConcurrentDictionary` cache index; Trakt token-refresh semaphore; static `HttpClient` singleton
- New: subtitle panel, Undo Batch button, Save Layout column sync, Export All NFO, watch progress badge, auto update check

---

## v1.4.0 Build 90 — Quality pass and pre-release fixes

### Functional improvements
- Fingerprint cache import now supports **Merge vs Replace** with no restart required
- Quick Scan now honours excluded patterns (previously only respected in Deep Scan)
- Cross-stage duplicate group deduplication — same file pair caught by multiple stages appears only once
- TMDB popularity score used as tiebreaker in search ranking
- Standard tag fallback reads IMDB ID, rating, MPA from Apple tag atoms (files tagged by external tools)
- Health Check: **Fix Extension** renames mislabelled files instantly (no remux, no re-encode)
- TV batch logs library gaps for skipped files (no S##E## code)
- Watch folder completely rewritten: silent seed pass prevents startup flood; FSW buffer-overflow recovery does immediate poll instead of waiting

### Thread safety
- `ConsoleLog.Insert` routed through dispatcher-aware `Log()` helper across all 122 call sites
- Fixes `NotSupportedException` on CollectionView from background threads (Trakt startup, library scan)

### Infrastructure
- Library cache auto-prunes ghost entries on every scan
- Fix All Faststart uses `DriveCapabilityService` for worker count (HDD: 1–2 workers, NVMe: 12–16)
- `VmeCommentCodec` extracted as pure-logic class, testable without TagLib
- Language dropdown now shows only languages with actual translations (removed 0-key entries)
- TMDB attribution links added to splash screen and Help → Credits section
- Batch search throttled to 3 concurrent slots + 350ms gap to stay within TMDB rate limits
- Recycle Bin delete handles network paths (confirms permanent delete, falls back gracefully)
- Settings tab redesigned with ListBox navigation (8 categories, replaces 23-GroupBox scroll wall)
- Recommended Workflow redesigned as interactive ComboBox selector (9 topics, replaces 43-step list)
- Help tab: 7 previously undocumented features added to workflow steps

### Tests
- `MetadataWriteTests` (8 tests) — real MP4/MKV file write + read-back round-trips
- `MetadataRoundTripTests` (10 tests) — VME comment codec encode/decode
- Total: 74 test methods across 9 test files

### CI
- GitHub Actions updated to `checkout@v4.2.2` / `setup-dotnet@v4.3.1`

---

## v1.4.0 Build 89 — Media Health Check + Deep Scan polish

- Media Health Check: detect and fix MP4 no-faststart, extension/container mismatch, zero-byte files, unreadable headers
- Fix All Faststart with parallel ffmpeg execution and IsFixing banner
- Deep Scan audio fingerprint: buffer overflow recovery, FSW restart with immediate poll
- Remux commit workflow (Replace Original / Restore Original)
- Startup orphan sweep for `.faststart.tmp.*` and `.remux.*` files
- Library cache statistics in scan status line

---

## v1.4.0 Build 77–88 — Library and Duplicates

- Library tab: multi-folder support, tabbed display, TV show tree with gap detection
- Library watch service (MultiWatchFolderService)
- Library cache with drive-aware parallel scanning
- Duplicate detection stage 4: alternate version detection
- Chromaprint audio fingerprint deep scan with persistent cache
- FastCopy integration for bulk duplicate moves
- XLSX library export
- Smart Organisation routing for Move/Copy

---

## v1.4.0 Build 46–76 — Integrations and Reliability

- Trakt.tv watch history sync with DPAPI token storage
- OpenSubtitles subtitle download
- NFO export for Kodi/Jellyfin/Plex
- AniList anime search provider
- MKVToolNix mkvpropedit integration for proper Matroska cover.jpg
- Write failure diagnosis (read-only, process lock, network, permissions)
- Recovery dialog for crash orphans
- Dark/Light theme with DynamicResource throughout

---

## v1.0.0 Build 1 — Initial Release

- Full metadata read/write via TagLib#
- TMDB + OMDB API integration
- Batch folder processing
- Dark/Light theme
- Portable single-EXE with config.json in app directory
