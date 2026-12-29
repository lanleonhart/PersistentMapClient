# GN Wars war client: source code

This is the source code of the GN Wars war client, the mod in the pack's PersistentMapClient folder. It builds the two files in that folder:

- PersistentMapClient.dll: the client mod (GNWarsClient\PersistentMapClient)
- PersistentMapAPI.dll: the data classes it shares with the war server (GNWarsAPI\PersistentMapAPI)

It is based on Morphyum's PersistentMap and is licensed under the GNU General Public License, version 3. See LICENSE and NOTICE.

## Building

You need:

- Visual Studio 2019 or later, or the Build Tools, with the .NET Framework 4.7.2 targeting pack.
- NuGet package restore (on by default in Visual Studio; on the command line see step 2).
- A BATTLETECH install and the GN Wars mod pack, for the reference DLLs below.

Steps:

1. Copy the reference DLLs into the `dlls` folder (see dlls\README.txt). They are not included: they belong to the game, to Unity or to other mods.
2. Open GNWarsClient\PersistentMapClient.sln, or run:

   ```
   msbuild GNWarsClient\PersistentMapClient.sln -restore -p:RestorePackagesConfig=true -p:Configuration=Release
   ```

   Use a short folder path (for example C:\src\gnwars-client): NuGet's restore can fail on long paths.

3. The output is in GNWarsClient\PersistentMapClient\bin\Release: PersistentMapClient.dll and PersistentMapAPI.dll. Copy both into Mods\PersistentMapClient in your BATTLETECH folder.

Keep the folder layout as it is: the project files find each other and the `dlls` folder by relative paths.

## Settings

The client reads the war server's address from its settings (ServerURL, in Mods\PersistentMapClient\settings.json). The default is the GN Wars server, https://gnwars.net/.

## In-game language

The client uses BATTLETECH's language setting for its own notifications, mission reports and shop tabs. Select Russian in the game to see the translation. Other languages keep the existing text. News, custom report titles, registration notes and other messages supplied by the server stay in the language they arrive in.

After a Release build, run `./tests/Test-WarText.ps1` in PowerShell from the repository root to check receipt formatting and language switching without starting the game or contacting the server.
