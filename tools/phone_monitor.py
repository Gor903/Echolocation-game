#!/usr/bin/env python3
"""Watches Echolocation on a phone over adb while somebody plays: only looks, changes nothing.

    phone_monitor.py <output folder> [--adb path] [--hours 4]

Writes samples.csv (every 10 s: FPS, slow frames, memory, heat, battery), events.log (only
problems), log.txt (the game's own log lines), status.json (a summary), and a picture of the
screen when the game stays slow. Stops by itself after --hours, after 30 minutes without the
phone, or when a file named STOP appears in the output folder.
"""
import argparse
import csv
import json
import re
import statistics
import subprocess
import threading
import time
from pathlib import Path

APP = "com.gor903.echolocation"
LOOK, SAMPLE, SLOW_SAMPLE = 1.5, 10, 30     # seconds
LONG_MS = 100                               # one frame the eye sees
LOW_FPS = 50                                # the game aims at 60
HEAT = ["none", "light", "moderate", "severe", "critical", "emergency", "shutdown"]

p = argparse.ArgumentParser()
p.add_argument("out")
p.add_argument("--adb", default="adb")
p.add_argument("--hours", type=float, default=4)
a = p.parse_args()
out = Path(a.out)
out.mkdir(parents=True, exist_ok=True)
stop = out / "STOP"
started = time.time()


def adb(*args, timeout=8, raw=False):
    try:
        r = subprocess.run([a.adb, *args], capture_output=True, timeout=timeout)
        return r.stdout if raw else r.stdout.decode("utf-8", "replace")
    except (subprocess.TimeoutExpired, OSError):
        return b"" if raw else ""


def sh(cmd, **kw):
    return adb("shell", cmd, **kw)


lock = threading.Lock()
event_count = {}


def event(kind, text):
    with lock:
        event_count[kind] = event_count.get(kind, 0) + 1
        with open(out / "events.log", "a", encoding="utf-8") as f:
            f.write(f"{time.strftime('%H:%M:%S')} {kind}: {text}\n")


