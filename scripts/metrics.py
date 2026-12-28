#!/usr/bin/env python3
"""Amostra CPU e RAM. Uso: metrics.py [--seconds N] [--container NOME]... [-- comando ...]"""
import argparse, json, os, subprocess, sys, time

TICKS = os.sysconf("SC_CLK_TCK")


def read(path):
    with open(path) as file:
        return file.read()


def fields(path):
    return {line.split()[0].rstrip(":"): int(line.split()[1]) for line in read(path).splitlines()}


class Container:
    def __init__(self, name):
        pid = subprocess.check_output(["podman", "inspect", "-f", "{{.State.Pid}}", name], text=True).strip()
        self.name, self.cgroup = name, "/sys/fs/cgroup" + read(f"/proc/{pid}/cgroup").strip().split(":")[2]
        if self.cgroup.endswith("/container"):  # o podman cria um subgrupo
            self.cgroup = os.path.dirname(self.cgroup)

    def sample(self):
        """(segundos de CPU acumulados, bytes de RAM sem cache inativo, como o `podman stats`)"""
        memory = int(read(f"{self.cgroup}/memory.current")) - fields(f"{self.cgroup}/memory.stat")["inactive_file"]
        return fields(f"{self.cgroup}/cpu.stat")["usage_usec"] / 1e6, memory


class ProcessTree:
    def __init__(self, root):
        self.name, self.root, self.ticks, self.total = "processos .NET", root, {}, 0

    def sample(self):
        stats = {}
        for entry in filter(str.isdigit, os.listdir("/proc")):
            try:
                after = read(f"/proc/{entry}/stat").rsplit(")", 1)[1].split()
                stats[int(entry)] = (int(after[1]), int(after[11]) + int(after[12]))  # pai, utime+stime
            except OSError:
                pass
        tree = {self.root}
        while new := {pid for pid, (parent, _) in stats.items() if parent in tree} - tree:
            tree |= new
        memory = 0
        for pid in tree & stats.keys():
            self.total += stats[pid][1] - self.ticks.get(pid, 0)
            self.ticks[pid] = stats[pid][1]
            try:
                memory += fields_kb(f"/proc/{pid}/smaps_rollup", "Pss")
            except OSError:
                pass
        return self.total / TICKS, memory


def fields_kb(path, key):
    return next((int(line.split()[1]) * 1024 for line in read(path).splitlines() if line.startswith(key + ":")), 0)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--seconds", type=float, default=120)
    parser.add_argument("--container", action="append", default=[])
    parser.add_argument("command", nargs="*")
    args = parser.parse_args()

    sources = [Container(name) for name in args.container]
    process = None
    if args.command:
        process = subprocess.Popen(args.command, stdout=sys.stderr)
        sources.insert(0, ProcessTree(process.pid))
    interval = 0.25 if process else 1.0

    started = time.monotonic()
    first = previous = [source.sample() for source in sources]
    last_time, peaks_cpu, rams = started, [0.0] * len(sources), [[] for _ in sources]
    while process.poll() is None if process else time.monotonic() - started < args.seconds:
        time.sleep(interval)
        now, current = time.monotonic(), [source.sample() for source in sources]
        for i, ((cpu, ram), (before, _)) in enumerate(zip(current, previous)):
            peaks_cpu[i] = max(peaks_cpu[i], (cpu - before) / (now - last_time) * 100)
            rams[i].append(ram)
        previous, last_time = current, now

    duration = last_time - started
    print(f"duração: {duration:.1f} s (CPU em % de um núcleo)")
    print(f"{'alvo':<18}{'CPU média':>10}{'CPU pico':>10}{'RAM média':>11}{'RAM pico':>10}")
    for i, source in enumerate(sources):
        average = (previous[i][0] - first[i][0]) / duration * 100
        used = [r for r in rams[i] if r > 0] or [0]
        print(f"{source.name:<18}{average:>9.2f}%{peaks_cpu[i]:>9.1f}%{sum(used) / len(used) / 2**20:>7.0f} MiB{max(used) / 2**20:>6.0f} MiB")
    return process.returncode if process else 0


if __name__ == "__main__":
    sys.exit(main())
