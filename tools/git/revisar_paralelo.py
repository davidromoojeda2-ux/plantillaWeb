"""Revisa si varias sesiones o agentes pueden trabajar a la vez sin pisarse.

Mira la carpeta principal, los worktrees y las ramas. Si web/ y mobile/ son repositorios aparte, también los revisa:
- la carpeta principal está en main y sin cambios;
- qué archivos cambian dos ramas a la vez y si ya chocan;
- números repetidos en specs/ y el siguiente libre (o, con OpenSpec, los cambios abiertos por rama);
- carpetas sueltas en .claude/worktrees que no son worktrees.

Uso (desde cualquier worktree; solo lee, no cambia nada):
    python tools/git/revisar_paralelo.py

Código de salida: 0 sin problemas, 1 si hay algo que corregir.
"""

from __future__ import annotations

import os
import re
import shutil
import subprocess
import sys
from dataclasses import dataclass, field
from itertools import combinations
from pathlib import Path

MAXIMO_TRABAJOS = 2
REPOSITORIOS = {"base": ".", "web": "web", "app": "mobile"}
# Se unen solos o se regeneran: dos ramas pueden cambiarlos a la vez.
COMPARTIDOS = {"CHANGELOG.md", "docs/indice-spec.md"}
RE_SPEC = re.compile(r"^(\d{3,})-.+")
GIT = shutil.which("git") or "git"


@dataclass
class Trabajo:
    nombre: str
    commit: str
    atras: int
    sin_guardar: set[str] = field(default_factory=set)
    archivos: set[str] = field(default_factory=set)


def git(carpeta: Path, *args: str, codigos: tuple[int, ...] = (0,)) -> str:
    r = subprocess.run(
        [GIT, "-C", str(carpeta), "-c", "core.quotepath=false", *args],
        capture_output=True, text=True, encoding="utf-8", errors="replace",
    )
    if r.returncode not in codigos:
        raise RuntimeError(f"git {' '.join(args)}: {r.stderr.strip()}")
    return r.stdout


def es_ancestro(repo: Path, a: str, b: str) -> bool:
    return git(repo, "rev-list", "--count", f"{b}..{a}").strip() == "0"


def sin_guardar(carpeta: Path) -> set[str]:
    salida = git(carpeta, "status", "--porcelain", "-z", "--no-renames", "-uall")
    return {linea[3:] for linea in salida.split("\0") if linea}


def worktrees(repo: Path) -> list[tuple[Path, str, str]]:
    """(carpeta, commit, rama); la rama va vacía si no hay ninguna activa."""
    lista = []
    for bloque in git(repo, "worktree", "list", "--porcelain").strip().split("\n\n"):
        datos = dict(linea.partition(" ")[::2] for linea in bloque.splitlines())
        rama = datos.get("branch", "").removeprefix("refs/heads/")
        lista.append((Path(datos["worktree"]), datos.get("HEAD", ""), rama))
    return lista


def trabajos(repo: Path) -> list[Trabajo]:
    """Worktrees y ramas locales con cambios que todavía no están en main."""
    candidatos: dict[str, tuple[str, set[str]]] = {}
    for carpeta, commit, rama in worktrees(repo)[1:]:
        if carpeta.is_dir():
            candidatos[rama or f"{carpeta.name} (sin rama)"] = (commit, sin_guardar(carpeta))
    for linea in git(repo, "for-each-ref", "refs/heads", "--format=%(refname:short) %(objectname)").splitlines():
        rama, commit = linea.split()
        if rama != "main":
            candidatos.setdefault(rama, (commit, set()))

    lista = []
    for nombre, (commit, pendientes) in candidatos.items():
        if es_ancestro(repo, commit, "main") and not pendientes:
            continue
        cambiados = set(git(repo, "diff", "--name-only", "-z", f"main...{commit}").split("\0")) - {""}
        atras = int(git(repo, "rev-list", "--count", f"{commit}..main"))
        lista.append(Trabajo(nombre, commit, atras, pendientes, cambiados | pendientes))
    # Una rama ya contenida en otra no cuenta como trabajo aparte.
    return [
        t for t in lista
        if t.sin_guardar or not any(
            o is not t and o.commit != t.commit and es_ancestro(repo, t.commit, o.commit) for o in lista
        )
    ]


def chocan(repo: Path, a: str, b: str) -> list[str]:
    salida = git(repo, "merge-tree", "--write-tree", "--name-only", "--no-messages", a, b, codigos=(0, 1))
    return [linea for linea in salida.splitlines()[1:] if linea]


