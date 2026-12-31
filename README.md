# Multiplayer Snake

A real-time multiplayer take on Snake. Eat orbs to grow the longest snake in the arena, and get other players to crash into you.

<p align="center">
  <a href="Snake-Gameplay.mp4"><img src="Snake-Gameplay.gif" alt="A long pink snake eating orbs while two other snakes crash into it and burst"></a>
  <br>
  <a href="Snake-Gameplay.mp4">Watch with music and sound</a>
</p>

## Playing

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Everything else, including MonoGame, is downloaded by the first build.

1. Start the server:
   ```
   cd Server
   dotnet run
   ```
2. In another terminal, start the game. Do this again for each extra player:
   ```
   cd Client
   dotnet run
   ```

The game looks for the server on the same computer, at port 3000.

| | |
|---|---|
| Steer | Arrow keys, or the mouse if you choose it when you start |
| Play again after dying | Enter |
| Back to the menu | Esc |

The keys can be changed under Controls in the main menu. Crashing into a wall or another snake turns you into orbs for everyone else.

## How it works

- **Shared** has the components, messages and movement code that both sides use, following the Entity-Component-System (ECS) pattern.
- **Server** decides everything that matters: where snakes are, who ate what and who died. It handles each client on its own thread and sends updates every 50 ms.
- **Client** is built with MonoGame. It moves your own snake right away and corrects it when the server disagrees, and smooths the movement of everyone else between updates. The snakes, orbs and arena are all drawn in code.

Run the tests from the main folder with `dotnet test`.

## Credits

Developed by Tyler Johnston, Liam McDonald and Chase Cheney.

- Music: "Skies Onward" by Alec and Adam Weesner, from the [Retro RPG Music Pack](https://owl-theory-music.itch.io/retro-rpg-music-pack)
- Sound effects: [Leohpaz](https://leohpaz.itch.io/)
- Font: [Jersey 10](https://fonts.google.com/specimen/Jersey+10), under the [SIL Open Font License](Client/Content/Fonts/jersey10/OFL.txt)
