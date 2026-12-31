"""Check the printed Orbit targets against the textures in the Unity project."""
from math import hypot
from pathlib import Path

from PIL import Image
from pypdf import PdfReader

ROOT = Path(__file__).resolve().parents[2]
TAGS = ROOT / "Assets/Orbit/Resources/Tags"
MM = 25.4 / 72
CODES = "AOB"


def require(condition, detail):
    if not condition:
        raise ValueError(detail)


def texture(code):
    with Image.open(TAGS / f"Orbit-{code}.png") as image:
        require(image.size == (600, 600), f"{code} must have 600 pixels per side")
        return image.convert("RGB").tobytes()


def transform(parent, child):
    # PDF drawing commands concatenate affine transforms and save them with q/Q.
    a, b, c, d, x, y = parent
    e, f, g, h, u, v = map(float, child)
    return (a*e + c*f, b*e + d*f, a*g + c*h, b*g + d*h, a*u + c*v + x, b*u + d*v + y)


def check_sheet(path, references):
    pdf = PdfReader(str(path))
    require(len(pdf.pages) == 1, f"{path.name} must fit on one page")
    page = pdf.pages[0]
    width, height = float(page.mediabox.width) * MM, float(page.mediabox.height) * MM
    require(abs(width - 210) < .01 and abs(height - 297) < .01, "Expected portrait A4")
    objects = page["/Resources"]["/XObject"].get_object()
    stack = [(1, 0, 0, 1, 0, 0)]
    found = []
    for args, operation in page.get_contents().operations:
        if operation == b"q":
            stack.append(stack[-1])
        elif operation == b"Q":
            stack.pop()
        elif operation == b"cm":
            stack[-1] = transform(stack[-1], args)
        elif operation == b"Do":
            image = objects[args[0]].get_object()
            if image["/Subtype"] != "/Image":
                continue
            require((image["/Width"], image["/Height"]) == (600, 600), "Unexpected image dimensions")
            pixels = image.get_data()
            matches = [code for code, source in references.items() if source == pixels]
            require(len(matches) == 1, f"{path.name} contains a missing or ambiguous target")
            code = matches[0]
            a, b, c, d, x, y = (n * MM for n in stack[-1])
            require(abs(a - 80) < .01 and abs(d - 80) < .01 and hypot(b, c) < .01,
                    f"Target {code} must be upright and exactly 80 mm square")
            require(0 <= x <= width - a and 0 <= y <= height - d, f"Target {code} is clipped")
            for previous, left, bottom in found:
                require(abs(left - x) >= 79.99 or abs(bottom - y) >= 79.99,
                        f"Targets {previous} and {code} overlap")
            found.append((code, x, y))
    require("".join(item[0] for item in found) == CODES, f"Expected one target each in {CODES} order")
    print(f"PASS {path.name} matches the three Unity textures at 80 mm")


if __name__ == "__main__":
    references = {code: texture(code) for code in CODES}
    for filename in ("Orbit-Cards.pdf", "Orbit-Tarjetas.pdf"):
        check_sheet(ROOT / "Docs" / filename, references)
