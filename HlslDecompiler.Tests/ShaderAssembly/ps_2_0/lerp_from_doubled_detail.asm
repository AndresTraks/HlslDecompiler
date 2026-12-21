ps_2_0
def c2, 0.5, 0.600000024, 0.699999988, 2
dcl t0.xy
dcl t1.xy
dcl t2.x
dcl_2d s0
dcl_2d s1
dcl_2d s2
mul r0.xy, t0.xy, c1.xx
texld r0, r0.xy, s1
texld r1, t0.xy, s0
texld r2, t1.xy, s2
mul r0.xyz, r0.xyz, r1.xyz
mul r1.w, r1.w, c0.w
mul r0.xyz, r0.xyz, r2.xyz
mul r0.xyz, r0.xyz, c0.xyz
add r2.xyz, r0.xyz, r0.xyz
mad r0.xyz, r0.xyz, -c2.www, c2.xyz
mad r1.xyz, t2.xxx, r0.xyz, r2.xyz
mov oC0, r1
