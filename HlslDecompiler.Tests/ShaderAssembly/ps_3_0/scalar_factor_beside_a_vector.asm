ps_3_0
def c1, 0.298999995, 0.587000012, 0.114000000, 1
dcl_texcoord v0.xy
dcl_2d s0
texld r0, v0.xy, s0
add r1.xyz, -r0.xyz, c1.www
mad r1.xyz, c0.www, r1.xyz, r0.xyz
dp3 r1.w, r0.xyz, c1.xyz
add r2.x, -r1.w, c0.z
add r1.w, r1.w, -c0.x
cmp r1.xyz, r2.xxx, r0.xyz, r1.xyz
mul r0.xyz, r0.xyz, c0.yyy
mov oC0.w, r0.w
cmp oC0.xyz, r1.www, r1.xyz, r0.xyz
