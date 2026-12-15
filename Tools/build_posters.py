"""Builds the silly cat posters mod"""
import json
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prepare_images import prepare

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_ART = os.path.join(ROOT, "Art", "source")
PREPARED = os.path.join(ROOT, "Art", "prepared")
MOD = os.path.join(ROOT, "Mod")
CLONER = os.path.join(ROOT, "Tools", "BundleCloner", "bin", "Release", "net9.0", "BundleCloner.exe")
BASE_BUNDLE = r"C:\Games\SPT\EscapeFromTarkov_Data\StreamingAssets\Windows\assets\content\items\barter\item_barter_flyers\item_barter_flyers_prestige_01.bundle"
BASE_TEXTURE = "EFT_Poster_seek"
KEY_PREFIX = "assets/content/items/barter/item_barter_flyers/item_barter_flyers_sillycat_"
DEPENDENCIES = ["assets/commonassets/physics/physicsmaterials.bundle", "cubemaps", "shaders"]

# Flea offers land near this many times the handbook value
FLEA_TO_HANDBOOK = 2.55

# Id slug file name short name flea price colour and description
POSTERS = [
    ("6b20bffd582d82513cf90b49", "blackhole", "BlackHole.jpg", "Black Hole Cat", "Black Hole", 8_000_000, "violet",
     "Zazu has achieved his final form..."),
    ("6b20bffedbfbcaac658f17cc", "floppa", "Floppa.png", "Floppa", "Floppa", 4_000_000, "orange",
     "Big Floppa in his finest tuxedo. Distinguished and expensive."),
    ("6b20bfff9fbbd212bad3d260", "floppa_tub", "Floppa Tub.png", "Floppa in a Tub", "Floppa Tub", 3_500_000, "orange",
     "Floppa is in the tub. Floppa does not want a bath. HELP HIM!!11!!"),
    ("6b20c000202a3b695e0cb2cc", "smirking", "Smirking Cat.png", "Smirking Cat", "Smirk", 1_500_000, "blue",
     "This cat knows exactly what you did, and is pleased about it."),
    ("6b20c001cdbb679baa885dd6", "glorp", "glorp.png", "Glorp", "Glorp", 1_200_000, "blue",
     "Glorp. Visitor from beyond the stars. DONT TELL CHRBRG."),
    ("6b20c002099b2a746d90da93", "uni", "Uni.jpg", "Uni", "Uni", 1_000_000, "blue",
     "I am NOT MAXWELL!!!"),
    ("6b20c003350c13bfa777fa14", "zagurt", "zagurt.jpg", "Zagurt", "Zagurt", 900_000, "blue",
     "Strawberry flavoured, fat free, and full of cat."),
    ("6b20c0043e225cae98cf528e", "luna_siren", "Luna Siren.png", "Luna Siren", "Luna Siren", 800_000, "blue",
     "Luna wears the warning light. Something has gone wrong. Probably you."),
    ("6b20c0057ff1beb19dc0d1b0", "grape_head", "Grape Head cat.png", "Grape Head Cat", "Grape Head", 700_000, "blue",
     "Grape eater origins..."),
    ("6b20c006177bbecf9d30798b", "meimei_hashbrown", "MeiMei Hasbrown.png", "Mei Mei Hash Brown", "Hash Brown", 600_000, "blue",
     "Please dont eat me..."),
    ("6b20c00747ea21159f32e427", "torsion", "Torsion.png", "Torsion", "Torsion", 500_000, "blue",
     "OUCHH!!! AHHHHHHH"),
    ("6b20c008d2c3389c5a5d3559", "wawa", "wawa.png", "Wawa", "Wawa", 450_000, "blue",
     "Oh the misery..."),
    ("6b20c0096033bb6097a68fb7", "zazu", "zazu.png", "Zazu", "Zazu", 400_000, "blue",
     "Zazubabyman, tuff as ever"),
    ("6b20c00a5b253fa073fa1d9c", "silly_zazu", "Silly Zazu.png", "Silly Zazu", "Silly Zazu", 350_000, "blue",
     "Zazu, but super silly and cool."),
    ("6b20c00b23d28c2264e07136", "meimei", "Mei Mei.png", "Mei Mei", "Mei Mei", 300_000, "blue",
     "ITS MEIMEI!!!!!!!"),
    # Keep this id so old copies still work
    ("654f572bd764bf6b0c5a87e0", "meimei_snow", "MeiMeiSnow.png", "Snow Leopard Mei Mei", "Snow Mei Mei", 250_000, "blue",
     "Holding her paw out to you, assisting you on your raids. I think..."),
]

