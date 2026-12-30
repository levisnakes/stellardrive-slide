"""Draws the mod page pictures in media/. The astronaut is made here from simple shapes, not taken from the game."""
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ROOT = pathlib.Path(__file__).resolve().parent.parent
BG, INK = (30, 34, 44), (14, 15, 19)
INKED = np.asarray(Image.open(ROOT/"tools/ink.png").convert("L"))/255
def euler(e):
    x, y, z = np.radians(e); c, s = np.cos, np.sin
    X = np.array([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]]); Y = np.array([[c(y),0,s(y)],[0,1,0],[-s(y),0,c(y)]]); Z = np.array([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])
    return Y@X@Z
def flat(t):
    n = np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; return np.repeat(n[:,None], 3, 1)
def render(scene, size, yaw, pitch, box=None, ss=2, margin=.08, fit=None):
    W, H = size[0]*ss, size[1]*ss
    T = np.concatenate([s[0] for s in scene]); C, VN, UV = (np.concatenate([s[i] for s in scene]) for i in (1,2,3))
    f = euler([pitch, yaw, 0])@[0,0,1]; r = np.cross([0,1,0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    P = np.stack([T@r, T@u, T@f], -1)
    F = P if fit is None else np.stack([fit@r, fit@u], -1).reshape(-1,1,2); lo, hi = F[...,:2].min((0,1)), F[...,:2].max((0,1)); bx = box or (0,0,1,1)
    k = min(W*(bx[2]-bx[0])*(1-2*margin)/(hi[0]-lo[0]), H*(bx[3]-bx[1])*(1-2*margin)/(hi[1]-lo[1]))
    mid = (lo+hi)/2; X = W*(bx[0]+bx[2])/2+(P[...,0]-mid[0])*k; Y = H*(bx[1]+bx[3])/2-(P[...,1]-mid[1])*k; Z = P[...,2]
    n = np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; n[(n@f) > 0] *= -1
    L = np.array([-.35,.8,-.5])@np.array([r,[0,1,0],f]); L /= np.linalg.norm(L)
    zb = np.full((H,W), 1e9); idx = np.full((H,W), -1); bp = np.zeros((H,W)); bq = np.zeros((H,W))
    for i in range(len(T)):
        x, y = X[i], Y[i]; a, b = max(int(x.min()),0), min(int(x.max())+2,W); c, d = max(int(y.min()),0), min(int(y.max())+2,H)
        den = (y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
        if abs(den) < 1e-9 or a >= b or c >= d: continue
        gx, gy = np.meshgrid(np.arange(a,b)+.5, np.arange(c,d)+.5)
        p = ((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/den; q = ((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/den; o = 1-p-q
        z = p*Z[i,0]+q*Z[i,1]+o*Z[i,2]; s = zb[c:d,a:b]; ok = (p>=-1e-6)&(q>=-1e-6)&(o>=-1e-6)&(z<s); s[ok] = z[ok]; idx[c:d,a:b][ok] = i; bp[c:d,a:b][ok] = p[ok]; bq[c:d,a:b][ok] = q[ok]
    g = np.linspace(1.25,.8,H)[:,None,None]; img = np.ones((H,W,1))*np.array(BG)/255*g
    hit = idx >= 0; k3 = idx[hit]; w = np.stack([bp[hit], bq[hit], 1-bp[hit]-bq[hit]], -1)[...,None]; vn = (VN[k3]*w).sum(1); vn /= np.linalg.norm(vn, axis=1, keepdims=True)+1e-9
    uv = (UV[k3]*w).sum(1) % 1; ink = INKED[((1-uv[:,1])*511).astype(int), (uv[:,0]*511).astype(int)]
    img[hit] = np.clip(C[k3]*(ink*(.5+.72*np.clip(vn@L, 0, 1)))[:,None], 0, 1)
    N = np.where(hit[...,None], n[idx], 0); zz = np.where(hit, zb, 99); e = np.zeros((H,W), bool)
    for ax in (0,1):
        jump = (np.abs(np.diff(zz, axis=ax)) > .09) | ((np.diff(N, axis=ax)**2).sum(-1) > .55)
        if ax == 0: e[1:] |= jump; e[:-1] |= jump
        else: e[:,1:] |= jump; e[:,:-1] |= jump
    for ax in (0,1): e = e | np.roll(e, 1, ax)
    img[e] = np.array(INK)/255
    return Image.fromarray((img*255).astype(np.uint8)).resize(size, Image.LANCZOS), (lambda p: ((W*(bx[0]+bx[2])/2+(np.dot(p,r)-mid[0])*k)/ss, (H*(bx[1]+bx[3])/2-(np.dot(p,u)-mid[1])*k)/ss))
def font(s, bold=True): return ImageFont.truetype("C:/Windows/Fonts/"+("segoeuib.ttf" if bold else "segoeui.ttf"), s)
def save(im, name): im.save(ROOT/"media"/name, optimize=True); print(name, im.size)

SUIT, PALE, DARK, ORANGE, VISOR, GROUND = [.74,.77,.82], [.93,.94,.96], [.20,.22,.27], [1,.54,.24], [.16,.30,.46], [.60,.42,.31]
SLOPE = 17
def part(t, n, c, u=None): return t, np.tile(c, (len(t),1)), n, (t[...,:2]*0+.5 if u is None else u)
def turned(prof, a, b, c, n=22, squash=(1,1), ink=True):
    """A round shape along the line a to b. prof is a list of (radius, distance from a)."""
    a, b = np.array(a, float), np.array(b, float); y = (b-a)/np.linalg.norm(b-a); x = np.cross(y, [0,0,1.]); x /= np.linalg.norm(x); z = np.cross(x, y)
    p = np.array(prof, float); d = np.gradient(p, axis=0); g = np.linspace(0, 2*np.pi, n+1); ring = np.cos(g)[:,None]*x*squash[0]+np.sin(g)[:,None]*z*squash[1]
    V = a+p[:,0,None,None]*ring+p[:,1,None,None]*y; N = d[:,1,None,None]*ring-d[:,0,None,None]*y; N = N/(np.linalg.norm(N, axis=-1, keepdims=True)+1e-9)
    q = lambda M: np.concatenate([np.stack([M[:-1,:-1],M[1:,:-1],M[1:,1:]],2).reshape(-1,3,3), np.stack([M[:-1,:-1],M[1:,1:],M[:-1,1:]],2).reshape(-1,3,3)])
    U = np.stack([np.broadcast_to(g/(2*np.pi)*.6, V.shape[:2]), np.broadcast_to(p[:,1,None]*.9, V.shape[:2])], -1)+[abs(a[0])*3.1, abs(a[1])*2.3]
    q2 = lambda M: np.concatenate([np.stack([M[:-1,:-1],M[1:,:-1],M[1:,1:]],2).reshape(-1,3,2), np.stack([M[:-1,:-1],M[1:,1:],M[:-1,1:]],2).reshape(-1,3,2)])
    return part(q(V), q(N), c, q2(U) if ink else None)
def limb(a, b, r, s, c, **k):
    L = np.linalg.norm(np.subtract(b, a)); g = np.linspace(0, np.pi/2, 7)
    return turned([(r*np.sin(t), -r*np.cos(t)) for t in g]+[(s*np.cos(t), L+s*np.sin(t)) for t in g], a, b, c, **k)
def ball(p, r, c): p = np.array(p, float); return limb(p-[0,1e-3,0], p+[0,1e-3,0], r, r, c, n=28)
def band(a, b, r, c, w=.07, at=.5, squash=(1,1)):
    a, b = np.array(a, float), np.array(b, float); d = (b-a)/np.linalg.norm(b-a); m = a+(b-a)*at
    return turned([(r*.8,-w/2),(r,-w/2),(r,-w/2+.001),(r,w/2-.001),(r,w/2),(r*.8,w/2)], m, m+d, c, squash=squash)
def box(at, size, c, tilt=0, ink=False):
    t = []
    for ax in range(3):
        for s in (-.5,.5):
            q = []
            for a, b in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)): v = [0,0,0]; v[ax] = s; v[(ax+1)%3] = a; v[(ax+2)%3] = b; q.append(v)
            t += [[q[0],q[1],q[2]],[q[0],q[2],q[3]]]
    t = np.array(t)*size; m = t.mean(1, keepdims=True); n = flat(t); n *= np.sign((n*m).sum(-1, keepdims=True)); R = euler([0,0,tilt])
    return part(t@R.T+at, n@R.T, c, np.stack([t[...,0]*.35+.5, t[...,2]*.35+.5], -1) if ink else None)
def visor(head, r=.225):
    way = np.array([.80,-.10,.50]); way /= np.linalg.norm(way); g = np.linspace(np.radians(56), 0, 9); e = np.radians(56)
    glass = turned([((r+.006)*np.sin(t), (r+.006)*np.cos(t)) for t in g], head, head+way, VISOR, 32, ink=False)
    x, y = r*np.sin(e), r*np.cos(e); rim = turned([(x-.02,y-.02),(x+.022,y-.02),(x+.022,y+.018),(x-.02,y+.022)], head, head+way, ORANGE, 32)
    side = np.cross(way, [0,1,0]); side /= np.linalg.norm(side); ears = [limb(head+side*k*(r-.02), head+side*k*(r+.03), .06, .055, DARK) for k in (-1,1)]
    return [glass, rim, *ears]
def hill(x0, x1, z0, z1, step=.42, seed=5):
    """Rough ground: smooth where the slide runs, bumpy further out, with a broken front edge."""
    rng = np.random.default_rng(seed); xs = np.arange(x0, x1+step, step); zs = np.linspace(z0, z1, max(3, round((z1-z0)/step)+1)); X, Z = np.meshgrid(xs, zs, indexing="ij")
    X = X+rng.uniform(-.12,.12,X.shape); far = np.clip((np.abs(Z)-.35)/.6, 0, 1); Y = -.02+rng.uniform(-.10,.12,X.shape)*far; Z = Z+rng.uniform(-.08,.08,X.shape)*(far > 0)
    G = np.stack([X,Y,Z], -1); depth = [G[:,-1]]; 
    for k in (1,2): depth.append(G[:,-1]+np.stack([rng.uniform(-.1,.1,len(xs)), -.30*k+rng.uniform(-.08,.08,len(xs)), rng.uniform(-.16,.02,len(xs))], -1))
    quad = lambda M: np.concatenate([np.stack([M[:-1,:-1],M[1:,:-1],M[1:,1:]],2).reshape(-1,3,3), np.stack([M[:-1,:-1],M[1:,1:],M[:-1,1:]],2).reshape(-1,3,3)])
    out = []
    for M, up, ax in ((G, [0,1,0], (0,2)), (np.stack(depth, 1), [0,0,1], (0,1))):
        t = quad(M); n = flat(t); n *= np.sign(n@np.array(up, float))[...,None]; out.append(part(t, n, GROUND, t[...,ax]*.45+.2))
    return out
def rock(at, r, seed):
    rng = np.random.default_rng(seed); g = np.linspace(-1.2, 1.5, 5); t, c, n, u = turned([(r*np.cos(a), r*np.sin(a)*.8) for a in g]+[(0, r*.8)], at, np.add(at, [.1,1,.1]), [.50,.36,.28], 7)
    w = 1+.16*np.sin(t[...,:1]*23+t[...,2:]*17+seed); t = (t-at)*w+at; n = flat(t); n *= np.sign((n*(t-at)).sum(-1, keepdims=True)); return part(t, n, [.50,.36,.28], u)
def astronaut():
    """Sliding towards +X with the ground at y 0. +Z is the side the camera sees."""
    hip, chest, head = np.array([0,.25,0]), np.array([-.36,.60,0]), np.array([-.44,.98,0]); out = []
    out += [limb(hip, chest, .175, .20, SUIT, squash=(.85,1.05)), band(hip, chest, .20, ORANGE, .06, .12, (.88,1.08)), band(hip, chest, .222, PALE, .16, .86, (.88,1.06))]
    out += [box(np.array([-.40,.37,0]), (.44,.17,.32), DARK, 136), box(np.array([-.47,.30,.0]), (.26,.10,.20), ORANGE, 136), box(np.array([-.17,.66,.03]), (.17,.05,.17), DARK, 136), box(np.array([-.155,.675,.06]), (.06,.05,.05), ORANGE, 136)]
    out += [band(chest, head, .15, DARK, .09, .42), ball(head, .225, PALE), *visor(head)]
    for hipz, knee, ankle, toe in ((.12,(.44,.27,.15),(.88,.13,.16),(1.02,.25,.16)), (-.12,(.30,.62,-.15),(.50,.17,-.16),(.68,.09,-.16))):
        h = np.array([.02,.25,hipz]); out += [limb(h, knee, .135, .105, SUIT), limb(knee, ankle, .10, .085, SUIT), ball(knee, .122, DARK), band(knee, ankle, .108, ORANGE, .06, .62), limb(ankle, toe, .115, .10, DARK)]
    for sh, el, hand in (((-.40,.64,.20),(-.74,.50,.34),(-.90,.14,.38)), ((-.34,.66,-.20),(-.02,.84,-.34),(.24,1.06,-.38))):
        out += [ball(sh, .112, DARK), limb(sh, el, .095, .08, SUIT), ball(el, .092, DARK), limb(el, hand, .076, .068, SUIT), band(el, hand, .086, ORANGE, .05, .62), ball(hand, .085, DARK)]
    return out
def tilt(scene, d=-SLOPE): R = euler([0,0,d]); return [(t@R.T, c, n@R.T, u) for t, c, n, u in scene]
def streaks(): return [limb((x, y, z), (x-l, y, z), .012, .001, c, ink=False) for x, y, z, l, c in ((-.78,1.10,-.1,.70,PALE),(-1.02,.88,-.1,.95,ORANGE),(-1.02,.66,.2,.62,PALE),(-1.10,.36,.3,.90,ORANGE))]
if __name__ == "__main__":
    man = tilt(astronaut()); pts = np.concatenate([s[0] for s in man]).reshape(-1,3); lines = tilt(streaks())
    ground = tilt(hill(-1.0,1.05,-.50,.46)); save(render(man+ground, (512,512), 212, 10, margin=.04)[0], "icon.png")
    ground = tilt(hill(-6,7,-1.25,.75)+[rock((2.1,.05,-.55), .17, 1), rock((-2.0,.05,-.75), .22, 3), rock((2.6,.04,.35), .12, 4), rock((.95,.02,.55), .08, 8)])
    im, _ = render(man+lines+ground, (1280,720), 208, 10, (.42,.08,.86,.84), fit=pts, margin=.02); d = ImageDraw.Draw(im)
    d.text((70,90), "Slide", font=font(120), fill=(245,245,245)); d.text((76,252), "Sprint, then crouch.\nHills make you faster.", font=font(34,False), fill=(190,198,214)); save(im, "thumbnail.png")
