"""Drives the real app on a real Windows desktop: Notepad, the shortcut, the clipboard, the mouse.
Usage: python window_test.py <PromptUntangler.exe> <folder for screenshots> <flow|limits|paste|tray|size|category|strength>   (needs pywin32, pillow and pywinauto; takes over the desktop)"""
import ctypes, json, os, subprocess, sys, time
import win32api, win32clipboard as cb, win32con, win32gui, win32process
from PIL import ImageGrab

PART = sys.argv[3]
EXE, OUT = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(os.environ["LOCALAPPDATA"], "PromptUntangler")
os.makedirs(OUT, exist_ok=True)
ctypes.windll.shcore.SetProcessDpiAwareness(2)
env = dict(os.environ, UNTANGLER_CLAUDE=os.path.join(HERE, "fake.cmd"))
DRAFT = "make me landing pgae for my coffe shop, menu n table booking token: ghp_abcdefghijklmnopqrstuv123456"
failed = []

def check(name, ok, info=""):
    print(("PASS  " if ok else "FAIL  ") + name + (f"   [{info}]" if info != "" and not ok else ""), flush=True)
    if not ok: failed.append(name)

def shot(name): ImageGrab.grab().save(os.path.join(OUT, name + ".png"))
def keys(*vks):
    for vk in vks: win32api.keybd_event(vk, 0, 0, 0); time.sleep(0.02)
    for vk in reversed(vks): win32api.keybd_event(vk, 0, win32con.KEYEVENTF_KEYUP, 0); time.sleep(0.02)
CTRL, ALT = win32con.VK_CONTROL, win32con.VK_MENU
def shortcut(key="D"): keys(CTRL, ALT, ord(key))

def board(write=None, mark=None):
    for _ in range(40):
        try: cb.OpenClipboard(); break
        except Exception: time.sleep(0.05)
    try:
        if write is not None:
            cb.EmptyClipboard(); cb.SetClipboardText(write, cb.CF_UNICODETEXT)
            if mark: cb.SetClipboardData(cb.RegisterClipboardFormat(mark), b"\0\0\0\0")
            return write
        return cb.GetClipboardData(cb.CF_UNICODETEXT) if cb.IsClipboardFormatAvailable(cb.CF_UNICODETEXT) else ""
    finally: cb.CloseClipboard()

def strip(title="Prompt Untangler"):
    found = []
    def each(h, _):
        if win32gui.IsWindowVisible(h) and win32gui.GetWindowText(h) == title: found.append(h)
    win32gui.EnumWindows(each, None)
    return found[0] if found else None
def small(): return strip("Prompt Untangler (small)")
def wait(f, seconds):
    end = time.time() + seconds
    while time.time() < end:
        if f(): return True
        time.sleep(0.05)
    return False
def click(x, y):
    """x, y as in the strip's own drawing: 660 wide, top left of the window is 0, 0."""
    l, t, r, _ = win32gui.GetWindowRect(strip()); k = (r - l) / 660
    win32api.SetCursorPos((int(l + x * k), int(t + y * k))); time.sleep(0.15)
    win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); time.sleep(0.05); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.05)
def away(): win32api.SetCursorPos((40, 500))
def lit(x, y):
    l, t, r, _ = win32gui.GetWindowRect(strip()); k = (r - l) / 660
    return ImageGrab.grab().getpixel((int(l + x * k), int(t + y * k)))[:3]
def processes(name): return subprocess.run(["tasklist", "/FI", f"IMAGENAME eq {name}", "/NH"], capture_output=True, text=True).stdout.lower().count(name.lower())
def start():
    p = subprocess.Popen([EXE], env=env); began = time.time()
    wait(lambda: win32gui.FindWindowEx(win32con.HWND_MESSAGE, 0, None, "PromptUntanglerKeys"), 20); print(f"INFO  start took {time.time() - began:.1f} s"); time.sleep(1.5); return p
def settings(**k):
    os.makedirs(DATA, exist_ok=True)
    with open(os.path.join(DATA, "settings.json"), "w") as f: json.dump({"Language": "same", "Greeted": True, "Keep": False, **k}, f)

