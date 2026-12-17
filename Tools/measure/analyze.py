"""run.py 결과를 숫자로. python Tools/measure/analyze.py <결과 폴더>..."""
import bisect, csv, os, re, statistics as st, sys
from collections import defaultdict

BOLT_SPEED = 20.0  # Weapon_EnergyLauncher


def rows(path):
    with open(path, encoding="utf-8") as f:
        return [r for r in csv.reader(f) if r]


def pct(v, q):
    v = sorted(v)
    return v[min(len(v) - 1, int(len(v) * q))] if v else float("nan")


def phases(data):
    out, begin = {}, {}
    for r in data:
        if r[0] != "PHASE":
            continue
        if r[3] == "begin":
            begin[r[2]] = float(r[1])
        else:
            out[r[2]] = (begin[r[2]], float(r[1]))
    return out


def tracks(data):
    """(쏜 사람, 번호) -> [(서버 시각, 벽시계 ms, x, z)]"""
    t = defaultdict(list)
    for r in data:
        if r[0] == "POS":
            t[(int(r[3]), int(r[4]))].append((float(r[2]), float(r[1]), float(r[5]), float(r[6])))
    return t


def at(track, axis, when):
    keys = [p[axis] for p in track]
    i = bisect.bisect_left(keys, when)
    if i == 0 or i == len(keys):
        return None
    a, b = track[i - 1], track[i]
    k = (when - a[axis]) / (b[axis] - a[axis]) if b[axis] > a[axis] else 0
    return a[2] + (b[2] - a[2]) * k, a[3] + (b[3] - a[3]) * k


def errors(host, client, shooter, axis):
    out = []
    for key in host.keys() & client.keys():
        if key[0] != shooter:
            continue
        for p in host[key]:
            q = at(client[key], axis, p[axis])
            if q:
                out.append(((p[2] - q[0]) ** 2 + (p[3] - q[1]) ** 2) ** 0.5)
    return out


def off_line(host, client, shooter, spawns):
    """같은 탄의 두 궤적이 같은 직선 위인가 (시간 차이는 빼고 모양만)"""
    worst = 0
    for key in host.keys() & client.keys():
        if key[0] != shooter or key not in spawns:
            continue
        ox, oz, dx, dz = spawns[key]
        for t in (host[key], client[key]):
            for p in t:
                worst = max(worst, abs((p[2] - ox) * dz - (p[3] - oz) * dx))
    return worst


def bolts(folder):
    h, c = rows(folder + "/host.csv"), rows(folder + "/client.csv")
    ht, ct, ph = tracks(h), tracks(c), phases(h)
    rtt = [float(r[2]) for r in c if r[0] == "RTT"]
    print("  RTT 중앙 %.0f ms, 클라 FPS %.0f" % (st.median(rtt), st.median(float(r[3]) for r in c if r[0] == "RTT")))
    spawn = lambda d: {(int(r[3]), int(r[4])): tuple(map(float, r[6:10])) for r in d if r[0] == "SPAWN"}
    sh, sc = spawn(h), spawn(c)
    for who, name, remote in ((1, "클라가 쏜 탄", h), (0, "호스트가 쏜 탄", c)):
        shared, wall = errors(ht, ct, who, 0), errors(ht, ct, who, 1)
        ticks = [int(r[5]) for r in remote if r[0] == "SPAWN" and int(r[3]) == who]
        print("  %s: 발사 %d (쏜 쪽 %d)" % (name, len(ticks), sum(1 for k in (sc if who else sh) if k[0] == who)))
        print("    서버 시각 기준 위치 차이  중앙 %.3f  95%% %.3f  최대 %.3f m (표본 %d)" % (pct(shared, .5), pct(shared, .95), max(shared), len(shared)))
        print("    같은 순간(벽시계) 위치 차이 중앙 %.3f  95%% %.3f m" % (pct(wall, .5), pct(wall, .95)))
        print("    앞당긴 틱 중앙 %d, 최대 %d → 앞당기지 않으면 %.2f m 뒤처짐" % (pct(ticks, .5), max(ticks), pct(ticks, .5) / 60 * BOLT_SPEED))
        print("    궤적이 직선에서 벗어난 최대 거리 %.4f m" % off_line(ht, ct, who, sh if who else sc))
    b, e = ph["enemies"]
    hits = lambda d: {(int(r[3]), int(r[4])): (float(r[5]), float(r[6])) for r in d if r[0] == "HIT" and int(r[3]) == 1 and b <= float(r[1]) <= e + 1500}
    fired = {(int(r[3]), int(r[4])) for r in c if r[0] == "SPAWN" and int(r[3]) == 1 and b <= float(r[1]) <= e}
    hh, hc = hits(h), hits(c)
    both = hh.keys() & hc.keys()
    print("  움직이는 몬스터: 발사 %d, 서버 명중 %d, 클라 화면 명중 %d, 둘 다 %d, 서버만 %d, 클라만 %d" %
          (len(fired), len(hh), len(hc), len(both), len(hh.keys() - hc.keys()), len(hc.keys() - hh.keys())))
    agree = sum((k in hh) == (k in hc) for k in fired)
    print("    명중 여부 일치 %d/%d = %.1f%%" % (agree, len(fired), 100 * agree / max(1, len(fired))))
    traffic(folder, ph, {n: sum(1 for r in d if r[0] == "SPAWN" and int(r[3]) == who and ph[n][0] <= float(r[1]) <= ph[n][1])
                         for n, d, who in (("client_fire_still", c, 1), ("host_fire_still", h, 0), ("client_fire", c, 1), ("host_fire", h, 0)) if n in ph})


