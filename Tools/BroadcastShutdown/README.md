# Reliable Broadcast Shutdown — Phase 1

Implemented locally in the Unity project. No backend source, live Supabase data, scenes, prefabs, or button layouts were changed. No deployment, commit, or push was performed.

## Completion contract

The existing Stop action stops acquisition and holds the existing Global UI overlay while it runs bounded cleanup. A new broadcast is allowed only after acquisition has stopped, publication teardown has an identity-matched stopped acknowledgement (or registration was never attempted), a fresh Supabase GET confirms the exact current session inactive, an exact inactive-filtered DELETE is attempted, and a fresh exact GET confirms the row absent (or this run never attempted activation and has no session ID), and the existing Prayer State reset completes.

The sequence remains acquisition stop → existing bounded audio drain → existing END invocation → scoped publication stop → activation settlement → exact database deactivation, fresh inactive verification, exact DELETE, fresh absence verification, local reset, then Start availability. A drain timeout is reported separately; it must not strand the remote broadcast or claim that final audio was fully recognized. END remains the existing best-effort notification, without subscriber acknowledgement.

On partial failure the overlay closes, the existing warning panel displays a six-second message, and the existing Stop control remains available for retry. A genuine offline warning remains governed by the existing network-state behavior. Start remains blocked. Retries retain the original capture, broadcast, mosque, Imam, and publication proof; they skip completed drain/END and confirmed publication teardown, and resume database cleanup at its retained stage. Before deletion they retry deactivation and fresh inactive verification; after an attempted deletion they first read the exact row, accept fresh absence, or reverify inactive before retrying DELETE. They do not repeat a successful deactivation unnecessarily. Navigation, logout and application quit check verified completion before continuing.

Disabling the coordinator releases its loading ownership and retains unresolved cleanup in the same component instance. Re-enable and press Stop to reconcile the original session.

## Exact-session handling

The PATCH includes broadcast ID, mosque ID and Imam ID, plus the active-status filter. Its response never confirms shutdown. An exact-ID GET must contain exactly one matching inactive row. Only after capture and publication teardown are also confirmed can Unity DELETE that same row with all three identity filters and `status=eq.inactive`. A fresh exact GET must then return an empty array. DELETE HTTP success alone is insufficient. All reads request no-cache/no-store.

A retained `shutdownDeleteAttempted` stage records that this lifecycle verified inactive and attempted deletion. On retry a fresh absent-row result completes database cleanup; an inactive row is freshly verified before another conditional DELETE. A freshly reactivated exact row returns to the deactivation stage. Failed/malformed reads retain the deletion stage, allowing a lost deletion/verification response to be recovered later. Absence without a prior verified deletion attempt is never accepted as shutdown proof. All failures retain the exact session identity and block Start. Historical rows are neither queried nor deleted. Each attempt has at most two database rounds with five-second request timeouts and a one-second delay. Missing identity never broadens a mutation.

Start now reads active sessions by Imam account (without a mosque filter) before server preparation/reset and again immediately before insertion. A nonempty, malformed or failed response rejects Start with the existing warning UI. Each accepted Start inserts a new row and retains only that returned ID; no historical row is reactivated or adopted. Activation tracking is cleared in finally, and Stop retains its bounded wait for in-flight activation. Post-activation failures still use exact-session verified shutdown.

## Authored files

All paths below are relative to the Unity project root.

| File | Change |
| --- | --- |
| `Assets/Authentication/Scripts/Broadcast/ImamBroadcastSessionManager.cs` | Entry guards, existing button/loading orchestration, exact activation selection, shared startup-failure cleanup, exit/quit checks, documentation |
| `Assets/Authentication/Scripts/Broadcast/ImamBroadcastShutdown.cs` | New partial: verified shutdown, bounded retry/reconciliation, preserved identity, exception/UI cleanup, disable handling, XML documentation |
| `Assets/Authentication/Scripts/Broadcast/ImamBroadcastShutdown.cs.meta` | Unity metadata for the new partial source |
| `Assets/Authentication/Scripts/STT/ImamAudioCaptureManager.cs` | Exact stopped acknowledgement result and retry of unconfirmed teardown with retained proof; corrected documentation |
| `Assets/Authentication/Scripts/Global/GlobalUIManager.cs` | Bounded warning using the existing panel; version guard preserves newer network warnings |
| `Assets/Authentication/Scripts/AutSc/LogoutManager.cs` | Preserve credentials/scene when shutdown is unconfirmed; documentation |
| `Assets/Authentication/Scripts/Annoucement/SceneNavigator.cs` | Prevent navigation after unconfirmed shutdown; documentation |
| `Assets/Authentication/Scripts/ProfileSc/ima/ProfileManager.cs` | Prevent logout after unconfirmed shutdown; documentation |
| `Tools/BroadcastShutdown/prepare_tests.py` | Extract production methods into an offline test harness and derive current compilation inputs |
| `Tools/BroadcastShutdown/ShutdownTests.cs` | Focused coroutine/transport regression harness |
| `Tools/BroadcastShutdown/Run-Checks.ps1` | Offline regression and application compilation runner |
| `Tools/BroadcastShutdown/README.md` | Implementation contract, limitations, tests and Android validation |
| `Tools/BroadcastShutdown/.gitignore` | Exclude generated local test/build artifacts |

