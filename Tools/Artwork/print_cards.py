"""Print the same 80 mm reference images that the PICO provider receives."""
from pathlib import Path
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Orbit/Resources"
for weight in ("Medium", "SemiBold"):
    pdfmetrics.registerFont(TTFont(weight, str(ART / f"Inter-{weight}.ttf")))

ink = "#17233B"
secondary = "#465777"
accent = "#02665E"


def sheet(destination, spanish):
    destination.parent.mkdir(exist_ok=True, parents=True)
    page = canvas.Canvas(str(destination), pagesize=A4, invariant=True, pageCompression=1)
    page.setAuthor("Albert Torras")
    page.setTitle("Orbit Workspace · " + ("Tarjetas" if spanish else "Tracking cards"))
    page.setCreator("Orbit Workspace")
    def t(en, es):
        return es if spanish else en

    def text(x, y, value, size=10, color=ink, bold=False, right=False):
        page.setFont("SemiBold" if bold else "Medium", size)
        page.setFillColor(HexColor(color))
        draw = page.drawRightString if right else page.drawString
        draw(x * mm, y * mm, value)

    def line(x1, y1, x2, y2, color="#BBC7D6", width=.55):
        page.setStrokeColor(HexColor(color))
        page.setLineWidth(width)
        page.line(x1*mm, y1*mm, x2*mm, y2*mm)

    page.saveState()
    page.translate(21*mm, 278*mm)
    page.rotate(32)
    page.setStrokeColor(HexColor(ink))
    page.setLineWidth(1.7)
    page.circle(0, 0, 9.5)
    page.ellipse(-16, -4.5, 16, 4.5)
    page.restoreState()
    text(29, 276.2, "Orbit Workspace", 13, bold=True)
    text(194, 276.5, t("PICO   /   TRACKING CARDS", "PICO   /   TARJETAS DE SEGUIMIENTO"), 9, accent, True, True)
    line(16, 270, 194, 270)
    text(16, 257, t("Give each panel a place", "Un lugar para cada panel"), 24, bold=True)
    text(16, 248.5, t("Print on A4 at actual size (100%). Each square is 80 × 80 mm.",
         "Imprime en A4 a tamaño real (100 %). Cada cuadrado mide 80 × 80 mm."), 11, secondary)

    def card(code, name, x, y):
        page.drawImage(str(ART / "Tags" / f"Orbit-{code}.png"), x*mm, y*mm, 80*mm, 80*mm)
        for dx in (0, 80):
            for dy in (0, 80):
                sx, sy = (1 if dx else -1), (1 if dy else -1)
                line(x+dx+.7*sx, y+dy, x+dx+3*sx, y+dy, secondary)
                line(x+dx, y+dy+.7*sy, x+dx, y+dy+3*sy, secondary)
        text(x, y-7.5, code + "    /    " + name, 10.5, bold=True)
        text(x+80, y-7.5, "80 mm", 9, secondary, right=True)

    card("A", t("Timer A", "Reloj A"), 16, 155)
    card("O", t("Routine", "Rutina central"), 114, 155)
    card("B", t("Timer B", "Reloj B"), 16, 51)
    text(114, 125, t("How to try them", "Cómo probarlas"), 15, bold=True)
    steps = [
        (t("Cut along the marks.", "Recorta por las marcas."),
         t("Keep the full square intact.", "Conserva el cuadrado completo.")),
        (t("Attach one card to the object.", "Fija una tarjeta al objeto."),
         t("Keep it flat, visible and well lit.", "Déjala plana, visible y bien iluminada.")),
        (t("Open the panel’s pin menu.", "Pulsa la chincheta del panel."),
         t("Select Follow card and allow tracking.", "Elige Seguir tarjeta y permite el acceso.")),
        (t("Show the full card to the headset.", "Muestra la tarjeta a las gafas."),
         t("Move it slowly and watch the panel.", "Muévela despacio y observa el panel."))]
    for i, (title, copy) in enumerate(steps):
        y = 113-i*17
        text(114, y, str(i+1).zfill(2), 9, accent, True)
        text(123, y, title, 9.8, bold=True)
        text(123, y-5.3, copy, 9.4, secondary)
    line(114, 48, 164, 48, ink, 1)
    for x in (114, 164):
        line(x, 46, x, 50, ink, 1)
    text(114, 41, t("Check this line measures 50 mm.", "Comprueba que esta línea mida 50 mm."), 9, secondary)
    line(16, 33, 194, 33)
    text(16, 24.5, t("For compatible headsets. Windows simulates the card without a camera.",
        "Para gafas compatibles. Windows simula la tarjeta sin usar la cámara."), 9.6, secondary)
    text(16, 18, t("The panel follows the printed image. Use Pin here for a fixed position.",
        "El panel sigue la imagen impresa. Para un sitio fijo, usa Fijar aquí."), 9.6, secondary)
    page.showPage()
    page.save()


if __name__ == "__main__":
    sheet(ROOT / "Docs/Orbit-Cards.pdf", False)
    sheet(ROOT / "output/pdf/Orbit-Tarjetas.pdf", True)
    (ROOT / "Docs/Orbit-Tarjetas.pdf").write_bytes((ROOT / "output/pdf/Orbit-Tarjetas.pdf").read_bytes())
