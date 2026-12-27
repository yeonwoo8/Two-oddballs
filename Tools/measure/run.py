"""측정 실행. 먼저 Unity에서 Tools > Measure > Build Measure Player.

  python Tools/measure/run.py bolts  --delay 75 --loss 0.02
  python Tools/measure/run.py fusion --delay 75 --loss 0.02
  python Tools/measure/run.py roll   --delay 75 --loss 0.02   # 게스트 구르기 무적
  python Tools/measure/run.py perf
  python Tools/measure/run.py play --delay 75 --loss 0.02   # 직접 조작. 한 창을 닫으면 끝
  python Tools/measure/run.py join --when travel --offset 300   # 행성 이동이 시작되고 300ms 뒤 접속
  python Tools/measure/run.py rejoin   # 재접속 복구. 실제 세션(Relay)을 쓰므로 인터넷 필요
  python Tools/measure/run.py pet --delay 40   # 둘 다 자석펫일 때 누가 줍나
결과는 --out(기본: 임시 폴더의 TwoOddballs-measure)/<이름>/ 에 쌓이고 analyze.py가 읽는다. delay는 편도 ms.
"""
import argparse, os, subprocess, tempfile, threading, time
from udp_proxy import run as proxy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXE = os.path.join(ROOT, "Builds", "Measure", "TwoOddballs.exe")

a = argparse.ArgumentParser()
a.add_argument("scenario", choices=["bolts", "fusion", "roll", "perf", "join", "rejoin", "pet", "play"])
a.add_argument("--delay", type=float, default=75)
a.add_argument("--jitter", type=float, default=0)
a.add_argument("--loss", type=float, default=0)
a.add_argument("--name")
a.add_argument("--out", default=os.path.join(tempfile.gettempdir(), "TwoOddballs-measure"))
a.add_argument("--gap", type=float, default=20, help="호스트를 띄우고 클라를 띄울 때까지 (초)")
a.add_argument("--when", choices=["travel", "boot"], default="travel")
a.add_argument("--offset", type=float, default=0)
a.add_argument("--timeout", type=float, default=900)
o = a.parse_args()

start_ms = time.time() * 1000 + 25000  # join: 두 빌드가 함께 기다리는 시각
if o.scenario == "join":
    o.gap = 0
    o.name = o.name or "join_%s_%g" % (o.when, o.offset)
name = o.name or (o.scenario if o.scenario == "perf" else "%s_%g_%g" % (o.scenario, o.delay * 2, o.loss * 100))
out = os.path.join(o.out, name)
os.makedirs(out, exist_ok=True)


code_file = os.path.join(out, "code.txt")
if os.path.exists(code_file):
    os.remove(code_file)


def launch(role, port, size, when=None, tag=""):
    return subprocess.Popen([EXE, "-measure", role, "-mscenario", o.scenario, "-mport", str(port),
                             "-mout", os.path.join(out, role + tag + ".csv"), "-logFile", os.path.join(out, role + tag + ".log"),
                             "-mjoin", when or o.when, "-mcode", code_file, "-mprofile", "measure" + role, "-mstart", "%.0f" % start_ms, "-moffset", str(o.offset),
                             "-screen-fullscreen", "0", "-screen-width", str(size[0]), "-screen-height", str(size[1])])


if o.scenario == "perf":
    procs = [launch("perf", 7811, (1920, 1080))]
    stop = None
elif o.scenario == "rejoin":
    stop = None
    procs = [launch("host", 7811, (640, 360)), launch("client", 7811, (640, 360))]
else:
    stop = threading.Event()
    t = threading.Thread(target=proxy, args=(7812, 7811, o.delay, o.jitter, o.loss, os.path.join(out, "packets.csv"), stop))
    t.start()
    size = (940, 530) if o.scenario == "play" else (640, 360)
    procs = [launch("host", 7811, size)]
    time.sleep(o.gap)
    procs.append(launch("client", 7812, size))

play = o.scenario == "play"
deadline = float("inf") if play else time.time() + o.timeout
try:
    if o.scenario == "rejoin":
        while all(p.poll() is None for p in procs) and time.time() < deadline:
            time.sleep(0.1)
        if procs[0].poll() is None and procs[1].poll() is not None:  # 게스트가 스스로 강제 종료함 → 바로 다시 띄운다
            procs.append(launch("client", 7811, (640, 360), when="again", tag="2"))
    # 클라가 먼저 끝나도 호스트가 정리할 때까지 기다린다
    alive = all if play else any
    while alive(p.poll() is None for p in procs) and time.time() < deadline:
        time.sleep(0.5)
finally:
    for p in procs:
        if p.poll() is None:
            p.kill()
            print("closed" if play else "killed (timeout)")
    if stop:
        stop.set()
        t.join()
print("done:", out)