`CHANGE_MANIFEST.json` records before/after hashes for the six preexisting modified source files and the backup location. `SOURCE_CHANGES.patch` records their scoped diff plus the new partial. The project had no Git metadata; five existing files were snapshotted before editing; the Global UI logical baseline was reconstructed by removing only the additions documented in its diff. `GeneratedMethods.cs`, `compile_current.rsp`, compiler outputs, copied Newtonsoft assembly and logs are generated verification artifacts, not application source changes.

## Checks

Run from the project root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/BroadcastShutdown/Run-Checks.ps1
```

The runner accepts `-Python` and `-UnityData` to override local tool paths. It uses the existing Unity 6000.0.68f1 references and compiler, without launching Unity, installing packages, invoking a live endpoint, or writing Unity build outputs. The harness compiles the production shutdown partial and extracts actual stop entry/exit, activation, publication-stop and warning-timer methods. Unity objects, timing and transport are mocked; this is not an Android or Unity Play Mode test.

All 47 offline regression groups passed, and current application compilation completed with zero errors. Results are saved in `TEST_RESULTS.log`, `TEST_COMPILE.log` and `UNITY_COMPILE.log`. The regression groups cover normal ordering, empty/mismatched rows, lost responses, retry identity, partial publication/database failure, bounded activation waiting, exceptions, duplicate/overlapping Stop, interruption, navigation boundary, warning expiry, and activation identity preservation. Additional start tests cover account conflicts, unavailable/ambiguous reads, missing identity, fresh-row insertion, retry after inactivity and rejection before server preparation. The full current application sources are compiled separately with existing warnings retained in the log.

## Remaining limitations

- This phase retains unresolved identity/proof in memory, not across Android process death, force-stop, device reboot, or destruction through an uncoordinated scene transition. Those cases still require external reconciliation; this change does not guarantee remote cleanup after process termination.
- A lost creation POST response can leave no trustworthy exact broadcast ID. The application deliberately blocks Start and requests session verification rather than guessing a row or issuing a broad PATCH. Retrying cannot manufacture the missing identity.
- A server 404 or expired/missing publication proof is not treated as proof of stopped ownership. Such failures remain blocked until the scoped backend stop can be confirmed; a readiness-false response is insufficient evidence.
- Preexisting historical rows are not swept or used to gate current-session shutdown completion. Only the retained current session is deleted during its verified Stop sequence; Start does not clean history. No backend ownership, lease, recovery or schema behavior was changed.
- END_BROADCAST remains best effort. Remote database verification and publication shutdown do not acknowledge delivery/rendering to every Worshipper.
- The full compilation is a local C# compilation using Unity references, not an APK build, IL2CPP run, device microphone test or validation of deployed backend compatibility.

## Android validation before release

1. On the Imam device, perform repeated Start → speak → Stop cycles while multiple Worshippers observe. Confirm the existing overlay covers the transition; Start becomes usable only after exact shutdown verification. Confirm final audio, Quran Locator, Word Cursor, Prayer State and recovery behavior remain unchanged.
2. Disconnect/reconnect networking separately during drain, backend stop and Supabase deactivation. Confirm loading ends after bounded cleanup, the warning is visible, Stop becomes reachable, and retry reuses the old session without repeating END or drain. Confirm a successful publication stop alone never unlocks Start.
3. Validate successful PATCH, already-inactive row, empty returned rows and lost responses against a controlled test environment. Confirm only the intended ID changes, and another mosque/Imam/session is never targeted.
4. Stop during preparation, activation, registration, Prayer Context/PCM preparation and microphone startup. Repeat Stop rapidly and attempt Start during cleanup. Confirm late callbacks cannot revive the stopped run or unlock Start early.
5. Test scene navigation, both logout paths, normal quit, component disable/re-enable, background/resume and final-audio timeout. Failed coordinated exits must preserve credentials and the original session. Treat OS process termination as the explicit limitation above.
6. Capture device logs with phase timestamps and broadcast/audio IDs, backend stop responses and database verification results. Do not log credentials or capabilities. Verify the deployed build actually matches these local sources; session 189's original cause remains unproven.

The following earlier notes describe implementation history; the current completion contract above and Stop-time deletion section below take precedence.

## Strict verification follow-up (24 November 2026)

The actual scene-bound `StopBroadcastByImam` method now retries unresolved cleanup before its inactive/prayer-answer guards. The shared Start entry uses `IsBroadcastShutdownComplete`; a late startup-failure callback cannot restore Start over pending cleanup. Completion requires normal coroutine traversal and the current generation, so disposing an interrupted attempt cannot declare success. Identities are retained on every failure and cleared only after all completion gates pass.

Regression coverage now includes a successful PATCH followed by an active/missing/wrong/malformed/timed-out exact GET, exact-session-only request scope, actual PATCH retries after a still-active read, database revalidation after partial failure, the real Stop UI retry (including a pending prayer answer), late startup callbacks, pre-activation cancellation without database operations, and twenty repeated cycles. Mocks reject unexpected requests and unused response fixtures.

This is a point-in-time persisted-state check through the configured Supabase REST access. Unity-only reads cannot fence a later independent database writer or turn a timed-out activation into a server-enforced terminal transition. Process-death recovery remains the in-memory limitation documented above. No APK was built, installed or device-tested by this follow-up; no live services were called.

## Current-session scope review (25 November 2026)

Removed the owner-wide active-session GET, zero-count requirement and Content-Range dependency. They are unnecessary to confirm the current session inactive and could block on unrelated historical rows. Restored the Phase 1 no-activation exception: when this run never attempted activation and has no exact session ID, there is no current database row to deactivate. If activation may exist but its ID is missing, cleanup still fails closed.

Retained the fresh exact GET after every PATCH, identity matching, fail-closed Start guard, identity retention, working scene-bound Stop retry, per-attempt database confirmation invalidation and interruption/generation protection. An unsuccessful verification automatically repeats the actual exact-row PATCH and GET (up to two rounds per attempt, five-second request timeouts, one-second delay); after exhaustion, Stop retries the same retained identity. Confirmed drain/END/publication work is not repeated unnecessarily. No session-manager changes were needed for this scope correction.

## Same-account Start protection (25 November 2026)

An active row for the same Imam blocks Start across mosques. The existing Arabic warning tells the user to stop the broadcast on the device that started it. Rejection restores the local pre-start UI without adopting the existing row, database writes or server preparation/reset. Failed checks request a retry rather than treating the account as available. The shared startup path covers manual and automatic Start.

Removed historical-row activation PATCHes. Each accepted attempt creates its own row through the existing POST endpoint. This avoids two devices racing to reuse the same inactive ID and the losing device later stopping the winner's row. A lost POST response remains fail-closed with unknown identity, as before; the client never guesses ownership from an account lookup. Current-session shutdown GET verification, actual PATCH retries and Stop UI retries remain intact. Historical-row checks are only a Start restriction, not a shutdown completion condition.

Concurrency limitation: neither of the fresh reads is a lock. Two devices can both read no active row and insert different active rows. No existing database uniqueness guarantee has been verified. The smallest additional safeguard, requiring approval, is a partial unique index on the existing broadcast_sessions imam_id for rows whose status is active (after reviewing existing duplicates and RLS). With the new insert-only clients this atomically admits at most one active row per Imam. If the existing schema cannot support that constraint, a transactional database operation providing equivalent serialization is needed. No schema, backend, service or production data changes were made. All participating devices must use the updated client; legacy clients can still contain unsafe reactivation logic.

Checks are offline with mocked Unity/transport. No APK build/install or live broadcast was performed. A production rollout still needs installed-build verification and two-device validation against the approved database safeguard.

## Stop-time exact session deletion (25 November 2026)

Removed all inactive-session discovery and deletion from Start. Start only performs the existing same-account active checks, server preparation, fresh-row insertion and normal publication/capture flow. No local PlayerPrefs completion marker is used. Previously inactive historical rows are not swept.

The exact Stop order is acquisition stop -> bounded final audio drain -> existing END invocation -> confirmed backend publication stop -> in-flight activation settlement -> exact active-to-inactive PATCH -> fresh exact inactive GET -> exact inactive-filtered DELETE -> fresh exact absence GET -> existing local reset -> clear retained identity and restore Start. Deactivation may still run after a publication failure for safety, but DELETE is withheld until capture and publication teardown are confirmed. A pre-activation cancellation without an owned database row needs no mutation.

Deletion-stage state is retained across bounded attempt failures and component disable/re-enable in the same manager instance. Stop retry skips completed capture/drain/END/publication work. Once DELETE was attempted after verified inactivity, an already absent row is reconciled directly by fresh GET, so it is not mistaken for a failed inactive-status check. If the row remains inactive, retry repeats conditional DELETE; if freshly confirmed active, cleanup returns to exact deactivation and fresh verification. Missing rows with no verified deletion attempt fail closed. Database success is freshly read on each attempt; cached HTTP responses and previous absence results cannot unlock Start.

The current broadcast, mosque and Imam IDs are retained until deletion is freshly confirmed and the remaining local completion gate succeeds. DELETE always uses `id`, `mosque_id`, `imam_id` and `status=inactive`; it cannot target another session through an owner-wide query. No backend, schema, ASR, Quran Locator, Word Cursor, PCM or Prayer State algorithm changes were made. The existing in-memory process-death limitation and simultaneous account Start race remain unchanged.

All 47 offline regression groups and full current Unity C# compilation passed. New/updated coverage asserts publication -> PATCH -> inactive GET -> DELETE -> absence GET ordering, lost DELETE responses, failed/zero-row deletion, loss of absence verification followed by successful Stop retry, identity retention, no deletion on unconfirmed publication or unexplained missing row, reactivation handling, local-reset recovery after deletion and Start having no cleanup requests. The original shutdown, same-account restriction and repeated-cycle checks remain. Tests use mocked transport, not live Supabase or an installed APK. No live deletions, broadcasts, commits or pushes were performed.
