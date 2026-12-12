"""두 빌드 사이의 UDP 중계기: 편도 지연·지터·손실을 넣고, 오간 패킷을 CSV로 남긴다.

엔진의 네트워크 시뮬레이터에 기대지 않아 게임 코드는 지연이 있는 줄 모른다.
packets.csv: 시각(unix ms), 방향(c2s|s2c), UDP 내용 바이트, 버렸나(0|1)
"""
import heapq, random, select, socket, time


def run(listen_port, server_port, delay_ms, jitter_ms, loss, out_path, stop, seed=1):
    rng = random.Random(seed)
    front = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)   # 클라와 이야기
    back = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)    # 호스트와 이야기
    front.bind(("127.0.0.1", listen_port))
    back.bind(("127.0.0.1", 0))
    for s in (front, back):
        s.setblocking(False)
        if hasattr(socket, "SIO_UDP_CONNRESET"):
            s.ioctl(socket.SIO_UDP_CONNRESET, False)
    server, client = ("127.0.0.1", server_port), None
    queue, order, rows = [], 0, []
    while not stop.is_set():
        wait = 0.002 if not queue else min(0.002, max(0.0, queue[0][0] - time.perf_counter()))
        ready, _, _ = select.select([front, back], [], [], wait)
        for s in ready:
            try:
                data, source = s.recvfrom(65535)
            except OSError:
                continue
            up = s is front
            if up:
                client = source
            lost = rng.random() < loss
            rows.append((time.time() * 1000, "c2s" if up else "s2c", len(data), int(lost)))
            if lost:
                continue
            due = time.perf_counter() + max(0.0, delay_ms + rng.uniform(-jitter_ms, jitter_ms)) / 1000
            order += 1
            heapq.heappush(queue, (due, order, up, data))
        now = time.perf_counter()
        while queue and queue[0][0] <= now:
            _, _, up, data = heapq.heappop(queue)
            if up:
                back.sendto(data, server)
            elif client:
                front.sendto(data, client)
    with open(out_path, "w") as f:
        for r in rows:
            f.write("%.2f,%s,%d,%d\n" % r)
