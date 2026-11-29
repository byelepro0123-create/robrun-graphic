"""
Outil écran & jeu (Windows)
- Onglet Couleurs : saturation, luminosité, contraste, chaleur, gamma
- Onglet Crosshair : viseur affiché au centre de l'écran
- Onglet Boost FPS : priorité du jeu + plan d'alimentation hautes performances

Aucune installation de module : Python seul suffit.
"""
import ctypes
import subprocess
import tkinter as tk
from tkinter import ttk, colorchooser, messagebox
from ctypes import wintypes

if not hasattr(ctypes, "windll"):
    raise SystemExit("Ce logiciel fonctionne uniquement sous Windows.")

user32 = ctypes.windll.user32
gdi32 = ctypes.windll.gdi32
kernel32 = ctypes.windll.kernel32

user32.GetDC.restype = wintypes.HDC
user32.GetDC.argtypes = [wintypes.HWND]
user32.ReleaseDC.argtypes = [wintypes.HWND, wintypes.HDC]
gdi32.SetDeviceGammaRamp.argtypes = [wintypes.HDC, ctypes.c_void_p]
kernel32.OpenProcess.restype = wintypes.HANDLE
kernel32.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
kernel32.SetPriorityClass.argtypes = [wintypes.HANDLE, wintypes.DWORD]
kernel32.CloseHandle.argtypes = [wintypes.HANDLE]

try:
    mag = ctypes.WinDLL("Magnification.dll")
except OSError:
    mag = None


class MAGCOLOREFFECT(ctypes.Structure):
    _fields_ = [("transform", (ctypes.c_float * 5) * 5)]


# ---------------------------------------------------------------- Couleurs
def apply_color(sat=1.0, bright=0.0, contrast=1.0, warmth=0.0):
    """Applique un filtre de couleur sur tout l'écran (matrice 5x5)."""
    if mag is None:
        return False
    lum = (0.3086, 0.6094, 0.0820)
    m = [[0.0] * 5 for _ in range(5)]
    for i in range(3):
        for j in range(3):
            m[i][j] = (lum[i] * (1 - sat) + (sat if i == j else 0.0)) * contrast
    kr, kb = 1 + 0.25 * warmth, 1 - 0.25 * warmth
    for i in range(3):
        m[i][0] *= kr
        m[i][2] *= kb
    t = 0.5 * (1 - contrast) + bright
    m[4][0] = m[4][1] = m[4][2] = t
    m[3][3] = 1.0
    m[4][4] = 1.0
    eff = MAGCOLOREFFECT()
    for i in range(5):
        for j in range(5):
            eff.transform[i][j] = m[i][j]
    return bool(mag.MagSetFullscreenColorEffect(ctypes.byref(eff)))


def apply_gamma(g=1.0):
    """g = 1.0 normal ; > 1 plus clair ; < 1 plus sombre."""
    ramp = ((ctypes.c_ushort * 256) * 3)()
    for i in range(256):
        v = int(((i / 255) ** (1 / g)) * 65535)
        for c in range(3):
            ramp[c][i] = v
    hdc = user32.GetDC(None)
    ok = gdi32.SetDeviceGammaRamp(hdc, ctypes.byref(ramp))
    user32.ReleaseDC(None, hdc)
    return bool(ok)


# ---------------------------------------------------------------- Crosshair
KEY = "#010101"  # couleur rendue transparente


class Crosshair:
    def __init__(self, root):
        self.root = root
        self.win = tk.Toplevel(root)
        self.win.overrideredirect(True)
        self.win.attributes("-topmost", True)
        self.win.attributes("-transparentcolor", KEY)
        self.win.configure(bg=KEY)
        self.canvas = tk.Canvas(self.win, bg=KEY, highlightthickness=0)
        self.canvas.pack()
        self.win.withdraw()
        self.visible = False

    def draw(self, color, size, thick, gap, dot):
        s, t, a = int(size), int(thick), int(gap)
        total = 2 * (s + a) + t
        self.canvas.config(width=total, height=total)
        self.canvas.delete("all")
        kw = dict(fill=color, outline="")
        c0, c1 = s + a, s + a + t
        self.canvas.create_rectangle(c0, 0, c1, s, **kw)
        self.canvas.create_rectangle(c0, s + 2 * a + t, c1, total, **kw)
        self.canvas.create_rectangle(0, c0, s, c1, **kw)
        self.canvas.create_rectangle(s + 2 * a + t, c0, total, c1, **kw)
        if dot:
            self.canvas.create_rectangle(c0 - 1, c0 - 1, c1 + 1, c1 + 1, **kw)
        x = (self.root.winfo_screenwidth() - total) // 2
        y = (self.root.winfo_screenheight() - total) // 2
        self.win.geometry(f"{total}x{total}+{x}+{y}")
        if self.visible:
            self.make_click_through()

    def make_click_through(self):
        self.win.update_idletasks()
        hwnd = user32.GetParent(self.win.winfo_id()) or self.win.winfo_id()
        style = user32.GetWindowLongW(hwnd, -20)
        # LAYERED | TRANSPARENT (laisse passer les clics) | TOOLWINDOW
        user32.SetWindowLongW(hwnd, -20, style | 0x80000 | 0x20 | 0x80)

    def show(self, on):
        self.visible = on
        if on:
            self.win.deiconify()
            self.win.attributes("-topmost", True)
            self.make_click_through()
        else:
            self.win.withdraw()


