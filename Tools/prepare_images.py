"""Turns any picture into a tall poster image"""
from PIL import Image, ImageFilter, ImageEnhance, ImageOps, ImageStat

W, H = 768, 1024
TARGET = W / H
MAX_CROP_LOSS = 0.15      # Crop only if it cuts away less than this
PLAIN_BORDER_STDDEV = 12  # Border spread below this counts as one plain colour


def _cover(img, w, h):
    return ImageOps.fit(img, (w, h), Image.LANCZOS, centering=(0.5, 0.5))


def _load(path):
    img = ImageOps.exif_transpose(Image.open(path))
    if img.mode in ("RGBA", "LA") or "transparency" in img.info:
        img = img.convert("RGBA")
        white = Image.new("RGBA", img.size, (255, 255, 255, 255))
        white.alpha_composite(img)
        img = white
    return img.convert("RGB")


def _plain_border(img):
    """Returns the border colour if the edge is one plain colour"""
    w, h = img.size
    t = max(2, min(w, h) // 50)
    strips = [img.crop((0, 0, w, t)), img.crop((0, h - t, w, h)),
              img.crop((0, 0, t, h)), img.crop((w - t, 0, w, h))]
    pixels = [px for s in strips for px in s.getdata()]
    border = Image.new("RGB", (len(pixels), 1))
    border.putdata(pixels)
    stat = ImageStat.Stat(border)
    if max(stat.stddev) <= PLAIN_BORDER_STDDEV:
        return tuple(int(round(c)) for c in stat.mean)
    return None


def prepare(src_path, dst_path):
    img = _load(src_path)
    ratio = img.width / img.height
    loss = 1 - min(ratio, TARGET) / max(ratio, TARGET)

    if loss <= MAX_CROP_LOSS:
        out = _cover(img, W, H)
        mode = f"crop ({loss:.0%} cut)"
    else:
        colour = _plain_border(img)
        if colour:
            out = Image.new("RGB", (W, H), colour)
            mode = f"fit + plain fill {colour}"
        else:
            out = _cover(img, W, H).filter(ImageFilter.GaussianBlur(28))
            out = ImageEnhance.Brightness(out).enhance(0.55)
            mode = "fit + blurred fill"
        fit = ImageOps.contain(img, (W, H), Image.LANCZOS)
        out.paste(fit, ((W - fit.width) // 2, (H - fit.height) // 2))

    out.save(dst_path)
    return mode
