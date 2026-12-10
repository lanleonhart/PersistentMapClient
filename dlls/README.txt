Put these reference DLLs in this folder before building. They are not part of this
source release: they belong to the game, to Unity or to other mods, and you already
have them if you have BATTLETECH and the GN Wars mod pack.

From BATTLETECH\BattleTech_Data\Managed:
  Assembly-CSharp.dll
  0Harmony.dll                        (Harmony 1.2, shipped with the game)
  UnityEngine.dll
  UnityEngine.CoreModule.dll
  UnityEngine.TextRenderingModule.dll
  UnityEngine.UI.dll
  Unity.TextMeshPro.dll

From the GN Wars mod pack (BATTLETECH\Mods):
  ColourfulFlashPoints.dll            (Mods\ColourfulFlashpoints)
  CustomShops.dll                     (Mods\CustomShops)

Only PersistentMapClient.dll and PersistentMapAPI.dll from the build output go into
Mods\PersistentMapClient. The build may copy these reference DLLs next to them; leave
those out.