# ---------------------------------------------------------------- Boost FPS
HIGH_PERF = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"
BALANCED = "381b4222-f694-41f0-9685-ff5bb260df2e"


def find_game_pids(title_part):
    pids = set()
    needle = title_part.lower()
    me = kernel32.GetCurrentProcessId()

    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def cb(hwnd, _):
        if user32.IsWindowVisible(hwnd):
            n = user32.GetWindowTextLengthW(hwnd)
            if n:
                buf = ctypes.create_unicode_buffer(n + 1)
                user32.GetWindowTextW(hwnd, buf, n + 1)
                if needle in buf.value.lower():
                    pid = wintypes.DWORD()
                    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
                    if pid.value != me:
                        pids.add(pid.value)
        return True

    user32.EnumWindows(cb, 0)
    return pids


def set_priority(pid, high):
    h = kernel32.OpenProcess(0x0200, False, pid)  # PROCESS_SET_INFORMATION
    if not h:
        return False
    ok = kernel32.SetPriorityClass(h, 0x80 if high else 0x20)  # HIGH / NORMAL
    kernel32.CloseHandle(h)
    return bool(ok)


def set_power_plan(guid):
    r = subprocess.run(["powercfg", "/setactive", guid],
                       capture_output=True, creationflags=0x08000000)
    return r.returncode == 0