# These cats only spawn at the spots below
# Chances are per raid on each map
SPT_DATA = r"C:\Games\SPT\SPT_Runtime\SPT_Data"

# Shelf spots where the poster drops and lies flat
LABS_RED_ROOM = [(-250.68, 4.40, -328.06), (-251.49, 4.40, -327.84), (-251.34, 6.34, -328.40)]  # Red keycard room shelf
CUSTOMS_DORM_314 = [(182.77, 6.67, 182.58), (184.85, 6.67, 182.19), (183.18, 6.67, 183.85)]   # Marked room 314

# Each rule is a map then spots then the chance per raid
# Flyer walls means every normal poster wall on that map
ALL_MAPS = ["bigmap", "factory4_day", "factory4_night", "interchange", "laboratory", "lighthouse",
            "rezervbase", "sandbox", "sandbox_high", "shoreline", "tarkovstreets", "woods"]
SPECIAL_SPAWNS = {
    "blackhole": [
        ("laboratory", LABS_RED_ROOM, 0.10),     # Labs red room at 10 percent
        ("bigmap", CUSTOMS_DORM_314, 0.005),     # Dorm 314 at half a percent
    ],
    "floppa": [("bigmap", CUSTOMS_DORM_314, 0.025)]                      # Dorm 314 at 2 point 5 percent
              + [(m, "flyer_walls", 0.003) for m in ALL_MAPS],         # Any poster wall at 0 point 3 percent
    "floppa_tub": [("bigmap", CUSTOMS_DORM_314, 0.025)]
                  + [(m, "flyer_walls", 0.003) for m in ALL_MAPS],
}


def _mongo_id(seed):
    import hashlib
    return hashlib.md5(seed.encode()).hexdigest()[:24]


_map_cache = {}


def _map_info(map_id):
    """Spot count per raid total weight and poster walls for a map"""
    if map_id in _map_cache:
        return _map_cache[map_id]
    db = os.path.join(SPT_DATA, "database")
    if "_items" not in _map_cache:
        _map_cache["_items"] = json.load(open(os.path.join(db, "templates", "items.json"), encoding="utf-8"))
    items = _map_cache["_items"]
    flyers = {k for k, v in items.items() if v.get("_parent") == "6759673c76e93d8eb20b2080"}
    mult = json.load(open(os.path.join(SPT_DATA, "configs", "location.json"), encoding="utf-8")).get("looseLootMultiplier", {})
    ll = json.load(open(os.path.join(db, "locations", map_id, "looseLoot.json"), encoding="utf-8"))
    pool = [s for s in ll["spawnpoints"] if not s["template"].get("IsAlwaysSpawn") and s.get("probability", 0) < 1]
    W = sum(s["probability"] for s in pool)
    K = ll["spawnpointCount"]["mean"] * mult.get(map_id, 1)
    walls = [(s["template"]["Position"], s["template"]["Rotation"]) for s in ll["spawnpoints"]
             if {i["_tpl"] for i in s["template"]["Items"]} & flyers]
    _map_cache[map_id] = (K, W, walls)
    return _map_cache[map_id]


def _spawnpoint(tpl, spot_id, pos, rot, gravity, weight):
    item_id = _mongo_id(spot_id)
    return {
        "locationId": spot_id,
        "probability": round(weight, 8),
        "template": {
            "Id": spot_id,
            "IsContainer": False,
            "useGravity": gravity,
            "randomRotation": False,
            "Position": pos,
            "Rotation": rot,
            "IsGroupPosition": False,
            "GroupPositions": [],
            "IsAlwaysSpawn": False,
            "Root": item_id,
            "Items": [{"_id": item_id, "_tpl": tpl, "upd": {"StackObjectsCount": 1}}],
        },
        "itemDistribution": [{"composedKey": {"key": item_id}, "relativeProbability": 1}],
    }


def build_special_spawns(slug_to_id):
    """Writes the spawn file for each special cat"""
    out_dir = os.path.join(MOD, "db", "CustomLootspawns", "CustomSpawnpoints")
    os.makedirs(out_dir, exist_ok=True)
    for f in os.listdir(out_dir):
        os.remove(os.path.join(out_dir, f))
    for slug, rules in SPECIAL_SPAWNS.items():
        tpl = slug_to_id[slug]
        per_map = {}
        for map_id, spots, chance in rules:
            K, W, walls = _map_info(map_id)
            if spots == "flyer_walls":
                places = [(p, r, False) for p, r in walls]            # Pinned to the wall like normal posters
            else:
                places = [({"x": x, "y": y, "z": z}, {"x": 90, "y": 0, "z": 0}, True) for x, y, z in spots]  # Dropped flat onto the shelf
            if not places:
                continue
            # Solve for the weight that gives the chance we want
            w = chance * W / K / len(places)
            group = "walls" if spots == "flyer_walls" else "room"
            for n, (pos, rot, grav) in enumerate(places):
                sid = f"sillycat_{slug}_{map_id}_{group}_{n}"
                per_map.setdefault(map_id, []).append(_spawnpoint(tpl, sid, pos, rot, grav, w))
            print(f"   {slug:11} {map_id:15} {group:5} {len(places):2} spots, {chance:.1%} per raid (weight {w:.6f} each)")
        with open(os.path.join(out_dir, f"{slug}.json"), "w", encoding="utf-8") as f:
            json.dump(per_map, f, indent=2)