def follow_log():
    """The game's lines only: nothing about the phone's other apps is kept."""
    while not stop.exists():
        try:
            proc = subprocess.Popen([a.adb, "logcat", "-v", "time", "-T", "1"], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
        except OSError:
            time.sleep(5)
            continue
        with open(out / "log.txt", "a", encoding="utf-8") as f:
            for raw in proc.stdout:
                line = raw.decode("utf-8", "replace").rstrip()
                unity = re.search(r" [VDIWEF]/Unity\s*\(", line)
                if not unity and APP not in line:
                    continue
                f.write(line + "\n")
                f.flush()
                if unity and (" E/Unity" in line or "Exception" in line):
                    event("game error", line[:300])
                elif re.search(r"FATAL|ANR in|has died|am_crash|lowmemorykiller|Force finishing", line):
                    event("system", line[:300])
                if stop.exists():
                    break
        proc.kill()
        time.sleep(3)


def layer():
    names = [n.strip() for n in sh("dumpsys SurfaceFlinger --list").splitlines() if APP in n]
    names = [re.sub(r"^RequestedLayerState\{(.*?)(?: parentId=.*)?\}$", r"\1", n) for n in names]
    views = [n for n in names if "SurfaceView" in n and "Background" not in n]
    # The one that really draws has frame times.
    for n in [v for v in views if "BLAST" in v] + views + names:
        if len(frames(n)) > 2:
            return n
    return None


def frames(name):
    result = []
    for line in sh(f"dumpsys SurfaceFlinger --latency '{name}'").splitlines()[1:]:
        t = line.split()
        if len(t) == 3 and t[1].isdigit() and 0 < int(t[1]) < 2 ** 62:
            result.append(int(t[1]))
    return result


def number(pattern, text, default=None):
    m = re.search(pattern, text)
    return int(m.group(1)) if m else default


threading.Thread(target=follow_log, daemon=True).start()
new = not (out / "samples.csv").exists()
table = open(out / "samples.csv", "a", newline="", encoding="utf-8")
write = csv.writer(table)
if new:
    write.writerow(["time", "playing", "fps", "worst_ms", "long_frames", "pss_mb", "native_mb", "graphics_mb", "unity_other_mb",
                    "cpu_percent", "battery_c", "skin_c", "heat", "battery_percent", "charging"])

name, last, pid = None, 0, None
gaps, memory, slow_since = [], {}, None
all_fps, all_mem = [], []
long_total = 0
heat_was, hot_told, mem_told, last_picture = 0, 0, 0, 0
cpu = None
next_sample, next_slow, seen_phone = time.time() + SAMPLE, 0, time.time()

while time.time() - started < a.hours * 3600 and not stop.exists():
    turn = time.time()
    if adb("get-state").strip() != "device":
        if turn - seen_phone > 1800:
            event("stopped", "no phone for 30 minutes")
            break
        name = None
        last = 0
        time.sleep(3)
        continue
    if turn - seen_phone > 15:
        event("phone", f"back after {turn - seen_phone:.0f} s without USB")
    seen_phone = turn

    now_pid = sh(f"pidof {APP}").strip().split(" ")[0] or None
    if now_pid != pid:
        event("game", f"started (pid {now_pid})" if now_pid else "closed")
        pid, name, last = now_pid, None, 0
    focus = sh("dumpsys window | grep -E 'mCurrentFocus|mFocusedApp'")
    playing = pid is not None and APP in focus

    if playing:
        if name is None:
            name = layer()
            last = 0
        times = frames(name) if name else []
        fresh = [t for t in times if t > last]
        if last and fresh:
            fresh = [last] + fresh
        gaps += [(b - c) / 1e6 for c, b in zip(fresh, fresh[1:])]
        if fresh:
            last = fresh[-1]
        elif name:
            name = None     # a new surface after coming back to the game
    else:
        last = 0

    if turn >= next_slow and pid:
        next_slow = turn + SLOW_SAMPLE
        info = sh(f"dumpsys meminfo {pid}", timeout=15)
        memory = {
            "pss": (number(r"TOTAL PSS:\s+(\d+)", info) or number(r"TOTAL\s+(\d+)", info, 0)) // 1024,
            "native": number(r"Native Heap:\s+(\d+)", info, 0) // 1024,
            "graphics": number(r"Graphics:\s+(\d+)", info, 0) // 1024,
            "other": number(r"Private Other:\s+(\d+)", info, 0) // 1024,
        }
        if memory["pss"]:
            all_mem.append((turn, memory["pss"]))
            base = statistics.median(m for _, m in all_mem[:6])
            if len(all_mem) > 6 and memory["pss"] > base + 200 and memory["pss"] > mem_told + 100:
                mem_told = memory["pss"]
                event("memory", f"{memory['pss']} MB, {base:.0f} MB at the start")
        m = re.search(rf"^\s*{pid}\s.*", sh(f"top -b -n 1 -p {pid}"), re.M)
        cols = m.group(0).split() if m else []
        cpu = cols[8] if len(cols) > 8 else None

    if turn >= next_sample:
        next_sample = turn + SAMPLE
        battery = sh("dumpsys battery")
        thermal = sh("dumpsys thermalservice")
        battery_c = number(r"temperature:\s*(\d+)", battery, 0) / 10
        skin = re.findall(r"Temperature\{mValue=([\d.]+), mType=3,", thermal.split("Current temperatures from HAL")[-1])
        skin_c = max(map(float, skin)) if skin else None
        heat = number(r"Thermal Status:\s*(\d)", thermal, 0)
        if heat != heat_was:
            event("heat", f"Android says {HEAT[min(heat, 6)]} (was {HEAT[min(heat_was, 6)]}), battery {battery_c} C, skin {skin_c} C")
            heat_was = heat
        if battery_c >= 42 and battery_c >= hot_told + 1:
            hot_told = battery_c
            event("heat", f"battery {battery_c} C")
        fps = worst = longs = None
        if len(gaps) > 5:
            fps, worst = 1000 * len(gaps) / sum(gaps), max(gaps)
            longs = sum(g > LONG_MS for g in gaps)
            long_total += longs
            all_fps.append(fps)
            if longs:
                event("long frame", f"{longs} over {LONG_MS} ms, worst {worst:.0f} ms (loading a level counts too)")
            if fps < LOW_FPS:
                slow_since = slow_since or turn
                event("slow", f"{fps:.0f} FPS")
                if turn - slow_since >= 15 and turn - last_picture > 120:
                    last_picture = turn
                    (out / f"slow-{time.strftime('%H%M%S')}.png").write_bytes(adb("exec-out", "screencap", "-p", raw=True))
            else:
                slow_since = None
        gaps = []
        write.writerow([time.strftime("%H:%M:%S"), int(playing), fps and round(fps, 1), worst and round(worst), longs,
                        memory.get("pss"), memory.get("native"), memory.get("graphics"), memory.get("other"), cpu,
                        battery_c, skin_c, heat, number(r"level:\s*(\d+)", battery),
                        int(bool(re.search(r"(AC|USB|Wireless) powered: true", battery)))])
        table.flush()
        (out / "status.json").write_text(json.dumps({
            "updated": time.strftime("%Y-%m-%d %H:%M:%S"), "minutes": round((turn - started) / 60, 1),
            "playing": playing, "layer": name, "fps_now": fps and round(fps, 1),
            "fps_median": round(statistics.median(all_fps), 1) if all_fps else None,
            "fps_lowest_10s": round(min(all_fps), 1) if all_fps else None, "long_frames": long_total,
            "memory_mb": {"first": all_mem[0][1], "now": all_mem[-1][1], "most": max(m for _, m in all_mem)} if all_mem else None,
            "battery_c": battery_c, "skin_c": skin_c, "heat": HEAT[min(heat, 6)], "events": event_count}, indent=1))
    time.sleep(max(0.1, LOOK - (time.time() - turn)))

event("stopped", f"after {(time.time() - started) / 60:.0f} minutes")
stop.touch()
