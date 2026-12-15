# Co-op setup: linking DEEPFALL to Unity Cloud

Join codes go through Unity's Multiplayer Services (sessions and relay). Those need the game linked to a project in your Unity account. It is free at our scale, takes about five minutes, and is done once.

Until it is done, *Host a session* explains that the game isn't linked. The *Testing* option on the co-op board still works, hosting on this PC or network without a code.

## Steps

1. Open the project in Unity 6.7 (`F:\Unity\PROJECT-DEEPFALL\Game`).
2. **Edit > Project Settings > Services.** Sign in with your Unity account if asked.
3. Choose your organisation, then **Create project ID** (or link an existing project). Call it DEEPFALL.
4. Open the [Unity Cloud dashboard](https://cloud.unity.com), choose the DEEPFALL project, and go to **Multiplayer**. If it asks you to turn on **Relay** or **Lobby**, turn them on. Both are free within Unity's limits, which a handful of testers won't come near.
5. Back in Unity, save the project. Ask Claude to make a new Windows build.

Linking writes the project's ID into `Game/ProjectSettings/ProjectSettings.asset` (`cloudProjectId`). It is an identifier, not a secret, so it is fine in the public repository.

## Testing co-op

- **Two copies on one PC:** run `DEEPFALL.exe` twice. In one, host a session; in the other, type the code. Each copy signs in as its own anonymous player.
- **Without a code:** on the co-op board, tick *Testing*, choose *Host on this PC or network* in one copy, and *Join* with a blank address in the other. For another PC on your network, type the host's local IP address. The host may need to allow DEEPFALL through Windows Firewall (port 7777).
- **In the editor:** Multiplayer Play Mode (**Window > Multiplayer > Multiplayer Play Mode**) runs up to four players at once.
- **Over the internet:** send a friend the build; you host, they join with your code. This is the real test of the relay.

Players don't need Unity accounts: the game signs them in anonymously.
