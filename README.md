Uma Elite Bosses 1.0.7 | SPT 5.0.1 | Test build
Use F2 for the standalone spawn chance panel, then click Save. F12 and F8 use the optional ConfigurationManager. F9 in raid cycles voice previews. Back up config.json before upgrading.
Close game and server. Back up your profile and move both old UmaBotAPI folders out of the game. Extract BepInEx and SPT_Runtime to the game root. Requires WTT CommonLib and Umamusume Skin Pack 1.4.3 (separate download). Do not install alongside Uma Bot API.
Open the server Configs page (/configs), select Mods and Uma Elite Bosses. Edit spawnChancePercent (integer 0–100, default 80). Apply to runtime for the next raid and save to disk to persist. Alternatively, edit SPT_Runtime/user/mods/UmaBotAPI/config.json with the server stopped.
One roll per location generation for the entire squad. 0 disables UMA spawns. 100 always passes the roll. Enable bosses and allow free native roles and a valid zone. The selected wave uses 100 internally to avoid rolling twice. Use a single local raid with a shared writable client and server root. Offline tests only.
Watch for a leader and three guards. Patrol begins after all four appear.
The squad tries to regroup beyond 12 m and resumes within 8 m. Combat
takes priority. Two or more survivors can resume after eight seconds
without a target. Terrain and native AI can prevent movement.

Check BepInEx/LogOutput.log for [UmaPatrol] Squad ready, Movement binding,
Regroup, Patrol resumed and Combat. Native AI only indicates a missing
interface. Look for [UmaBotAPI] 1+3 on and REQUEST role in the server log.
To roll back, close SPT and restore both backed-up directories.
APBS compatibility test build
The 1.0.7 server uses HarmonyX to patch the optional BotActivityHelper.GetEnabledBotGroup(string) method in Progressive Bot System. An active reservation yields a null group for the leader and escort roles used by the current UMA wave. Other roles pass through. The reservation resets on the next location generation. The patch does not change APBS files, global health settings or the squad roll. If a separate spawn mod reuses a reserved role it may also be excluded. Use a single local raid at a time.
Look for "APBS detected - enabling UMA role filter" followed by "Uma Elite Bosses 1.0.7 ready". If the expected API is missing at startup the optional filter is skipped.



Correction 1.0.7 • Le serveur assemble correctement le texte du tirage dans RaidPatch.Postfix. Pour tester, règle le taux sur 100 %, active les boss et cherche « 1+3 on » dans la console. Rétablis ensuite ton réglage.
