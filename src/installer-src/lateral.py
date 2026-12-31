# gera a lateral do instalador no padrão ZL (python -I lateral.py, precisa do Pillow)
import os, re, importlib.util
AQUI = os.path.dirname(os.path.abspath(__file__))
APP = os.path.dirname(AQUI)
src = open(os.path.join(AQUI, "gerar.py"), encoding="utf-8-sig").read()
g = {"__file__": os.path.join(AQUI, "gerar.py"), "__name__": "padrao"}
FRASES = {"pt": ("Seus textos de sempre,", "a um atalho de distância.", "versão"),
          "en": ("Your everyday texts,", "one shortcut away.", "version"),
          "es": ("Tus textos de siempre,", "a un atajo de distancia.", "versión")}
for lang, (a, b, versao) in FRASES.items():
    exec(compile(src.replace("· versão {versao}\"", "· " + versao + " {versao}\""), "gerar.py", "exec"), g)
    svg = open(os.path.join(APP, "logo.svg"), encoding="utf-8-sig").read()
    g["lateral_bmp"]("ZL Keys", os.path.join(APP, "logo.png"), (a, b), "0.1.3",
                     g["cores_da_logo"](svg), os.path.join(AQUI, f"side_{lang}.bmp"))