# ---------------------------------------------------------------- Interface
class App:
    def __init__(self):
        self.root = tk.Tk()
        self.root.title("Outil écran & jeu")
        self.root.resizable(False, False)
        self.crosshair = Crosshair(self.root)
        self.color = "#00ff00"

        self.mag_ok = bool(mag) and bool(mag.MagInitialize())
        if not self.mag_ok:
            messagebox.showwarning(
                "Couleurs", "Le filtre de couleurs n'est pas disponible sur ce PC.\n"
                "Le gamma, le crosshair et le boost restent utilisables.")

        nb = ttk.Notebook(self.root)
        nb.pack(fill="both", expand=True, padx=10, pady=10)
        self.build_colors(nb)
        self.build_crosshair(nb)
        self.build_boost(nb)
        self.root.protocol("WM_DELETE_WINDOW", self.quit)

    # --- widgets utilitaires
    def slider(self, parent, label, lo, hi, default, on_change, fmt="{:.2f}"):
        var = tk.DoubleVar(value=default)
        row = ttk.Frame(parent)
        row.pack(fill="x", pady=4)
        ttk.Label(row, text=label, width=12).pack(side="left")
        val = ttk.Label(row, text=fmt.format(default), width=6)
        val.pack(side="right")
        ttk.Scale(row, from_=lo, to=hi, variable=var, length=240).pack(
            side="left", fill="x", expand=True, padx=6)

        def changed(*_):
            val.config(text=fmt.format(var.get()))
            on_change()

        var.trace_add("write", changed)
        var.default = default
        return var

    # --- onglet couleurs
    def build_colors(self, nb):
        f = ttk.Frame(nb, padding=12)
        nb.add(f, text="Couleurs")
        self.sat = self.slider(f, "Saturation", 0.0, 2.0, 1.0, self.update_colors)
        self.bri = self.slider(f, "Luminosité", -0.3, 0.3, 0.0, self.update_colors)
        self.con = self.slider(f, "Contraste", 0.5, 1.5, 1.0, self.update_colors)
        self.war = self.slider(f, "Chaleur", -1.0, 1.0, 0.0, self.update_colors)
        self.gam = self.slider(f, "Gamma", 0.5, 2.0, 1.0, self.update_colors)
        ttk.Button(f, text="Réinitialiser les couleurs",
                   command=self.reset_colors).pack(pady=(10, 0))
        ttk.Label(f, text="Fonctionne en plein écran fenêtré (borderless).",
                  foreground="gray").pack(pady=(8, 0))

    def update_colors(self):
        if self.mag_ok:
            apply_color(self.sat.get(), self.bri.get(), self.con.get(), self.war.get())
        apply_gamma(self.gam.get())

    def reset_colors(self):
        for v in (self.sat, self.bri, self.con, self.war, self.gam):
            v.set(v.default)

    # --- onglet crosshair
    def build_crosshair(self, nb):
        f = ttk.Frame(nb, padding=12)
        nb.add(f, text="Crosshair")
        self.show_var = tk.BooleanVar(value=False)
        self.dot_var = tk.BooleanVar(value=True)
        ttk.Checkbutton(f, text="Afficher le crosshair", variable=self.show_var,
                        command=self.toggle_crosshair).pack(anchor="w")
        ttk.Checkbutton(f, text="Point au centre", variable=self.dot_var,
                        command=self.update_crosshair).pack(anchor="w")
        self.c_size = self.slider(f, "Longueur", 2, 60, 12, self.update_crosshair, "{:.0f}")
        self.c_thick = self.slider(f, "Épaisseur", 1, 8, 2, self.update_crosshair, "{:.0f}")
        self.c_gap = self.slider(f, "Écart", 0, 30, 4, self.update_crosshair, "{:.0f}")
        ttk.Button(f, text="Choisir la couleur", command=self.pick_color).pack(pady=(10, 0))
        self.update_crosshair()

    def update_crosshair(self):
        self.crosshair.draw(self.color, self.c_size.get(), self.c_thick.get(),
                            self.c_gap.get(), self.dot_var.get())

    def toggle_crosshair(self):
        self.crosshair.show(self.show_var.get())
        self.update_crosshair()

    def pick_color(self):
        rgb, hexa = colorchooser.askcolor(color=self.color, title="Couleur du crosshair")
        if hexa:
            self.color = hexa if hexa.lower() != KEY else "#020202"
            self.update_crosshair()

    # --- onglet boost
    def build_boost(self, nb):
        f = ttk.Frame(nb, padding=12)
        nb.add(f, text="Boost FPS")
        ttk.Label(f, text="Mot du titre de la fenêtre du jeu :").pack(anchor="w")
        self.title_var = tk.StringVar(value="ROB RUN")
        ttk.Entry(f, textvariable=self.title_var, width=30).pack(anchor="w", pady=4)
        ttk.Button(f, text="🚀 BOOSTER LES FPS",
                   command=lambda: self.boost(True)).pack(fill="x", pady=(10, 4))
        ttk.Button(f, text="Annuler le boost",
                   command=lambda: self.boost(False)).pack(fill="x")
        self.status = ttk.Label(f, text="Lance d'abord le jeu, puis clique sur Booster.",
                                wraplength=320, foreground="gray")
        self.status.pack(pady=(10, 6), anchor="w")
        ttk.Label(f, wraplength=320, foreground="gray", text=(
            "Le bouton met le jeu en priorité haute et active le plan d'alimentation "
            "Hautes performances. Pour des graphismes « potato », baisse aussi la "
            "qualité (ombres, effets, anti-aliasing, résolution) dans les options du jeu."
        )).pack(anchor="w")

    def boost(self, on):
        title = self.title_var.get().strip()
        pids = find_game_pids(title) if title else set()
        done = sum(set_priority(p, on) for p in pids)
        plan_ok = set_power_plan(HIGH_PERF if on else BALANCED)
        if not pids:
            msg = "Jeu introuvable : lance-le et vérifie le mot du titre. "
        else:
            msg = f"Priorité {'haute' if on else 'normale'} appliquée ({done}/{len(pids)}). "
        msg += ("Plan d'alimentation changé." if plan_ok
                else "Plan d'alimentation non modifié.")
        self.status.config(text=msg, foreground="black")

    # --- fin
    def quit(self):
        try:
            if self.mag_ok:
                apply_color()
                mag.MagUninitialize()
            apply_gamma(1.0)
        finally:
            self.root.destroy()

    def run(self):
        self.root.mainloop()


if __name__ == "__main__":
    App().run()