def item_config(pid, slug, name, short, flea_target, color, desc):
    value = int(round(flea_target / FLEA_TO_HANDBOOK, -3))
    return {
        "itemTplToClone": "675a0288c3102563bd01c9c3",
        "parentId": "6759673c76e93d8eb20b2080",
        "handbookParentId": "5b47574386f77428ca22b2f4",
        "overrideProperties": {
            "BackgroundColor": color,
            "CanRequireOnRagfair": False,
            "CanSellOnRagfair": True,
            "Description": f"item_barter_flyers_sillycat_{slug}",
            "ExaminedByDefault": True,
            "Height": 2,
            "Width": 2,
            "ItemSound": "item_paper",
            "Name": f"item_barter_flyers_sillycat_{slug}",
            "ShortName": f"item_barter_flyers_sillycat_{slug}",
            "Prefab": {"path": f"{KEY_PREFIX}{slug}.bundle", "rcid": ""},
            "RarityPvE": "Rare",
            "StackMaxSize": 1,
            "Weight": 0.1,
        },
        "locales": {"en": {"name": name, "shortName": short, "description": desc}},
        "addtoInventorySlots": [],
        "addtoModSlots": False,
        "modSlot": [],
        "fleaPriceRoubles": value,
        "handbookPriceRoubles": value,
        "addtoBots": False,
        "addtoStaticLootContainers": False,
        "staticLootContainers": [],
        "addtoHallOfFame": False,
        "hallOfFameSlots": [],
        "addtoSpecialSlots": False,
        "addtoHideoutPosterSlots": True,
        "addPosterToMaps": slug not in SPECIAL_SPAWNS,
        "posterSpawnProbability": 1,
        "addtoStatuetteSlots": False,
        "addCaliberToAllCloneLocations": False,
        "addtoStaticAmmo": False,
        "staticAmmoProbability": 0,
        "addtoSecureFilters": False,
        "masteries": False,
        "masterySections": [],
        "addWeaponPreset": False,
        "weaponPresets": [],
        "addtoTraders": False,
        "traders": {},
    }


def main():
    os.makedirs(PREPARED, exist_ok=True)
    items, manifest = {}, []
    ids = [p[0] for p in POSTERS]
    assert len(ids) == len(set(ids)), "duplicate item IDs"

    for pid, slug, src, name, short, flea, color, desc in POSTERS:
        png = os.path.join(PREPARED, f"{slug}.png")
        mode = prepare(os.path.join(SRC_ART, src), png)

        key = f"{KEY_PREFIX}{slug}.bundle"
        out = os.path.join(MOD, "bundles", *key.split("/"))
        os.makedirs(os.path.dirname(out), exist_ok=True)
        res = subprocess.run([CLONER, "clone", BASE_BUNDLE, out, key, png, BASE_TEXTURE], capture_output=True, text=True)
        if res.returncode != 0:
            sys.exit(f"cloner failed for {slug}:\n{res.stdout}\n{res.stderr}")

        items[pid] = item_config(pid, slug, name, short, flea, color, desc)
        manifest.append({"key": key, "dependencyKeys": DEPENDENCIES})
        print(f"{name:28} {mode:22} flea target {flea:>9,}  handbook {items[pid]['handbookPriceRoubles']:>9,}")

    os.makedirs(os.path.join(MOD, "db", "CustomItems"), exist_ok=True)
    with open(os.path.join(MOD, "db", "CustomItems", "silly_cat_posters.json"), "w", encoding="utf-8") as f:
        json.dump(items, f, indent=2, ensure_ascii=False)
    with open(os.path.join(MOD, "bundles.json"), "w", encoding="utf-8") as f:
        json.dump({"manifest": manifest}, f, indent=2)
    print(f"\n{len(items)} posters written to {MOD}\n\nSpecial spawns:")
    build_special_spawns({p[1]: p[0] for p in POSTERS})


if __name__ == "__main__":
    main()
