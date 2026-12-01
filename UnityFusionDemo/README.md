# Nakama + Photon Fusion demo

Use Photon Fusion for real-time gameplay and Nakama for the backend: player accounts, friends, online status, and leaderboards. This project shows how the two fit together in a small multiplayer platformer. 

The game is built on Photon's [Fusion Starter](https://doc.photonengine.com/fusion/current/game-samples/fusion-starter) platformer (Shared mode) with the Nakama integration added on top.

## Features demonstrated

- **Device authentication**: Each player who joins gets a Nakama account automatically.
- **Friends**: Send, accept, and remove friend requests. The list updates in real-time using Nakama notifications.
- **Presence and join-a-friend**: Nakama status shows whether each friend is in the menu or in a game. If they're in a game, **Join** takes you straight to their Photon session.
- **Leaderboard**: The winner of each round submits their finishing time and gets placed on a leaderboard.

## How Photon and Nakama fit together

Photon and Nakama solve different problems. Photon Fusion syncs what happens inside a match, such as player movement, coins, and who reached the flag first, at tick rate. Nakama stores who the player is and who they know, and persists that data between matches.

Photon and Nakama don't communicate with each other directly. Your game client calls each service separately. This table shows how different steps in the demo are handled:

| Moment | Photon Fusion | Nakama |
|---|---|---|
| Game launches | Not connected yet | Authenticates the device and opens a socket |
| Player starts or joins a game | Starts a `NetworkRunner` session | Sets status to `In Game:<session name>` |
| Friend views the friends list | Not involved | Reads status and shows **Join** |
| Friend selects **Join** | Joins the session named in the status | Not involved |
| Player wins | Decides the winner on the state authority | Winning client writes its time to the leaderboard |
| Player leaves | Shuts down the runner | Sets status to `In Menu` |

## Prerequisites

- [Unity 6](https://unity.com/releases/editor/archive) version `6000.4.8f1`
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- A free [Photon account](https://dashboard.photonengine.com/) with a Fusion app

## Run the server

The `Server` folder contains a Go plugin for Nakama and a Docker Compose file that runs it.

```sh
cd Server
docker compose up --build
```

The server is ready when the logs show `Friends module loaded.` and `Leaderboard module loaded.`.

- **Client API**: `127.0.0.1:7350`
- **Developer console**: http://127.0.0.1:7351 (username `admin`, password `password`)

The console is useful for checking that things work. It shows new accounts, friendships, and leaderboard records as they're created.

## Run the game

1. In Unity Hub, select **Add** > **Add project from disk**, and choose the root of this repository. The first import downloads the Nakama Unity SDK and takes a few minutes.
2. Select **Tools** > **Fusion** > **Fusion Hub**, and enter your own Fusion App ID.
3. Open `Assets/02_Platformer/02_Platformer.unity`.
4. Select **Window** > **Multiplayer** > **Multiplayer Play Mode**, and assign tag `1` to the main editor player.
5. Select **Play**. The nickname field fills in with your Nakama username once you're signed in.

Each player needs a Multiplayer Play Mode tag because the tag becomes part of the device ID. Without one, sign-in fails. Different tags give each player in the editor its own Nakama account.

## Try it with two players

1. In **Multiplayer Play Mode**, activate **Player 2** and assign it tag `2`.
2. Select **Play**.
3. In Player 1's friends list, enter Player 2's username and send a friend request. Accept it as Player 2.
4. As Player 1, start a game. Player 2 sees that Player 1 is in a game, with a **Join** button.
5. Select **Join** as Player 2 to enter the same Photon session.
6. Collect 10 coins and reach the flag. Open the leaderboard to see the winning time.

## Where to look in the code

| File | What it shows |
|---|---|
| `Assets/02_Platformer/Nakama/Scripts/NakamaSingleton.cs` | Nakama client setup, device authentication, and socket connection |
| `Assets/02_Platformer/Nakama/Scripts/FriendsList.cs` | Friends list, notifications, and following friends' presence |
| `Assets/02_Platformer/Nakama/Scripts/FriendEntry.cs` | Reading a friend's status and joining their Photon session |
| `Assets/Common/Scripts/UIGameMenu.cs` | Starting the Photon session and updating Nakama status |
| `Assets/02_Platformer/Scripts/GameManager.cs` | Deciding the winner in Fusion and submitting the time to Nakama |
| `Assets/02_Platformer/Nakama/Scripts/LeaderboardPanel.cs` | Listing leaderboard records |
| `Server/main.go` | Plugin entry point and the friend-removed notification hook |
| `Server/leaderboard.go` | Leaderboard creation and the score validation hook |

## Learn more

- [Nakama documentation](https://heroiclabs.com/docs/nakama/)
- [Nakama leaderboards](https://heroiclabs.com/docs/nakama/concepts/leaderboards/)
- [Photon Fusion documentation](https://doc.photonengine.com/fusion/current/)

## Credits

- Gameplay sample: [Photon Fusion Starter](https://doc.photonengine.com/fusion/current/game-samples/fusion-starter)
- 3D models, sounds, and font: [Kenney Starter Kit 3D Platformer](https://kenney.nl) (MIT)
- Icons: [Kenney Board Game Icons](https://kenney.nl) (CC0)
