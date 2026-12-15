# Silly cat posters (SPT 4.1, needs WTT-ServerCommonLib)

Adds 16 cat posters. Each one:
- can be hung on the hideout poster walls
- sells on the flea for 250k–8M ₽ (Black Hole Cat is the top, the Floppas are next)

Most posters spawn in raids like the vanilla flyers. Three have their own spawns instead, set in `SPECIAL_SPAWNS` in `Tools/build_posters.py`:
- **Black Hole Cat:**
  - Labs red keycard room shelf: about 10% per raid.
  - Customs Dorm 314: about 0.5% per raid.
  - Nowhere else.
- **Floppa** and **Floppa in a Tub**, each:
  - Customs Dorm 314: about 2.5% per raid.
  - Any vanilla poster wall spot, on any map: about 0.3% per raid.

These chances are worked out from SPT's loose-loot data for each map (spots drawn per raid and the map's total weight). Mods that change how much loot spawns will move them.

Snow Leopard Mei Mei keeps its ID from the first release (`654f572bd764bf6b0c5a87e0`), so existing copies keep working.

## Layout
- `Mod/` is the finished mod folder. A copy of it is deployed to `SPT_Runtime/user/mods/SillyCatPosters`.
- `Art/source/` holds the original pictures. `Art/prepared/` holds the generated 3:4 poster images.
- `Tools/build_posters.py` holds the poster table: IDs, names, prices and descriptions. It builds everything in `Mod/` except the DLL.
- `Tools/prepare_images.py` makes each picture 3:4:
  - Pictures that are already close are cropped.
  - Others are fitted whole, padded with a blurred copy of themselves or with their plain border colour.
- `Tools/BundleCloner/` clones the vanilla `prestige_01` flyer with a new texture.
- `Server/` is the C# source for `SillyCatPosters.dll` (net10.0).

## Add a poster or change a price
1. Put the picture in `Art/source/`.
2. Add or edit a row in `POSTERS` in `Tools/build_posters.py`. A new row needs a new 24-hex ID; never reuse or change an existing one.
3. Run the build and copy the result:
```powershell
cd C:\Games\SPT\ModSource\SillyCatPosters
python -I Tools\build_posters.py
Copy-Item -Recurse -Force Mod\* C:\Games\SPT\SPT_Runtime\user\mods\SillyCatPosters
```
Prices in the table are the target flea prices. On this setup, flea offers land at about 2.55× the handbook value, so the script sets the handbook value to target ÷ 2.55.
