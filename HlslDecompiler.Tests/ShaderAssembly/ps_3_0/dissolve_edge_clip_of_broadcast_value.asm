ps_3_0
dcl_texcoord v0.xy
dcl_2d s0
dcl_2d s1
mul r0.xy, c0.zw, v0.xy
texld r0, r0.xy, s1
add r0, r0.x, -c0.x
texkill r0
add r0.x, r0.w, -c0.y
rcp r0.y, c0.y
mul r0.y, r0.y, r0.w
texld r1, v0.xy, s0
lrp r2.xyz, r0.yyy, r1.xyz, c1.xyz
cmp oC0.xyz, r0.xxx, r1.xyz, r2.xyz
mov oC0.w, r1.w
