"""Offline visual debugger telemetry for straight +Z Starter captures (metres, 30 Hz)."""
import csv
import math
import struct
import sys
from pathlib import Path
import numpy as np

FPS = 30
STRIDE = 5.149 * 19 / FPS


def load(folder):
    with (folder / 'Run.csv').open() as stream:
        rows = [dict((k, float(v)) for k, v in r.items()) for r in csv.DictReader(stream)]
    path = folder / 'Mesh.bin'
    with path.open('rb') as stream:
        n, m = struct.unpack('<ii', stream.read(8))
        triangles = np.fromfile(stream, '<i4', m).reshape(-1, 3)
    if (n <= 0 or m <= 0 or triangles.min() < 0 or triangles.max() >= n or
            path.stat().st_size != 8 + 4*m + 12*n*len(rows)):
        raise ValueError('Invalid geometry or incomplete capture')
    mesh = np.memmap(path, '<f4', mode='r', offset=8+4*m, shape=(len(rows), n, 3))
    if not np.isfinite(mesh).all():
        raise ValueError('Nonfinite geometry')
    return rows, triangles, mesh


def patch_step(a, b, dz, band=.015):
    # Same vertex IDs on both frames. A change of lowest vertex is not translation.
    y, z = a[:, 1], b[:, 1]
    common = (y <= y.min()+band) & (z <= z.min()+band)
    if common.sum() < 3:
        return None
    delta = b[common] - a[common]
    return np.median(delta[:, [0, 2]], axis=0).astype(float) + [0, dz]


def measure(rows, mesh, tolerance=.015):
    floor = float(mesh[:, :, 1].min())
    history = []
    episodes = []
    for i, (r, v) in enumerate(zip(rows, mesh, strict=True)):
        if r['tick'] != i or not all(map(math.isfinite, r.values())):
            raise ValueError('Bad tick or invalid telemetry')
        low = float(v[:, 1].min())
        # Warm up for a complete gait cycle. Ignore airborne samples.
        foot = ''
        if i >= 19 and low <= floor + tolerance:
            point = v[v[:, 1].argmin()]
            def distance(side):
                return math.dist(point, (r[side+'x'], r[side+'y'], r[side+'z']-r['z']))
            foot = min('lr', key=distance)
            if distance(foot) > .35:
                raise ValueError('Lowest vertex outside foot region')
        phase_speed = None
        delta = None
        if i:
            dz = r['z'] - rows[i-1]['z']
            phase_speed = ((r['phase'] - rows[i-1]['phase']) % 1) * STRIDE * FPS
            if abs(dz*FPS-r['speed']) > .001 or phase_speed > 12:
                raise ValueError('Unexpected displacement or phase reset')
            if foot and history[-1]['foot'] == foot:
                delta = patch_step(mesh[i-1], v, dz)
        if delta is None:
            dx = drift = path = 0.
            anchor = i
        else:
            dx += delta[0]
            drift += delta[1]
            path += np.linalg.norm(delta)
        item = dict(tick=i, foot=foot, minY=low, phaseSpeed=phase_speed, actual=r['speed'],
                    anchor=anchor, dx=dx, drift=drift, path=path, net=math.hypot(dx, drift))
        history.append(item)
        if i-anchor >= 2:
            if episodes and episodes[-1]['anchor'] == anchor:
                episodes[-1] = item
            else:
                episodes.append(item)
    # Exclude right-censored events.
    return history, [e for e in episodes if e['anchor'] > 19 and e['tick'] < len(rows)-1]


def analyze(folder):
    rows, triangles, mesh = load(folder)
    groups = []
    for offset in range(0, len(rows), 133):
        group = rows[offset:offset+133]
        vertices = mesh[offset:offset+133]
        if len(group) != 133 or len({r['ratio'] for r in group}) != 1:
            raise ValueError('Incomplete trial')
        trace, events = measure(group, vertices)
        groups.append((group, vertices, trace, events))
    return groups, triangles


if __name__ == '__main__':
    groups, _ = analyze(Path(sys.argv[1]))
    for rows, mesh, trace, events in groups:
        print('ratio', rows[0]['ratio'], 'min cm', round(min(x['minY'] for x in trace)*100, 2))
        for foot in 'lr':
            steps = [e for e in events if e['foot'] == foot]
            print(foot, len(steps), 'signed/net/path cm',
                  *[round(np.median([s[k] for s in steps])*100, 2) for k in ['drift','net','path']] if steps else ['unknown'])
        print([(e['anchor'], e['tick']) for e in events])
        with open(f"Slip-{rows[0]['ratio']}.csv", 'w') as f:
            writer = csv.DictWriter(f, fieldnames=trace[0])
            writer.writeheader()
            writer.writerows(trace)
