"""The painted rooms as the game keeps them: JPEGs of 1920 x 1350 under the names the game looks for (Tools/Scripts/make-rooms-pack.sh).
   python3 pictures.py [--moves] <folder for the JPEGs> <picture or folder of pictures> ...
--moves: with what moves in each (GM6-115), where moves.py has written it beside the picture: <picture>-moves.png and .json."""
import pathlib
import shutil
import sys

from PIL import Image

SIZE = (1920, 1350)
HOURS = ("day", "dusk", "night")
FAMILY = "oak"  # what make-room.sh leaves out of a name


def name_of(stem):
    """The game's name for make-room.sh's <room>[-<region>]-<hour>, or None."""
    parts = stem.split("-")
    if len(parts) == 2:
        parts.insert(1, FAMILY)
    if len(parts) != 3 or parts[2] not in HOURS or not all(part.isalnum() and part.islower() for part in parts):
        return None
    return "-".join(parts)


def main(out, given, moves=False):
    found = {}
    for path in map(pathlib.Path, given):
        pictures = sorted(p for p in path.glob("*.png") if not p.stem.endswith("-moves")) if path.is_dir() else [path]
        if not pictures:
            sys.exit(f"no picture in {path}")
        for picture in pictures:
            name = name_of(picture.stem)
            if name is None:
                sys.exit(f"{picture}: not <room>[-<region>]-<hour>.png")
            found[name] = picture
    total, moving = 0, 0
    for name, path in sorted(found.items()):
        with Image.open(path) as picture:
            if picture.width < SIZE[0] or picture.width * SIZE[1] != picture.height * SIZE[0]:
                sys.exit(f"{path}: {picture.width} x {picture.height}, not {SIZE[0]} x {SIZE[1]} or larger in that shape")
            small = picture.convert("RGB")
            if small.size != SIZE:
                small = small.resize(SIZE, Image.LANCZOS)
        target = pathlib.Path(out) / f"{name}.jpg"
        small.save(target, "JPEG", quality=90, subsampling=0, optimize=True)
        total += target.stat().st_size
        cels = [path.with_name(f"{path.stem}-moves{ending}") for ending in (".png", ".json")]
        if moves and all(cel.exists() for cel in cels):
            for cel in cels:
                shutil.copyfile(cel, pathlib.Path(out) / f"{name}-moves{cel.suffix}")
            total, moving = total + cels[0].stat().st_size, moving + 1
    print(f"{len(found)} pictures, {total / 1e6:.1f} MB" + (f", in {moving} of them something moves" if moves else ""))


if __name__ == "__main__":
    words = [word for word in sys.argv[1:] if word != "--moves"]
    if len(words) < 2:
        sys.exit(__doc__)
    main(words[0], words[1:], moves=len(words) < len(sys.argv) - 1)
