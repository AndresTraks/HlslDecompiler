ps_3_0
def c1, 0, -1, 0.5, 1
dcl_texcoord v0.xy
dcl_fog v1.x
dcl_2d s0
texld r0, v0.xy, s0
if b0
mov_sat r1.x, v1.x
lrp r2.xyz, r1.xxx, r0.xyz, c0.xyz
mov r0.xyz, r2.xyz
endif
add r1.x, r0.w, -c0.w
cmp r1, r1.x, c1.x, c1.y
texkill r1
add r1.xyz, -r0.xyz, c1.zzz
add r2.xyz, -r0.xyz, c1.www
add r2.xyz, r2.xyz, r2.xyz
mov r1.w, c1.w
add r3.xyz, r1.www, -c0.xyz
mad r2.xyz, r2.xyz, -r3.xyz, c1.www
mul r0.xyz, r0.xyz, c0.xyz
add r0.xyz, r0.xyz, r0.xyz
cmp oC0.xyz, r1.xyz, r0.xyz, r2.xyz
mov oC0.w, r0.w