note = os.path.join(OUT, "note.txt"); open(note, "w").close()
subprocess.Popen(["notepad.exe", note])
def notepad():
    h = []
    win32gui.EnumWindows(lambda w, _: h.append(w) if win32gui.IsWindowVisible(w) and "note" in win32gui.GetWindowText(w).lower() and "notepad" in win32gui.GetWindowText(w).lower() else None, None)
    return h[0] if h else None
wait(notepad, 20); time.sleep(2)
pad = notepad(); print("notepad:", win32gui.GetWindowText(pad) if pad else None)
def focus():
    l, t, r, b = win32gui.GetWindowRect(pad)
    win32api.SetCursorPos(((l + r) // 2, b - 60)); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.4)
win32gui.SetWindowPos(pad, 0, 60, 330, 900, 400, 0)
focus()
check("Notepad is in front", win32gui.GetForegroundWindow() == pad, win32gui.GetWindowText(win32gui.GetForegroundWindow()))

def text():
    keys(CTRL, ord("A")); board(""); keys(CTRL, ord("C")); time.sleep(0.4); return board()
def relaunch(**k):
    global p
    p.kill(); p.wait(); time.sleep(1.5); settings(**k); p = start()
def draft_in_pad(): focus(); keys(CTRL, ord("A")); board(DRAFT); keys(CTRL, ord("V")); time.sleep(0.2); keys(CTRL, ord("A")); keys(CTRL, ord("C")); time.sleep(0.4)

def flow():
    global p, result
    # First start
    settings(Greeted=False)
    board("hello"); began = time.time(); p = subprocess.Popen([EXE], env=env)
    check("first start says hello", wait(strip, 20)); print(f"INFO  first start took {time.time() - began:.1f} s"); time.sleep(0.6); shot("0-hello")
    away(); wait(lambda: not strip(), 12); check("hello leaves by itself", not strip())

    # The main flow, from a real copy in Notepad
    board(DRAFT); focus(); keys(CTRL, ord("V")); time.sleep(0.3); keys(CTRL, ord("A")); board(""); keys(CTRL, ord("C")); time.sleep(0.4)
    check("draft copied from Notepad", board() == DRAFT, board())
    away(); shortcut()
    check("shortcut opens the strip", wait(strip, 2)); time.sleep(0.6); shot("1-thinking")
    check("Notepad keeps the focus", win32gui.GetForegroundWindow() == pad)
    l, t, r, b = win32gui.GetWindowRect(strip()); w = win32api.GetSystemMetrics(0)
    check("top centre", t == 0 and abs((l + r) / 2 - w / 2) <= 1, (l, t, r, b, w))
    time.sleep(1.8); shot("2-writing"); check("clipboard untouched while writing", board() == DRAFT)
    check("result on the clipboard", wait(lambda: board().startswith("Build a landing page"), 12), board()[:60])
    time.sleep(1.5); shot("3-done"); result = board()
    check("letters and line breaks survive", "ə ı ş ğ ✓\r\n\r\nDesign:" in result, repr(result[70:130]))
    check("secret put back", "ghp_abcdefghijklmnopqrstuv123456" in result and "⟦" not in result)
    with open(os.path.join(os.environ["TEMP"], "fake-claude.json"), encoding="utf-8") as f: sent = json.load(f)
    check("secret never sent", "ghp_" not in sent["draft"] and "⟦1⟧" in sent["draft"])
    a = sent["args"]; check("empty options reach Claude", a[a.index("--tools") + 1] == "" and a[a.index("--setting-sources") + 1] == "" and "claude-opus-5-6" in a, a)
    check("Notepad still has the focus", win32gui.GetForegroundWindow() == pad)

    click(300, 30); time.sleep(0.6); away(); time.sleep(0.4); shot("4-open")
    check("click opens the full text", lit(60, 300) != lit(4, 300) and max(lit(50, 390)) < 60, (lit(60, 300), lit(50, 390)))
    time.sleep(9); check("open text stays", strip() is not None)
    check("clicking the strip leaves focus alone", win32gui.GetForegroundWindow() == pad)
    click(300, 30); time.sleep(0.3)
    board("other"); click(464, 33); time.sleep(0.5); check("copy button", board() == result, board()[:40]); shot("5-copied")
    click(566, 33); check("close button", wait(lambda: not strip(), 2))
    shortcut(); time.sleep(0.8); check("own result is shown, not rewritten", strip() is not None and board() == result); shot("6-again")
    shortcut(); check("and closed on the next press", wait(lambda: not strip(), 2))

def limits():
    global p, result
    settings(); p = start()
    board(DRAFT); shortcut(); wait(lambda: board() != DRAFT, 14); result = board(); shortcut(); wait(lambda: not strip(), 3)

    # Stop, retry
    board(DRAFT); shortcut(); time.sleep(2.2); click(498, 33); time.sleep(0.5); shot("7-stopped"); time.sleep(4)
    check("stop button keeps the draft", board() == DRAFT, board()[:40])
    wait(lambda: not strip(), 10); shortcut(); time.sleep(2); shortcut(); time.sleep(5); check("shortcut stops too", board() == DRAFT)

    # Things that must be left alone
    wait(lambda: not strip(), 12); board("hunter2hunter2", "ExcludeClipboardContentFromMonitorProcessing"); shortcut(); time.sleep(0.8); shot("8-password")
    time.sleep(4); check("marked passwords are not read", board() == "hunter2hunter2")
    board(DRAFT); shortcut(); time.sleep(2); board("newer copy"); time.sleep(6); check("newer copy is kept", board() == "newer copy", board()[:40]); shot("9-newer")
    wait(lambda: not strip(), 14)
    board(DRAFT); subprocess.run([EXE], env=env, timeout=20); check("opening the app again works as the shortcut", wait(lambda: board() == result, 14)); check("only one copy runs", processes("PromptUntangler.exe") == 1)

    # Cost of the animation
    time.sleep(1); h = win32api.OpenProcess(win32con.PROCESS_QUERY_INFORMATION, False, p.pid)
    def cpu(): t = win32process.GetProcessTimes(h); return (t["KernelTime"] + t["UserTime"]) / 1e7
    wait(lambda: not strip(), 14); time.sleep(1); c = cpu(); time.sleep(3); print(f"INFO  idle {100 * (cpu() - c) / 3:.1f} % of one core")
    board(DRAFT); shortcut(); time.sleep(1.5); c = cpu(); time.sleep(2.5); print(f"INFO  writing {100 * (cpu() - c) / 2.5:.1f} % of one core")
    wait(lambda: board() == result, 12); wait(lambda: not strip(), 14)

def paste():
    global p, result
    settings(); p = start()
    board(DRAFT); shortcut(); wait(lambda: board() != DRAFT, 14); result = board()

    # Paste, then paste and send; and neither when the user has moved on
    relaunch(Paste=True); check("nothing left of the old run", processes("python.exe") <= 3, processes("python.exe"))
    draft_in_pad(); away(); shortcut(); wait(lambda: board() == result, 12); time.sleep(1); shot("a-pasted"); check("pasted over the draft", text().strip() == result.strip(), text()[:60])
    for n in range(4): # a press as short as 20 ms must count every time
        wait(lambda: not strip(), 14); draft_in_pad(); shortcut(); time.sleep(1.6 + n * 0.37)
        keys(win32con.VK_END); keys(ord("X")); wait(lambda: board() == result, 12); time.sleep(0.8); got = text()
        check(f"not pasted once the user types, {n + 1}", got.lower() == DRAFT.lower() + "x", got[:140])
    wait(lambda: not strip(), 14); draft_in_pad(); shortcut(); time.sleep(2); focus(); wait(lambda: board() == result, 12); time.sleep(0.8); got = text()
    check("not pasted once the user clicks", got == DRAFT, got[:140])
    relaunch(Paste=True, Send=True); draft_in_pad(); shortcut(); wait(lambda: board() == result, 12); time.sleep(1.6); got = text(); check("then Enter", got.startswith(result) and got.endswith("\r\n"), repr(got[-30:]))


def tray():
    """The icon next to the clock and its menu, found the way a screen reader finds them."""
    global p
    from pywinauto import Desktop
    settings(); p = start(); d = Desktop(backend="uia")
    bar = d.window(class_name="Shell_TrayWnd")
    def icon(where): return [b for b in where.descendants(control_type="Button") if "Prompt Untangler" in (b.window_text() or "")]
    found = icon(bar)
    if not found:
        more = [b for b in bar.descendants(control_type="Button") if "hidden icons" in (b.window_text() or "").lower()]
        print("INFO  behind the arrow:", bool(more))
        if more: more[0].click_input(); time.sleep(1.5); shot("t-overflow")
        for w in d.windows():
            if "overflow" in (w.window_text() + w.class_name()).lower(): found += icon(w)
    check("icon next to the clock", bool(found))
    if not found: return
    for n, how in enumerate(("left", "right")):
        found[0].click_input(button=how); time.sleep(1); shot(f"t-menu-{how}")
        items = [m.window_text() for w in d.windows(process=p.pid) for m in w.descendants(control_type="MenuItem")]
        check(f"{how} click opens the menu", "Fix what I copied" in items and "Fix it as Gaming" in items and "My category: Auto" in items and "Strength: Fix" in items and "Always keep at the top" in items and "Quit" in items, items)
        if how == "left": keys(win32con.VK_ESCAPE); time.sleep(0.5); found = found if found[0].is_visible() else found
    for w in d.windows(process=p.pid):
        for m in w.descendants(control_type="MenuItem"):
            if m.window_text() == "Quit": m.click_input(); break
    try: p.wait(8); gone = True
    except subprocess.TimeoutExpired: gone = False
    check("Quit quits", gone)

FULL = """import tkinter as t
w = t.Tk(); w.attributes('-fullscreen', True); w.configure(bg='#ff00ff'); w.title('full'); w.after(6000, w.destroy); w.mainloop()"""

def size():
    """The small size at the top edge: always there, on every desktop and over full-screen windows."""
    global p, result
    def saved():
        with open(os.path.join(DATA, "settings.json")) as f: return json.load(f)
    def press_small():
        l, t, r, _ = win32gui.GetWindowRect(small()); win32api.SetCursorPos(((l + r) // 2, t + 10)); time.sleep(0.2)
        win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); time.sleep(0.05); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.6)
    def cloaked(h):
        v = ctypes.c_int(0); ctypes.windll.dwmapi.DwmGetWindowAttribute(h, 14, ctypes.byref(v), 4); return v.value
    def pill(): # its own dark colour, just below the top edge
        l, t, r, _ = win32gui.GetWindowRect(small()); k = (r - l) / 200
        return max(ImageGrab.grab().getpixel(((l + r) // 2 + int(-11 * k), t + 2))[:3]) < 60

    settings(Keep=True); away(); p = start()
    check("starts small", small() is not None and strip() is None); shot("s-0-start")
    l, t, r, b = win32gui.GetWindowRect(small()); check("small and top centre", t == 0 and abs((l + r) / 2 - win32api.GetSystemMetrics(0) / 2) <= 1, (l, t, r, b))
    h = win32api.OpenProcess(win32con.PROCESS_QUERY_INFORMATION, False, p.pid)
    def cpu(): q = win32process.GetProcessTimes(h); return (q["KernelTime"] + q["UserTime"]) / 1e7
    time.sleep(4); c = cpu(); time.sleep(4); used = 100 * (cpu() - c) / 4; print(f"INFO  small at rest {used:.1f} % of one core"); check("costs nothing at rest", used < 2, used)

    board(DRAFT); focus(); away(); shortcut(); check("first prompt opens the strip", wait(strip, 2) and not small())
    time.sleep(1.8); click(566, 33); check("shrinks while writing", wait(lambda: small() and not strip(), 2)); away(); shot("s-1-writing")
    check("keeps writing while small", wait(lambda: board() != DRAFT, 12)); result = board(); time.sleep(0.5); shot("s-2-ready")
    check("Notepad still has the focus", win32gui.GetForegroundWindow() == pad)
    time.sleep(9); check("small stays when ready", small() is not None and strip() is None); shot("s-3-rest"); check("size is remembered", saved()["Small"] is True)

    f = subprocess.Popen([sys.executable, "-c", FULL]); time.sleep(3); shot("s-4-full-screen")
    check("the window is full screen", ImageGrab.grab().getpixel((60, 400))[:3] == (255, 0, 255)); check("small shows over a full-screen window", pill()); f.wait(10)

    keys(CTRL, win32con.VK_LWIN, ord("D")); time.sleep(2.5); shot("s-5-second-desktop")
    moved = cloaked(pad) != 0; print("INFO  on a second desktop:", moved); check("a second desktop opened", moved)
    check("small is on the second desktop", small() is not None and cloaked(small()) == 0 and pill())
    keys(CTRL, win32con.VK_LWIN, win32con.VK_F4); time.sleep(2); check("and on the first again", cloaked(pad) == 0 and cloaked(small()) == 0 and pill())

    press_small(); check("click opens the strip", strip() is not None and small() is None); shot("s-6-strip")
    away(); time.sleep(9); check("the strip stays too", strip() is not None); check("that is remembered", saved()["Small"] is False)
    click(532, 33); time.sleep(0.4)
    board("   "); shortcut(); time.sleep(0.5)
    click(566, 33); wait(small, 2); shortcut(); check("a message opens the strip", wait(strip, 2)); away(); time.sleep(0.5); shot("s-7-message")
    check("and it shrinks again", wait(lambda: small() and not strip(), 12)); shot("s-8-after")

def category():
    """Which kind of work the prompt is written for: the user's own, one shortcut for one prompt, or a pick in the strip."""
    global p, result
    from pywinauto import Desktop
    d = Desktop(backend="uia"); FAKE = os.path.join(os.environ["TEMP"], "fake-claude.json")
    def saved():
        with open(os.path.join(DATA, "settings.json")) as f: return json.load(f)["Category"]
    def sent():
        with open(FAKE, encoding="utf-8") as f: s = json.load(f)["draft"]
        return s.split('<field name="')[1].split('"')[0] if s.startswith("<field") else "none"
    def buttons(): return d.window(handle=strip()).descendants(control_type="Button")
    def press(name): # found by name, pressed with the real mouse
        b = [b for b in buttons() if b.window_text().startswith(name)]
        if not b: return check("button " + name, False, [x.window_text() for x in buttons()])
        b[0].click_input(); time.sleep(0.5)
    def done(): return wait(lambda: board() not in ("", DRAFT), 12)

    settings(Keep=True, Category="gaming"); away(); p = start(); wait(small, 5); focus()
    board(DRAFT); away(); shortcut(); check("own category is written for", done() and sent() == "Gaming", sent()); time.sleep(0.5); shot("c-1-gaming")
    board(DRAFT); shortcut("W"); time.sleep(0.8); shot("c-2-copywriting"); check("Ctrl+Alt+W is for copywriting", done() and sent() == "Copywriting", sent())
    check("for that prompt only", saved() == "gaming", saved()); time.sleep(0.5)
    board(DRAFT); shortcut("R"); check("Ctrl+Alt+R is for reels", done() and sent() == "Reels", sent()); time.sleep(0.5)
    board(DRAFT); shortcut("G"); time.sleep(1.5); shortcut("B"); time.sleep(0.8); check("another category starts it again", sent() == "Development" and board() == DRAFT, sent()); check("and finishes", done())
    time.sleep(0.5); asked = os.path.getmtime(FAKE); shortcut("B"); time.sleep(2); check("the same category does not rewrite", os.path.getmtime(FAKE) == asked)
    if not strip():
        l, t, r, _ = win32gui.GetWindowRect(small()); win32api.SetCursorPos(((l + r) // 2, t + 10)); time.sleep(0.2)
        win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); time.sleep(0.05); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.6)
    press("Category"); shot("c-3-picker"); press("Copywriting"); time.sleep(0.8); shot("c-4-picked")
    check("a pick writes the prompt in hand again", sent() == "Copywriting", sent()); check("a pick stays", saved() == "copywriting", saved()); time.sleep(6)
    asked = os.path.getmtime(FAKE); board("something else"); press("Category"); press("General"); time.sleep(1.5)
    check("a pick leaves other copies alone", os.path.getmtime(FAKE) == asked and saved() == "general", saved())
    press("Category"); away(); time.sleep(0.6); shot("c-5-left"); check("the choices close when the mouse leaves", any(b.window_text().startswith("Category") for b in buttons()))
    check("Notepad still has the focus", win32gui.GetForegroundWindow() == pad)
    board(DRAFT); shortcut(); done(); check("General sends no field", sent() == "none", sent())
    time.sleep(6); press("Category"); press("Auto"); done(); time.sleep(0.5); shot("c-6-auto")
    check("Auto finds the category itself", sent() == "Development" and saved() == "auto", [sent(), saved()])
    check("and says which", any(b.window_text().startswith("Category: Auto: Development") for b in buttons()), [b.window_text() for b in buttons()])
    asked = os.path.getmtime(FAKE); press("Category"); press("Development"); time.sleep(1.5); check("picking what Auto found does not rewrite", os.path.getmtime(FAKE) == asked)

def strength():
    """The slider: how far a result goes beyond the draft."""
    global p, result
    from pywinauto import Desktop
    d = Desktop(backend="uia"); FAKE = os.path.join(os.environ["TEMP"], "fake-claude.json")
    def saved():
        with open(os.path.join(DATA, "settings.json")) as f: return json.load(f).get("Strength", "fix")
    def sent():
        with open(FAKE, encoding="utf-8") as f: s = json.load(f)["draft"]
        return s.split('<strength name="')[1].split('"')[0] if "<strength" in s else "none", s
    def names(): return [b.window_text() for b in d.window(handle=strip()).descendants(control_type="Button")]
    def open_picker():
        [b for b in d.window(handle=strip()).descendants(control_type="Button") if b.window_text().startswith("Category")][0].click_input(); time.sleep(0.5)
    def at(x, y=75):
        l, t, r, _ = win32gui.GetWindowRect(strip()); k = (r - l) / 660; win32api.SetCursorPos((int(l + x * k), int(t + y * k))); time.sleep(0.12)
    def done(): return wait(lambda: board() not in ("", DRAFT), 12)
    FIX, BOOST, INVENT, BLUEPRINT = 121, 192, 262, 333 # where the stops are

    settings(Keep=True, Category="gaming"); away(); p = start(); wait(small, 5); focus()
    board(DRAFT); away(); shortcut(); check("starts on Fix", done() and sent()[0] == "none", sent()[0]); time.sleep(0.5); check("Fix is not mentioned", any(n == "Category: Gaming, strength: Fix" for n in names()), names())
    open_picker(); shot("p-1-slider"); asked = os.path.getmtime(FAKE)
    at(FIX); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); at(155); at(BOOST); at(230); shot("p-2-dragging"); at(INVENT); time.sleep(0.6)
    check("nothing starts while dragging", os.path.getmtime(FAKE) == asked and saved() == "fix", saved())
    win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.8); shot("p-3-invent")
    s = sent(); check("letting go rewrites the prompt in hand", s[0] == "Invent" and '<field name="Gaming"' in s[1], s[0]); check("the draft is the original one", "landing pgae" in s[1]); check("ideas of the category are sent", "creative director whose games" in s[1])
    check("it stays", saved() == "invent", saved()); time.sleep(6); check("the strip says so", any(n == "Category: Gaming, strength: Invent" for n in names()), names()); shot("p-4-done")
    board(DRAFT); shortcut("B"); time.sleep(0.8); s = sent(); check("it holds for every category", s[0] == "Invent" and '<field name="Development"' in s[1], s[0]); done(); time.sleep(0.5)
    time.sleep(6); open_picker(); click(BLUEPRINT, 75); time.sleep(0.8); s = sent(); check("the last stop is Blueprint", s[0] == "Blueprint" and "What an idea is worth here" not in s[1], s[0]); shot("p-4b-blueprint")
    check("Blueprint is written to the end", wait(lambda: "Stop" in names(), 2) and wait(lambda: "Stop" not in names(), 15), names()); time.sleep(0.5) # a click while it is written would rightly start it again
    board("something else"); asked = os.path.getmtime(FAKE); open_picker(); click(BOOST, 75); time.sleep(1.2)
    check("a click on a stop works, and leaves other copies alone", saved() == "boost" and os.path.getmtime(FAKE) == asked, saved())
    open_picker(); at(BOOST); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0); at(FIX); at(40, 300); time.sleep(0.4); win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0); time.sleep(0.6)
    check("letting go outside the strip counts too", saved() == "fix", saved()); shot("p-5-fix")
    check("Notepad still has the focus", win32gui.GetForegroundWindow() == pad)

{"category": category, "strength": strength, "size": size, "tray": tray, "flow": flow, "limits": limits, "paste": paste}[PART]()
p.kill(); time.sleep(2); check("no Claude left running", processes("python.exe") <= 2, processes("python.exe"))
print("\nFAILED: " + ", ".join(failed) if failed else "\nall passed"); sys.exit(bool(failed))
