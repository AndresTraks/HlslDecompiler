ps_2_0
def c1, 2, 0, 0, 0
dcl t0.xy
dcl t1.xy
dcl t2.x
dcl v0
dcl_2d s0
dcl_2d s1
texld r0, t1.xy, s1
texld r1, t0.xy, s0
mul r1, r1, v0
mul r0.xyz, r0.xyz, r1.xyz
mov r2.xyz, c0.xyz
mad r0.xyz, r0.xyz, c1.xxx, -r2.xyz
mov_sat r0.w, t2.x
mad r1.xyz, r0.www, r0.xyz, c0.xyz
mov oC0, r1
