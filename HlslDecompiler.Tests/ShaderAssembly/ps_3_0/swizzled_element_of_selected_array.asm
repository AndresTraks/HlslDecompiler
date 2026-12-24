ps_3_0
def c8, 0, -1, -2, -3
def c9, 1, -1, 0, 0.125
def c10, -4, -5, -6, -7
dcl_texcoord v0.x
dcl vFace
cmp r0.x, vFace, c9.x, c9.y
mov r1, c9.z
mov r0.y, c9.z
rep i0
add r2, r0.y, c8
add r3, r0.y, c10
mov r0.z, c9.z
cmp r4, -r2_abs.x, c0, r0.z
cmp r4, -r2_abs.y, c1, r4
cmp r4, -r2_abs.z, c2, r4
cmp r2, -r2_abs.w, c3, r4
cmp r2, -r3_abs.x, c4, r2
cmp r2, -r3_abs.y, c5, r2
cmp r2, -r3_abs.z, c6, r2
cmp r2, -r3_abs.w, c7, r2
mad r0.z, r0.y, c9.w, -v0.x
cmp r0.z, r0.z, c9.z, c9.x
mad r1, r2.zyxw, r0.z, r1
add r0.y, r0.y, c9.x
endrep
cmp oC0, -r0.x, r1, r1.zyxw