def traffic(folder, ph, shots):
    pk = rows(folder + "/packets.csv")
    def rate(name):
        b, e = ph[name]
        s = (e - b) / 1000
        out = {}
        for way in ("c2s", "s2c"):
            p = [int(r[2]) for r in pk if r[1] == way and b <= float(r[0]) <= e]
            out[way] = (sum(p) / s, len(p) / s, sum(p), s)
        return out
    idle = rate("idle")
    print("  쉴 때: 클라→호스트 %.0f B/s (%.1f 패킷/s), 호스트→클라 %.0f B/s (%.1f 패킷/s)" % (*idle["c2s"][:2], *idle["s2c"][:2]))
    for name, way in (("client_fire_still", "c2s"), ("host_fire_still", "s2c"), ("client_fire", "c2s"), ("host_fire", "s2c")):
        if name not in ph:
            continue
        r = rate(name)
        n = shots[name]
        for w in ("c2s", "s2c"):
            extra = r[w][2] - idle[w][0] * r[w][3]
            print("  %s %s: %.0f B/s, 늘어난 양 %.1f B/발 (%d발)%s" % (name, w, r[w][0], extra / n, n, "  <- 발사 이벤트" if w == way else ""))


def fusion(folder):
    h, c = rows(folder + "/host.csv"), rows(folder + "/client.csv")
    ph, pc = phases(h), phases(c)
    log = [(float(r[1]), r[2]) for r in h if r[0] == "FUSION"]
    for name in ("steady", "sweep", "both"):
        b, e = ph[name]
        press = {"클라": [r for r in c if r[0] == "PRESS" and r[2] == name], "호스트": [r for r in h if r[0] == "PRESS" and r[2] == name]}
        used = [t for w, t in log if b <= w <= e + 2000 and "사용" in t]
        no = [t for w, t in log if b <= w <= e + 2000 and "거부" in t]
        why = defaultdict(int)
        for t in no:
            why[re.search(r"거부: (\w+)", t).group(1)] += 1
        ids = [re.search(r"#(\d+)", t).group(1) for t in used]
        print("  %s: 누름 클라 %d / 호스트 %d, 융합 %d (번호 중복 %d), 일반 탄 %d %s" %
              (name, len(press["클라"]), len(press["호스트"]), len(used), len(ids) - len(set(ids)), len(no), dict(why)))


def roll(folder):
    """게스트가 자기 화면 기준 무적 안에 맞도록 구른 시도 중 서버에서 맞은 것"""
    h, c = rows(folder + "/host.csv"), rows(folder + "/client.csv")
    events = sorted((float(r[2]), r[0]) for r in h if r[0] in ("HIT", "DODGE"))
    rejects = [r for r in h if r[0] == "REJECT"]
    late = sum(1 for r in c if r[0] == "LATE")
    times = [e[0] for e in events]
    for phase in ("inplace", "away"):
        tries = [r for r in c if r[0] == "ATTEMPT" and r[2] == phase and r[6] == "1"]
        buckets = defaultdict(lambda: defaultdict(int))
        for r in tries:
            strike, lead = float(r[3]), float(r[5])
            i = bisect.bisect_left(times, strike - 0.02)
            out = "MISS"
            while i < len(times) and times[i] <= strike + 0.5:  # 판정을 미루면 최대 0.4초 뒤에 기록된다
                out = events[i][1]
                if out == "HIT":
                    break
                i += 1
            b = min(2, max(0, int(lead / 0.1)))
            buckets[b][out] += 1
            buckets["all"][out] += 1
        print("  %s: 구른 시도 %d (예고가 늦게 와 못 구름 %d)" % (phase, len(tries), late))
        for b, name in ((0, "치기 0~0.1초 전"), (1, "0.1~0.2초 전"), (2, "0.2~0.3초 전"), ("all", "전체")):
            d = buckets[b]
            n = sum(d.values())
            if n:
                print("    %-14s %3d번: 맞음 %3d (%4.0f%%)  무적으로 피함 %3d  범위 밖 %3d" % (name, n, d["HIT"], 100 * d["HIT"] / n, d["DODGE"], d["MISS"]))
    if rejects:
        print("  서버가 받아 주지 않은 구르기 %d번: %s" % (len(rejects), rejects[0][3]))


def perf(folder):
    for r in rows(folder + "/perf.csv"):
        if r[0] == "INFO":
            print("  " + ", ".join(r[2:]))
        if r[0] == "PERF":
            v = [float(x) for x in r[2:]]
            print("  목표 %3d (실제 평균 %5.1f): 프레임 %.2f ms (99%% %.2f) | 탄 스크립트 평균 %.4f 중앙 %.4f 99%% %.4f ms | GC %d회 | %d프레임" %
                  (v[0], v[1], v[3], v[5], v[6], v[7], v[8], v[9], v[2]))


for d in sys.argv[1:]:
    print(os.path.basename(d.rstrip("/\\")))
    {"b": bolts, "f": fusion, "p": perf, "r": roll}[os.path.basename(d.rstrip("/\\"))[0]](d)
