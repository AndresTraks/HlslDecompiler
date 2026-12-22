ps_3_0
def c2, 1, 0, 0, 0
defi i0, 255, 0, 0, 0
dcl_texcoord v0.xy
dcl_texcoord1 v1.xyz
dcl_2d s0
dcl_2d s1
dp3 r0.x, v1.xyz, v1.xyz
rsq r0.x, r0.x
mul r0.xy, r0.xx, v1.xy
mul r0.xy, r0.xy, c0.xx
rcp r0.z, c1.x
mul r1, c2.xxyy, v0.xyxx
texldl r1, r1, s0
mov r2.zw, c2.yy
mov r2.xy, v0.xy
mov r0.w, c2.x
mov r3.x, r1.x
mov r1.y, c2.y
rep i0
add r1.z, r1.y, -c1.x
add r1.w, -r0.w, r3.x
cmp r1.w, r1.w, -c2.y, -c2.x
cmp r1.z, r1.z, c2.y, r1.w
cmp r1.z, r1.z, c2.x, c2.y
break_ne r1.z, -r1.z
add r0.w, -r0.z, r0.w
mad r2.xy, r0.xy, -r0.zz, r2.xy
texldl r3, r2, s0
add r1.y, r1.y, c2.x
endrep
texld oC0, r2.xy, s1
