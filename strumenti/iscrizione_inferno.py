# L'iscrizione della porta dell'Inferno (Inferno III, 9) come texture con trasparenza: lettere capitali incise.
#   python strumenti/iscrizione_inferno.py uscita.png [carattere.ttf]        (serve Pillow)
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

uscita = sys.argv[1]; carattere = sys.argv[2] if len(sys.argv) > 2 else "C:/Windows/Fonts/constan.ttf"
W, H, K = 1024, 128, 3
im = Image.new("L", (W * K, H * K), 0); d = ImageDraw.Draw(im)
def riga(testo, y, alto, spazio):
    f = ImageFont.truetype(carattere, alto * K); larg = sum(d.textlength(c, font=f) + spazio * K for c in testo) - spazio * K; x = (W * K - larg) / 2
    for c in testo: d.text((x, y * K), c, font=f, fill=255, anchor="lm"); x += d.textlength(c, font=f) + spazio * K
riga("LASCIATE · OGNE · SPERANZA", 38, 60, 5); riga("VOI · CH’INTRATE", 94, 48, 6)
a = im.filter(ImageFilter.GaussianBlur(1.2)).resize((W, H), Image.LANCZOS)
Image.merge("RGBA", (Image.new("L", (W, H), 255), Image.new("L", (W, H), 255), Image.new("L", (W, H), 255), a)).save(uscita)