def revisar_repo(etiqueta: str, repo: Path) -> tuple[list[str], list[str], int]:
    problemas, avisos = [], []
    rama = git(repo, "branch", "--show-current").strip()
    if rama != "main":
        problemas.append(f"La carpeta principal está en '{rama or 'ninguna rama'}', no en main.")
    if pendientes := sin_guardar(repo):
        problemas.append(f"La carpeta principal tiene {len(pendientes)} archivo(s) sin guardar: {', '.join(sorted(pendientes)[:5])}")
    if git(repo, "for-each-ref", "refs/remotes/origin/main").strip():
        if atras := int(git(repo, "rev-list", "--count", "main..origin/main")):
            problemas.append(f"main está {atras} commit(s) atrás de GitHub.")

    abiertos = trabajos(repo)
    print(f"\n{etiqueta.upper()}")
    if not abiertos:
        print("  Sin trabajo abierto.")
    for t in abiertos:
        print(f"  {t.nombre}: {len(t.archivos)} archivo(s), {len(t.sin_guardar)} sin guardar, {t.atras} commit(s) atrás de main")
        if choque := chocan(repo, "main", t.commit):
            problemas.append(f"{t.nombre} choca con main en: {', '.join(choque)}")
    for a, b in combinations(abiertos, 2):
        choque = chocan(repo, a.commit, b.commit)
        if choque:
            problemas.append(f"{a.nombre} y {b.nombre} chocan en: {', '.join(choque)}")
        if iguales := (a.archivos & b.archivos) - COMPARTIDOS - set(choque):
            avisos.append(f"{a.nombre} y {b.nombre} cambian a la vez: {', '.join(sorted(iguales))}")
    return problemas, avisos, len(abiertos)


def revisar_openspec(raiz: Path) -> list[str]:
    """Con OpenSpec los cambios tienen nombre, no número: lista los abiertos de cada rama."""
    cambios: dict[str, set[str]] = {}
    for ref in git(raiz, "for-each-ref", "refs/heads", "--format=%(refname:short)").splitlines():
        for ruta in git(raiz, "ls-tree", "-d", "--name-only", ref, "openspec/changes/").splitlines():
            nombre = Path(ruta).name
            if nombre != "archive":
                cambios.setdefault(nombre, set()).add(ref)
    print("\nCambios de OpenSpec abiertos:")
    for nombre, ramas in sorted(cambios.items()):
        print(f"  {nombre}: {', '.join(sorted(ramas))}")
    return []


def revisar_specs(raiz: Path) -> list[str]:
    if (raiz / "openspec").is_dir():
        return revisar_openspec(raiz)
    nombres: set[str] = set()
    for carpeta, _, _ in worktrees(raiz):
        if (carpeta / "specs").is_dir():
            nombres |= {p.name for p in (carpeta / "specs").iterdir() if p.is_dir() and any(p.iterdir())}
    for ref in git(raiz, "for-each-ref", "refs/heads", "refs/remotes", "--format=%(refname)").splitlines():
        nombres |= {Path(r).name for r in git(raiz, "ls-tree", "-d", "--name-only", ref, "specs/").splitlines()}
    por_numero: dict[int, set[str]] = {}
    for nombre in nombres:
        if m := RE_SPEC.match(nombre):
            por_numero.setdefault(int(m[1]), set()).add(nombre)
    print(f"\nSiguiente número libre en specs/: {max(por_numero, default=0) + 1:03d}")
    return [f"Número repetido en specs/: {', '.join(sorted(n))}" for n in por_numero.values() if len(n) > 1]


def carpetas_sueltas(raiz: Path) -> list[str]:
    registradas = {os.path.normcase(carpeta.resolve()) for carpeta, _, _ in worktrees(raiz)}
    base = raiz / ".claude" / "worktrees"
    return [
        f"{p.name} no es un worktree: un agente que trabaje ahí cambiaría la carpeta principal."
        for p in (sorted(base.iterdir()) if base.is_dir() else [])
        if p.is_dir() and os.path.normcase(p.resolve()) not in registradas
    ]


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(errors="replace")
    raiz = worktrees(Path(__file__).resolve().parent)[0][0]
    problemas, avisos, total = [], [], 0
    for etiqueta, ruta in REPOSITORIOS.items():
        repo = raiz / ruta
        if (repo / ".git").exists():
            p, a, n = revisar_repo(etiqueta, repo)
            problemas += [f"[{etiqueta}] {x}" for x in p]
            avisos += [f"[{etiqueta}] {x}" for x in a]
            total = max(total, n)
    problemas += revisar_specs(raiz) + carpetas_sueltas(raiz)
    if total > MAXIMO_TRABAJOS:
        avisos.append(f"Hay {total} trabajos abiertos en un repositorio; lo recomendado es {MAXIMO_TRABAJOS}.")

    for titulo, lista in (("CORREGIR", problemas), ("CUIDADO", avisos)):
        if lista:
            print(f"\n{titulo}")
            print("\n".join(f"  - {x}" for x in lista))
    print("\nResultado: " + ("hay algo que corregir." if problemas else "se puede trabajar en paralelo."))
    return 1 if problemas else 0


if __name__ == "__main__":
    sys.exit(main())
