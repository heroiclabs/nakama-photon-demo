# Nakama and Photon Fusion Integration Demo

A multiplayer platformer that shows [Photon Fusion](https://doc.photonengine.com/fusion/v2/fusion-intro) and [Nakama](https://heroiclabs.com/nakama/) working together in one Unity game. Fusion runs the real-time match, and Nakama handles player accounts, friends, online status and leaderboards.

The game is the Platformer from Photon's [Fusion Starter](https://doc.photonengine.com/fusion/v2/game-samples/fusion-starter/overview) sample, in Shared Mode, with Nakama added on top.

- **Play it in your browser:** [Nakama and Photon Fusion demo](https://heroiclabs.com/docs/sample-projects/games/nakama-photon/)
- **Step-by-step guide to the code:** [How to add Nakama to a Photon Fusion game](https://heroiclabs.com/docs/nakama/guides/concepts/photon-integration/)

## Features

- **Authentication:** Players sign in to Nakama when the game starts. Photon Cloud checks each player's Nakama session token through [Custom Authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/custom-authentication) before they can join a match.
- **Friends:** Players add each other by username, see whether a friend is in the menu or in a game, and join a friend's match with one click.
- **Leaderboards:** The winner of each round saves their time to a Nakama leaderboard.

## Requirements

- [Unity](https://unity.com/releases/editor/archive) `6000.4.8f1`
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), to run Nakama locally
- A free [Photon account](https://dashboard.photonengine.com/) with a Fusion 2 app

## Repository structure

| Path | Contents |
| --- | --- |
| `UnityFusionDemo/` | The Unity project, built on the Fusion Starter |
| `nakama-server/` | The Nakama Go module, and a Docker Compose file that runs Nakama and Postgres |

The Nakama code in the Unity project is in `Assets/02_Platformer/Nakama/Scripts/`, with additional changes to the Fusion Starter's `UIGameMenu.cs`, `Player.cs` and `GameManager.cs`.

## Run the server

From the `nakama-server/` folder:

```sh
docker compose up --build
```

The first build takes a few minutes. Nakama is ready when the logs show `Photon auth RPC loaded.` and `Startup done.`

| Endpoint | Address |
| --- | --- |
| Client API | `127.0.0.1:7350` |
| Developer console | <http://127.0.0.1:7351> (username `admin`, password `password`) |

The console shows accounts, friendships and leaderboard records as they're created.

## Run the game

1. In Unity Hub, select **Add** > **Add project from disk**, and select the `UnityFusionDemo` folder. The first import downloads the Nakama Unity SDK and takes a few minutes.
2. Select **Tools** > **Fusion** > **Fusion Hub** > **Welcome** > **Photon App Settings**, and replace **App Id Fusion** with your own Fusion App ID.
3. Open `Assets/02_Platformer/02_Platformer.unity`.
4. Select the `NakamaSingleton` object. The scene points to the demo's server on Heroic Cloud. To use your local server, set **Scheme** to `http`, **Host** to `127.0.0.1`, **Port** to `7350` and **Server Key** to `defaultkey`.
5. Set up custom authentication for your Fusion app, as described in the next section.
6. Select **Play**.

## Set up custom authentication

The game always sends its Nakama session token to Photon, so your Fusion app needs a custom authentication provider. Without one, Photon rejects the connection and the game can't start a match.

1. In the [Photon dashboard](https://dashboard.photonengine.com/), open your Fusion app, go to **Authentication**, and select **Custom Server**.
2. Set the **Authentication URL** to `https://<your-nakama-host>/v2/rpc/photon_auth`.
3. Add two key/value pairs:
   - `http_key`: your Nakama server's [runtime HTTP key](https://heroiclabs.com/docs/nakama/getting-started/configuration/#runtime.http_key)
   - `unwrap`: `true`

Photon Cloud calls this URL from the internet, so it can't reach a Nakama server running on `localhost`. To test with a local server, clear **Reject all clients if not available** in the provider's settings, so players can still connect when Photon can't reach your server.

For details, see [Authenticate players with Nakama](https://heroiclabs.com/docs/nakama/guides/concepts/photon-integration/#authenticate-players-with-nakama).

## Play with two players

You need two players signed in to different Nakama accounts. The simplest setup is the Unity Editor as Player 1 and a standalone build as Player 2.

1. In **Edit** > **Project Settings** > **Player**, enable **Run In Background**, and set **Fullscreen Mode** to **Windowed**.
2. Build the game with **File** > **Build Profiles**.
3. Select **Play** in the Editor, and launch the build.
4. As Player 2, open **Friends** and send a friend request to Player 1's username. Accept it as Player 1.
5. As Player 1, select **Start Game**. In Player 2's friends list, Player 1 shows as **In Game** with a **Join** button.
6. Select **Join** as Player 2. Race to collect 10 coins and reach the flag first.
7. Press **Esc** or **Enter** to open the game menu, and select the leaderboard button to see the winning time.

## Known limitations

Shared Mode has no game server, and the winner's client submits its own time. The server hook filters out impossible times, but a player with a modified client can still submit a fake one. For games where scores matter, see [When to use an authoritative leaderboard](https://heroiclabs.com/docs/nakama/guides/concepts/photon-integration/#when-to-use-an-authoritative-leaderboard).

## License

This project is licensed under the [Apache License 2.0](LICENSE).

## Credits

- Gameplay sample: [Photon Fusion Starter](https://doc.photonengine.com/fusion/v2/game-samples/fusion-starter/overview)
- 3D models, sounds and font: [Kenney Starter Kit 3D Platformer](https://kenney.nl) (MIT)
- Icons: [Kenney Board Game Icons](https://kenney.nl) (CC0)
