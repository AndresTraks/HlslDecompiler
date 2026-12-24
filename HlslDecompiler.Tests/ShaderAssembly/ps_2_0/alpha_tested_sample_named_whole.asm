ps_2_0
def c2, 4, 0, 0, 0
dcl t0.xy
dcl_2d s0
texld r0, t0.xy, s0
add r1, r0.w, -c1.x
texkill r1
add r1.xyz, r0.xyz, -c0.xyz
dp3 r1.x, r1.xyz, r1.xyz
rsq r1.x, r1.x
rcp r1.x, r1.x
mul_sat r0.w, r1.x, c2.x
mov oC0, r0
