ps_2_0
def c1, 0.300000012, 0.589999974, 0.109999999, 0.5
def c2, 0, 0, 0, 0
dcl t0.xy
dcl t1.x
dcl_2d s0
texld r0, t0.xy, s0
dp3 r1.w, r0.xyz, c1.xyz
lrp r2.xyz, c1.www, r1.www, r0.xyz
lrp r0.xyz, t1.xxx, r2.xyz, c0.xyz
add r1.x, -r0.w, c1.w
cmp r0, r1.x, c2.x, r0
mov oC0, r0
