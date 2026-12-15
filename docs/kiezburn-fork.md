# The Kiez Burn fork

This fork runs Humans for Kiez Burn e.V. and merges `peterdrier/Humans` main in regularly. A customization belongs
behind a seam, so an upstream edit to the same area merges without a conflict.

## Merging upstream

1. Branch off `kiezburn`, then `git merge --no-ff peterdrier/main` (a merge, never a rebase or a force-push).
2. Resolve conflicts. When one comes from a fork edit to an upstream file, move the edit behind a seam (below)
   instead of resolving it in place.
3. Run `scripts/kiezburn/check-merge.sh`. It builds, runs every test project, and migrates an empty database
   through every migration. Production has run each migration already, so only a fresh database shows a fork
   migration that no longer applies after an upstream one.
4. Open the PR to `kiezburn`.

A fork migration is generated after merging upstream, never before, so it sorts after every upstream migration.

## Where the customizations live

| Customization | Seam |
|---|---|
| Sign-in through pretix | `PretixSignInExtensions.AddPretixSignIn`, chained after upstream's `AddSignInProviders` in `Program.cs`; the login page lists it like any provider |
| No name form on first sign-in | `Users__LegalNameRequired = "false"` in `fly.toml`. The burner name is the first word of the pretix account name (`PretixSignInExtensions.PublicName`): it is public and the account often holds a legal name |
| Discord handles from the portal | `DiscordPrefillJob` and `PortalDiscordHandles` (reads the portal's database; new files), registered and scheduled from `Humans.Users/KiezBurn.cs`; `DiscordPrefill__GuildId` in `fly.toml`, the bot token and the portal connection as secrets. The portal owns that database: renaming `users.email` or `users.discord_id` there breaks the job |
| No email sign-in links with pretix | `SignInLinksOffFilter`, registered by `AddPretixSignIn`; `IsSignInLinkEnabled` leaves the form out of `Login.cshtml` |
| Login goes straight to pretix when it is the only provider | `PretixOnlySignInFilter`, registered by `AddPretixSignIn` |
| Logout also signs out of pretix | `PretixSignOutFilter`, registered by `AddPretixSignIn` |
| Strike from a time on the last event day | A nullable `StrikeStartTime` column on upstream's `settings_events` (a fork migration), carried through `IEventSettingsInfo`, `EventSettingsInfo`, `BurnSettingsInfo` and the event form; Shifts reads it in `Shift.ResolveShiftPeriod` and `FirstStrikeDayOffset`. Not behind a seam, so an upstream edit to the phase code can conflict |
| Settings: section switches, external links, terminology editor | `Humans.Settings/KiezBurn.cs` (services and contributions, discovered like any `ISectionContribution`), `SettingsLinksController`, `SettingsTerminologyController` |
| Each event's map and map sign-in address | Two nullable columns on upstream's `settings_events` (a fork migration), carried through `EventSettingsInfo`, the event form and `Service`; not behind a seam, so an upstream edit to those files can conflict |
| Each event's website and ticket shop, told to the helper | Two more nullable columns on `settings_events` (a fork migration) on the same path as the map's, read by `AgentPromptAssembler`. Not behind a seam |
| The helper leaves out switched-off sections and Nobodies' site | `IAgentPreloadAugmentor` takes the switched-off set; `AgentToolDispatcher` refuses a switched-off section's docs and runs fetched docs through the terminology; the shared FAQ (`SectionHelpContent.Faq`) points to the event website instead of nobodies.team. Not behind a seam, so an upstream edit to those files can conflict |
| Admin workshop import | `EventsImportController` and its view (new files); not behind a seam: `AdminImportAsync` on `IEventManagement`, `EventService` and `CachingEventService`, `BuildAdminImportExample`, `BulkCsvRow.Barrio`, and the dashboard header buttons, so an upstream edit to those files can conflict |
| Burner CV is optional | The rule is removed from `ProfileEditorService` and `Profile/Edit.cshtml`; not behind a seam, so an upstream edit to those files can conflict |
| Section switches | `ISectionSwitches`, `SectionSwitchFilter`, `SectionLinkTagHelper`, and `CronJobs.ExceptSwitchedOff`, which `CronScheduler` asks before starting a due job (not behind a seam); a section that cannot be switched off as a whole (Users) still offers its parts; the home to-dos drop an entry leading into a switched-off part (`ThingsToDoViewComponent`) |
| The Verein members team at `/Teams/members` | `Humans.Teams/KiezBurn.cs` (the slug move), and `GovernanceBodyHandovers.Ids`, which leaves the Asociados team out of upstream's retirement of the governance teams. Not behind a seam. If upstream deletes the governance team rows, move this team first |
| Board editing with Governance switched off | `[StaysOnWhenSectionIsOff]` (accepted on an action by the fork) on `GovernanceController`'s `Board` page action and its Add/End/Position seat actions; not behind a seam, so an upstream edit to that controller can conflict |
| Private details behind an audited reveal | `<private-value>` (`Humans.Base/TagHelpers/PrivateValueTagHelper.cs`, `Humans.Base/Privacy/PrivateRevealToken.cs`) puts a sealed token in the page instead of an email, Board-only contact detail, emergency contact, note or legal name; Show posts it to `POST /Audit/Reveal` (`Humans.Audit/KiezBurn.cs`, `RevealController`), which records `PrivateDataRevealed` in the admin audit log. Only the member sees their own value outright; the Board clicks like everyone else. Not behind a seam: the views that show such values (Users, Consent, Governance, Teams, Auth, Google, Email, Tickets, Stripe, MailerLite, Debug) use the tag in place, so an upstream edit to one of them can conflict |
| No birthday calendar (tick `Users/Birthdays`) | `UsersParts.Birthdays` in `Humans.Users/KiezBurn.cs`, as `[SectionPart]` on `UsersController.Birthdays`; the directory card drops with its link (`hide-with-links`) |
| No health data (tick `Users/Medical`) | `UsersParts.Medical` in `Humans.Users/KiezBurn.cs`, as `[SectionPart]` on the medical actions and `MedicalConditionsService` (the reveal card's `hide-with-section`); the `users.purge-medical-conditions` data migration there clears what was collected, auditing each clear |
| No Google Workspace (tick Google and Monitor) | `[SwitchedOffWith]` on the Google actions other sections host, `hide-with-section` on their Google markup, `SwitchedOffViewComponents` for Google's view components ([section activation](features/global/section-activation.md#per-event-switches)) |
| Words (camps → Kieze, events → workshops) | `Branding:Terminology` with `Terminology/kiezburn.json`; views wrap hard-coded admin text in `Html.Terms` |
| The helper's name for the organisation and event | The terminology's `Nobodies Collective` and `Elsewhere` word rules, applied to the helper's prompt text in English; the event is the active event's name. What the helper fetches is content, not words: `Guide__Owner`/`Guide__Repository`/`Guide__Branch` (section docs, default `nobodies-collective/Humans`) and `CommunityFaq__Owner`/`CommunityFaq__Repository`/`CommunityFaq__Branch` (default `nobodies-collective/knowledge-base`, Elsewhere's Discord FAQ) stay Nobodies' until `fly.toml` points them at Kiez Burn's own |
| Look | `Branding:Palette` with `css/palettes/kiezburn.css`; section CSS reads `--h-*` tokens |
| Our own copy of a stock page (the Tour) | `Branding:Views` with `Views/Branding/kiezburn/<Controller>/<View>.cshtml`, found before the section's view (`DeploymentViews`); the stock file is never edited |
| What the helper and `/Guide` read | `Guide__*` and `CommunityFaq__*` in `fly.toml` point at `KiezburnOrg/Humans@kiezburn` (`docs/guide`, section docs, `docs/community-kb`) |
| Fly.io image | the `fly` target in the `Dockerfile` and `fly-entrypoint.sh` |

Terminology words are refused on save if they hold `<` or `>`, so a view that passes a localized string to
`Html.Raw` stays safe without a fork edit.

## Worth sending upstream

Each of these is generic, and once upstream it stops being a fork edit: pretix as a sign-in provider and the
sign-in-link switch, optional legal names (`Users:LegalNameRequired`), the Discord prefill (all but `PortalDiscordHandles`, its source), section switches (with `[SwitchedOffWith]` and `hide-with-section`), terminology and palettes, and the `IStringLocalizer` exemption in
`LocalizedFormatAnalyzer`.
