ps_3_0
def c2, 0, 0, 0.144269511, 1
defi i0, 255, 0, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
mov r0.zw, c2.xx
mov r1, c2.x
mov r2.x, c2.x
mov r2.y, -c1.x
rep i0
break_lt c1.x, r2.y
mul r2.z, r2.y, -r2.y
mul r2.z, r2.z, c2.z
exp r2.z, r2.z
mad r0.xy, r2.yy, c0.xy, v0.xy
texldl r3, r0, s0
mad r1, r3, r2.z, r1
add r2.x, r2.z, r2.x
add r2.y, r2.y, c2.w
endrep
rcp r0.x, r2.x
mul oC0, r0.x, r1
