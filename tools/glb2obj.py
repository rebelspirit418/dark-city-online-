"""Split a car GLB into one OBJ per (part group, material) for Unity's built-in OBJ importer.
Groups: body (all non-wheel nodes), wheelL (wheel_fl), wheelR (wheel_fr). Writes meta.json with
wheel positions and material colours in Unity space (x negated, as the OBJ importer does)."""
import json, struct, sys, os
import numpy as np

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
b = open(src, 'rb').read()
jl = struct.unpack('<I', b[12:16])[0]
j = json.loads(b[20:20 + jl])
binstart = 20 + jl + 8
bin_ = b[binstart:]
CT = {5126: ('f', 4), 5125: ('I', 4), 5123: ('H', 2), 5121: ('B', 1)}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

def acc(i):
    a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]
    fmt, size = CT[a['componentType']]; n = NC[a['type']]
    off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    stride = bv.get('byteStride', size * n)
    arr = np.empty((a['count'], n))
    for k in range(a['count']):
        arr[k] = struct.unpack_from('<' + fmt * n, bin_, off + k * stride)
    return arr

def quat_mat(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                     [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                     [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

groups = {}   # (group, material) -> list of (V, N, F)
meta = {'wheels': {}, 'materials': {}}
for m in j['materials']:
    p = m.get('pbrMetallicRoughness', {})
    meta['materials'][m['name']] = {'color': p.get('baseColorFactor', [1, 1, 1, 1]),
                                    'metallic': p.get('metallicFactor', 0), 'roughness': p.get('roughnessFactor', 1),
                                    'emissive': m.get('emissiveFactor')}
for nd in j['nodes']:
    if 'mesh' not in nd: continue
    name = nd['name']
    R = quat_mat(nd.get('rotation', [0, 0, 0, 1])); S = np.array(nd.get('scale', [1, 1, 1])); T = np.array(nd.get('translation', [0, 0, 0]))
    if name.startswith('wheel_'):
        meta['wheels'][name] = [-T[0], T[1], T[2]]
        if name not in ('wheel_fl', 'wheel_fr'): continue
        group = 'wheelL' if name == 'wheel_fl' else 'wheelR'
        T = np.zeros(3)            # wheels are exported around their own hub
    else:
        group = 'body'
    for prim in j['meshes'][nd['mesh']]['primitives']:
        V = acc(prim['attributes']['POSITION']); N = acc(prim['attributes']['NORMAL'])
        F = acc(prim['indices']).astype(int).reshape(-1, 3)
        V = (R @ (V * S).T).T + T; N = (R @ N.T).T
        mat = j['materials'][prim['material']]['name']
        groups.setdefault((group, mat), []).append((V, N, F))

files = []
for (group, mat), parts in groups.items():
    fn = f'{group}_{mat}.obj'; files.append(fn)
    with open(os.path.join(out, fn), 'w') as f:
        f.write(f'# {group} / {mat}, converted from CC0 GLB\no {group}_{mat}\n')
        base = 1
        for V, N, F in parts:
            for v in V: f.write(f'v {v[0]:.5f} {v[1]:.5f} {v[2]:.5f}\n')
            for n in N: f.write(f'vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n')
            for t in F: f.write(f'f {t[0]+base}//{t[0]+base} {t[1]+base}//{t[1]+base} {t[2]+base}//{t[2]+base}\n')
            base += len(V)
meta['files'] = sorted(files)
json.dump(meta, open(os.path.join(out, 'meta.json'), 'w'), indent=1)
print(src, len(files), 'files', {k: [round(x, 3) for x in v] for k, v in meta['wheels'].items()})
