"""Rebuild the synthetic invoice fixtures with reportlab==4.4.9."""
from pathlib import Path

from reportlab.lib.colors import HexColor
from reportlab.pdfgen.canvas import Canvas

ROOT = Path(__file__).parent


def invoice(name: str, amount_x: int) -> None:
    canvas = Canvas(str(ROOT / name), pagesize=(480, 350), invariant=1)
    canvas.setTitle("Invoice 014 / synthetic example")
    canvas.setAuthor("DocRefract")
    ink, muted, accent = "#10263D", "#49637C", "#00675F"

    def text(x, y, label, size=11, bold=False, color=ink):
        canvas.setFillColor(HexColor(color))
        canvas.setFont("Helvetica-Bold" if bold else "Helvetica", size)
        canvas.drawString(x, y, label)

    canvas.setFillColor(HexColor(accent))
    canvas.rect(36, 305, 12, 12, stroke=0, fill=1)
    text(56, 306, "Fieldwork Studio", 14, True)
    text(372, 307, "INVOICE   014", 10, True, muted)
    canvas.setStrokeColor(HexColor("#CBD9E1"))
    canvas.line(36, 282, 444, 282)
    text(36, 254, "DESCRIPTION", 9, True, muted)
    text(382, 254, "QUANTITY", 9, True, muted)
    text(36, 226, "Annual workspace subscription", 13)
    text(390, 226, "1 year", 12)
    canvas.setFillColor(HexColor("#E5F5F2"))
    canvas.roundRect(36, 94, 408, 96, 8, stroke=0, fill=1)
    text(72, 157, "TOTAL DUE", 10, True, accent)
    text(amount_x, 117, "USD 1,200.00", 24, True)
    text(36, 51, "Due within 30 days", 11)
    text(36, 30, "Synthetic document for regression testing", 9, False, muted)
    canvas.showPage()
    canvas.save()


if __name__ == "__main__":
    invoice("before.pdf", 72)
    invoice("after.pdf", 144)
