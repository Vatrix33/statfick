"""The painted rooms as the game keeps them: JPEGs of 1920 x 1350 under the names the game looks for (Tools/Scripts/make-rooms-pack.sh).
   python3 pictures.py <folder for the JPEGs> <picture or folder of pictures> ..."""
import pathlib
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


def main(out, given):
    found = {}
    for path in map(pathlib.Path, given):
        pictures = sorted(path.glob("*.png")) if path.is_dir() else [path]
        if not pictures:
            sys.exit(f"no picture in {path}")
        for picture in pictures:
            name = name_of(picture.stem)
            if name is None:
                sys.exit(f"{picture}: not <room>[-<region>]-<hour>.png")
            found[name] = picture
    total = 0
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
    print(f"{len(found)} pictures, {total / 1e6:.1f} MB")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2:])
