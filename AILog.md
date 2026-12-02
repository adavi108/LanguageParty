# AI Log: Bug Fixes (Language Party)

This log lists the prompts where I asked an AI for help fixing an error or bug.
Prompts are copied as I wrote them. Long pasted code and console logs are replaced with a note in [brackets].

Tools used: ChatGPT (entries 1-8) and Claude (entries 9-12).

---

## 1. Multiplayer Play Mode gave errors (ChatGPT)

**Prompt:**
> I am making a 2D game in Unity using C#, this is the code for the movement on my player 
prefab:
> I also added multiplayer by adding:
> - Netcode for GameObjects
> - Multiplayer Services
> - I have NetworkButtons and a LocalNetworkSetup.
>PlayerMovement.cs (as a file)
NetworkButtons.cs (as a file
LocalNetworkSetup.cs (as a file
Can you show me how to do Unity Multiplayer Play Mode, its the easiest way to test, but 
the issue is that when i downloaded it from the package manager, it gave me like 20 errors 
when it was downloaded, so I removed it

**Used it for:** Fixing the package errors so I could test multiple players inside the editor.
**Result:** It asked for my Unity version and the errors. It did not fix it yet, see entry 2.

---

## 2. The 47 Multiplayer Play Mode errors (ChatGPT)

**Prompt:**
> Unity 6, version 6000.0.37f1.7976.7377
> Library\PackageCache\com.unity.multiplayer.playmode@7f4b34d911b7\Scenarios\Editor\Nodes\Multiplay\AllocateNode.cs(8,22): error CS0234: The type or namespace name 'Multiplay' does not exist in the namespace 'Unity.Services' (are you missing an assembly reference?)
> Its 47 errors similar to this
> more of them (im not copy paste all):
> [more similar error lines about FleetItem and FleetInfo, omitted]

**Used it for:** Finding the cause of the package errors.
**Result:** Worked. The package version was too new for my Unity version. I installed Multiplayer Play Mode 1.2.1 instead and the errors went away.

---

## 3. Second player was frozen and had no buttons (ChatGPT)

**Prompt:**
> The script called: NetworkButtons for multiplayer only works for the one in the editor that has the NetworkButtons, the 2nd player doesn't, its jst a static screen where u can see the player in the middle but u cant even move.

**Used it for:** Getting the second test player to connect to the host.
**Result:** Worked. I showed the Hierarchy/Inspector in Player 2's layout, hosted first and then joined, and added a script that sets the address to 127.0.0.1 and port 7777. Both players could then move.

---

## 4. Button functions did not show up (ChatGPT)

**Prompt:**
> I am working on the UI and right now i have this:
> Canvas:
> GameTitle
> QuitButton -> QuitText
> MainMenuPanel (by itself, no children)
> PlayMenuPanel -> PlayButton -> PlayText
> OptionsPanel -> OptionsButton -> OptionsText
> CreditsPanel -> CreditsButton -> CreditsText
> Idk what to do and all those functions dont appear for my buttons, be specific and tell me step by step

**Used it for:** Making the main menu buttons call my script's functions.
**Result:** Worked. I moved the buttons into the right panels, attached MainMenuManager to an empty GameObject, made sure the functions were public, and dragged that GameObject into each button's On Click.

---

## 5. Join code missing in the lobby and Copy button not clickable (ChatGPT)

**Prompt:**
> MultiplayerManager.cs (as a file)
> "MultiplayerManager not found!
> UnityEngine.Debug:LogWarning (object)
> LobbyManager:UpdateJoinCode () (at Assets/Scripts/Multiplayer/LobbyManager.cs:67)
> LobbyManager:Start () (at Assets/Scripts/Multiplayer/LobbyManager.cs:44)" when hosting and loading onto the Load scene. and the copy code button seems to not work idk why. like u cant even press it

**Used it for:** Fixing the missing manager after the scene change and the Copy button.
**Result:** Worked. I added DontDestroyOnLoad to MultiplayerManager so it survives the scene change. For the Copy button, I fixed it myself by moving it out of CodePanel (it did not work as a child of that panel).

---

## 6. Join code stuck on "Loading code..." and host leaving (ChatGPT)

**Prompt:**
> Okay so when hosting with 2 players, for some reason the non-host players code stays "Loading code..." even tho if you use the copy button from the non host instance it copies the code correctly.
> Also, when the host leaves, the non-host has to click leave, like they stay in the empty lobby and they need to click leave instead of it instantly taking them back to the main menu.
> Everything else in my code does work tho

**Used it for:** Fixing the code text on the non-host and making players return to the menu when the host leaves.
**Result:** Partly worked. The code now refreshes every half second and shows correctly. The host-leaving problem was not fixed yet.

---

## 7. Host leaving, starting alone, and players joining after the start (ChatGPT)

**Prompt:**
> Okay so when the host leaves, the 2nd player stays in the lobby scene, I need him to go back to the main menu without him needing to click on the leave button.
> Also, the host can start a game by himself + one the game starts, players can still join his game (ion want this)

**Used it for:** Three fixes: host leaving, blocking solo starts, blocking late joins.
**Result:** Partly worked. Start Game is now disabled with fewer than 2 players and the session locks when the game starts, so nobody can join late. The host-leaving problem was still not fixed.

---

## 8. Players still stayed in the lobby when the host left (ChatGPT)

**Prompt:**
> Okay! Everything works except when the host leaves. The non-host players stay in the lobby instead of going back to the main menu. I NEED them to go back to the main menu IF the host leaves.
> My current code:
> [MultiplayerManager.cs and LobbyManager.cs pasted, omitted]

**Used it for:** Fixing the host-leaving problem in the lobby.
**Result:** Worked in the lobby. I added a check that watches the connection every frame and returns the player to the menu if the host is lost.

---

## 9. Lobby bug, duplicate colors, in-game colors, loading progress (Claude)

**Prompt:**
> How do I fix the Lobby bug? Once the 2nd player non-host leaves, it also disconnects the host.
> [Whole converstation with ChatGPT pasted, omitted]

**Used it for:** The host being kicked when the only other player leaves the lobby was fixed.
**Result:** Worked. The "not enough players" rule now skips the Lobby scene.

---

## 10. Compiler warning about the RPC (Claude)

**Prompt:**
> Assets\Scripts\UI\LoadingSceneController.cs(125,16): warning CS0618: 'ServerRpcAttribute.RequireOwnership' is obsolete: 'ServerRpc with RequireOwnership is deprecated. Use [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)] or [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)] instead.)]'
> [LoadingSceneController.cs pasted, omitted]

**Used it for:** Removing a Unity warning.
**Result:** Worked. It was only a warning. I replaced the old [ServerRpc] attribute with the new [Rpc] one.

---

## 11. Moving into an answer too early (Claude)

**Prompt:**
> There is a bug where when loading onto the next question for the minigame, if you pre move and move to one of the choices, it doesnt detect the player being there or smtn if u go there super early.

**Used it for:** Fixing answers not counting if a player walked into a zone before the question opened.
**Result:** The game now tracks which zone each player is standing in, and anyone already inside a zone when the question opens counts as answered.

---

## 12. README and AILog.md's (Claude)

**Prompt:**
> Can you make an README.md and a AILog.md for everything that we have covered so far

**Used it for:** The corresponding github and capstone repository.
**Result:** Used in github repository.

---