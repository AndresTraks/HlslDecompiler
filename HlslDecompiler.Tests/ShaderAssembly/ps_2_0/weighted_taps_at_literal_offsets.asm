ps_2_0
def c1, 0.100000001, 0.400000006, 0, 0
def c2, -1.5, 0.5, 1.5, 0.200000003
dcl t0.xy
dcl_2d s0
mov r0.xyz, c2.xyz
mad r1.xy, c0.xy, r0.yz, t0.xy
mad r2.xy, c0.xy, r0.xy, t0.xy
mad r3.xy, c0.xy, -r0.xy, t0.xy
mad r0.xy, c0.xy, -r0.yz, t0.xy
texld r1, r1.xy, s0
texld r2, r2.xy, s0
texld r3, r3.xy, s0
texld r0, r0.xy, s0
texld r4, t0.xy, s0
mul r1, r1, c2.w
mad r1, r2, c1.x, r1
mad r1, r3, c1.y, r1
mad r0, r0, c2.w, r1
mad r0, r4, c1.x, r0
mov oC0, r0
